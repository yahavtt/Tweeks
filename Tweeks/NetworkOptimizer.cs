using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.IO;
using System.Text.RegularExpressions;
using System.Net.Http;
using Newtonsoft.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace SystemTweeks
{
    public class NetworkOptimizer : IDisposable
    {
        private CancellationTokenSource _cts;
        private readonly ConcurrentDictionary<string, CircularBuffer<long>> _pingHistory = new ConcurrentDictionary<string, CircularBuffer<long>>();
        private readonly Dictionary<string, object> _cache = new Dictionary<string, object>();
        private readonly object _cacheLock = new object();
        private readonly SemaphoreSlim _optimizationSemaphore = new SemaphoreSlim(1, 1);
        private const int MaxHistorySize = 8;
        private const int CacheExpirationMinutes = 2;
        private volatile HashSet<string> _lastRunningGames = new HashSet<string>();
        private DateTime _lastProcessScan = DateTime.MinValue;
        private readonly TimeSpan ProcessScanInterval = TimeSpan.FromSeconds(3);

        private readonly Dictionary<string, int> _consecutiveTimeouts = new Dictionary<string, int>();

        private readonly ConcurrentDictionary<string, string> _appRegions = new ConcurrentDictionary<string, string>();
        private readonly ConcurrentDictionary<string, string> _appServerIps = new ConcurrentDictionary<string, string>();
        private readonly ConcurrentDictionary<string, string> _ipRegionCache = new ConcurrentDictionary<string, string>();
        private readonly HttpClient _httpClient = new HttpClient();

        // ========== רשימת משחקים ואפליקציות ==========
        private readonly AppInfo[] Apps =
    {
            new AppInfo
            {
                Name = "Roblox",
                ProcessNames = new[] { "RobloxPlayerBeta", "RobloxPlayer", "Roblox" },
                Servers = new[]
                {
                    "setup.roblox.com", "assetgame.roblox.com",
                    "games.roblox.com", "api.roblox.com", "data.roblox.com"
                },
                Priority = 10
            },
            new AppInfo
            {
                Name = "Discord",
                ProcessNames = new[] { "Discord", "DiscordCanary", "DiscordPTB" },
                Servers = new[] { "discord.com", "gateway.discord.gg" },
                Priority = 8
            },
            new AppInfo
            {
                Name = "Fortnite",
                ProcessNames = new[] { "FortniteClient-Win64-Shipping", "FortniteLauncher" },
                Servers = new[]
                {
                    "35.198.17.196", // Europe
                    "52.23.44.12",   // NA-East
                    "34.216.20.25",  // NA-West
                    "52.74.232.40",  // Asia
                    "13.236.104.43"  // Oceania
                },
                Priority = 10
            },
            new AppInfo
            {
                Name = "Epic Games",
                ProcessNames = new[] { "EpicGamesLauncher", "EpicWebHelper" },
                Servers = new[] { "epicgames.com", "store.epicgames.com", "launcher.epicgames.com" },
                Priority = 7
            },
            new AppInfo
            {
                Name = "Steam",
                ProcessNames = new[] { "Steam", "steamwebhelper" },
                Servers = new[]
                {
                    "steampowered.com", "store.steampowered.com", "community.steampowered.com",
                    "api.steampowered.com", "cm1.steampowered.com"
                },
                Priority = 7
            },
            new AppInfo
            {
                // Support Counter-Strike 2/CS:GO 2 as well as legacy versions
                Name = "Counter-Strike 2",
                ProcessNames = new[]
                {
                    "csgo", "csgo_osx64", "csgo_linux64",
                    "cs2", "cs2.exe", "cs2_linux64", "cs2_osx64", "csgo2"
                },
                Servers = new[]
                {
                    "185.25.182.23", // EU Official
                    "146.66.155.1",  // EU Community
                    "146.66.152.1",  // US
                    "205.196.6.90",  // US
                    "syd.valve.net"  // AU
                },
                Priority = 10
            },
            new AppInfo
            {
                Name = "Paladins",
                ProcessNames = new[] { "Paladins", "PaladinsEAC" },
                Servers = new[]
                {
                    "185.25.182.122", // EU
                    "185.25.183.1",   // US
                    "syd.valve.net"   // AU
                },
                Priority = 9
            },
            new AppInfo
            {
                Name = "Apex Legends",
                ProcessNames = new[] { "r5apex", "ApexLegends" },
                Servers = new[]
                {
                    "159.153.91.94",  // EU Frankfurt
                    "159.153.93.5",   // US West
                    "159.153.108.5",  // US East
                    "18.182.79.33"    // Asia
                },
                Priority = 10
            },
            new AppInfo
            {
                Name = "Valorant",
                ProcessNames = new[] { "VALORANT-Win64-Shipping", "RiotClientServices" },
                Servers = new[]
                {
                    "104.160.141.3", // EU
                    "104.160.131.3", // NA
                    "162.249.73.1"   // Asia
                },
                Priority = 10
            },
            new AppInfo
            {
                Name = "Minecraft",
                ProcessNames = new[] { "Minecraft", "javaw" },
                Servers = new[]
                {
                    "mc.hypixel.net",
                    "eu.mineplex.com",
                    "us.mineplex.com"
                },
                Priority = 6
            },
            new AppInfo
            {
                Name = "Warzone",
                ProcessNames = new[] { "ModernWarfare", "cod" },
                Servers = new[]
                {
                    "185.34.104.71", // EU
                    "12.64.94.6",    // NA-East
                    "92.223.20.52"   // Asia
                },
                Priority = 10
            },
            new AppInfo
            {
                Name = "GTA V",
                ProcessNames = new[] { "GTA5", "PlayGTAV" },
                Servers = new[]
                {
                    "prod.ros.rockstargames.com",
                    "gs-prod.ros.rockstargames.com"
                },
                Priority = 7
            },
            new AppInfo
            {
                Name = "osu!",
                ProcessNames = new[] { "osu!" },
                Servers = new[]
                {
                    "osu.ppy.sh",
                    "c.ppy.sh",
                    "a.ppy.sh"
                },
                Priority = 8
            },
        };

        private static readonly DnsServer[] OptimizedDnsServers =
        {
            new DnsServer("1.1.1.1", "Cloudflare", 10),
            new DnsServer("8.8.8.8", "Google", 8),
            new DnsServer("9.9.9.9", "Quad9", 7),
            new DnsServer("208.67.222.222", "OpenDNS", 5)
        };
        private static readonly string[] FallbackServers = { "8.8.8.8", "1.1.1.1" };
        public async Task Apply()
        {
            if (!await _optimizationSemaphore.WaitAsync(5000))
            {
                Console.WriteLine("[!] Optimization already in progress...");
                return;
            }
            try
            {
                Console.WriteLine("[+] Starting Network Optimization...");
                var optimizationTasks = new[]
                {
                    Task.Run(() => OptimizeTcpAdvanced()),
                    Task.Run(() => OptimizeQoSAdvanced()),
                    Task.Run(() => OptimizeNetworkStackAdvanced()),
                    Task.Run(() => OptimizeWindowsNetworkSettings()),
                    Task.Run(() => FlushNetworkAdvanced())
                };
                var dnsTask = FindOptimalDnsAsync();
                await Task.WhenAll(optimizationTasks.Concat(new[] { dnsTask }));
                var bestDns = await dnsTask;
                if (!string.IsNullOrEmpty(bestDns))
                    await ApplyDnsAdvanced(bestDns);
                Console.WriteLine("[√] Network optimization complete!");
            }
            catch (Exception ex)
            {
                Console.WriteLine("[!] NetworkOptimizer: " + ex.Message);
            }
            finally
            {
                _optimizationSemaphore.Release();
            }
        }

        public async Task StartAutoOptimize(int intervalSeconds = 5)
        {
            if (_cts?.Token.IsCancellationRequested == false) return;
            _cts = new CancellationTokenSource();
            await Apply();
            try
            {
                while (!_cts.Token.IsCancellationRequested)
                {
                    await DisplayLiveMonitor(intervalSeconds);
                }
            }
            catch (OperationCanceledException) { }
            finally
            {
                _cts?.Dispose();
                _cts = null;
                Console.Clear();
            }
        }

        private async Task DisplayLiveMonitor(int intervalSeconds)
        {
            try
            {
                var runningAppsResult = await GetRunningAppsOptimized();
                var runningApps = runningAppsResult.Item1;
                var shouldReoptimize = runningAppsResult.Item2;
                if (shouldReoptimize) await ApplyQuiet();

                var activeServers = await GetActiveServersAsync(runningApps);

                // אם פורטנייט פתוח – נסה לגלות לאיזה שרת אמיתי מחובר
                if (runningApps.Contains("Fortnite"))
                {
                    var ip = TryDetectFortniteServer();
                    if (ip != null)
                    {
                        activeServers.RemoveAll(t => t.Item1 == "Fortnite");
                        activeServers.Add(new Tuple<string, string[]>("Fortnite", new[] { ip }));
                        await SetAppRegionAsync("Fortnite", ip);
                    }
                }

                // אם Epic Games פתוח – נסה לגלות את השרת האמיתי
                if (runningApps.Contains("Epic Games"))
                {
                    var ip = TryDetectEpicGamesServer();
                    if (!string.IsNullOrEmpty(ip))
                    {
                        activeServers.RemoveAll(t => t.Item1 == "Epic Games");
                        activeServers.Add(new Tuple<string, string[]>("Epic Games", new[] { ip }));
                        await SetAppRegionAsync("Epic Games", ip);
                    }
                }

                // אם Counter-Strike 2 פתוח – נסה לגלות את השרת האמיתי
                if (runningApps.Contains("Counter-Strike 2"))
                {
                    var ip = TryDetectCounterStrikeServer();
                    if (!string.IsNullOrEmpty(ip))
                    {
                        activeServers.RemoveAll(t => t.Item1 == "Counter-Strike 2");
                        activeServers.Add(new Tuple<string, string[]>("Counter-Strike 2", new[] { ip }));
                        await SetAppRegionAsync("Counter-Strike 2", ip);
                    }
                }

                // אם Discord פתוח – נסה לזהות שרת קול ולמדוד אליו פינג
                if (runningApps.Contains("Discord"))
                {
                    var voiceIp = TryDetectDiscordVoiceServer();
                    activeServers.RemoveAll(t => t.Item1 == "Discord");

                    if (!string.IsNullOrEmpty(voiceIp))
                    {
                        // מצא IP של שרת קול – תן פינג אמיתי
                        activeServers.Add(new Tuple<string, string[]>("Discord", new[] { voiceIp }));
                        await SetAppRegionAsync("Discord", voiceIp);
                    }
                    else
                    {
                        // לא נמצא IP של קול – פינג לשרת גיבוי (יותר דומה למציאות מה-6ms)
                        activeServers.Add(new Tuple<string, string[]>("Discord", new[] { "gateway.discord.gg" }));
                    }
                }

                foreach (var server in activeServers)
                {
                    var first = server.Item2.FirstOrDefault();
                    if (IPAddress.TryParse(first, out _))
                        _ = SetAppRegionAsync(server.Item1, first);
                }

                var monitorTasks = activeServers.Select(server => MonitorAppAsync(server.Item1, server.Item2));
                var results = await Task.WhenAll(monitorTasks);

                foreach (var key in _pingHistory.Keys.ToList())
                {
                    if (!activeServers.Any(s => s.Item1 == key))
                        _pingHistory.TryRemove(key, out _);
                }

                Console.Clear();
                Console.WriteLine("┌─────────────────────────────────────────────┐");
                Console.WriteLine("│        Network Optimizer - Live             │");
                Console.WriteLine("│     Press Q, ESC, או ק to exit monitor      │");
                Console.WriteLine("└─────────────────────────────────────────────┘\n");
                DisplayResults(results);
                Console.WriteLine($"\nNext check in {intervalSeconds}s... (Q/ESC/ק to exit)");
                await WaitWithKeyCheck(intervalSeconds);
            }
            catch (Exception ex)
            {
                Console.WriteLine("[!] LiveMonitor error: " + ex.Message);
            }
        }

        private async Task<Tuple<HashSet<string>, bool>> GetRunningAppsOptimized()
        {
            var currentTime = DateTime.UtcNow;
            if (currentTime - _lastProcessScan < ProcessScanInterval)
                return new Tuple<HashSet<string>, bool>(_lastRunningGames, false);

            var runningProcesses = await Task.Run(() => GetRunningProcessesOptimized());
            var runningApps = new HashSet<string>();
            foreach (var app in Apps)
            {
                if (app.ProcessNames.Any(p => runningProcesses.Contains(p.ToLowerInvariant())))
                    runningApps.Add(app.Name);
            }
            var shouldReoptimize = !runningApps.SetEquals(_lastRunningGames);
            _lastRunningGames = runningApps;
            _lastProcessScan = currentTime;
            return new Tuple<HashSet<string>, bool>(runningApps, shouldReoptimize);
        }

        private HashSet<string> GetRunningProcessesOptimized()
        {
            var cacheKey = "RunningProcesses";
            lock (_cacheLock)
            {
                if (_cache.TryGetValue(cacheKey, out var cached) && cached is CacheItem<HashSet<string>> cacheItem)
                    if (DateTime.UtcNow < cacheItem.Expiry)
                        return cacheItem.Value;
            }
            var processes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                foreach (var process in Process.GetProcesses())
                {
                    try { processes.Add(process.ProcessName.ToLowerInvariant()); }
                    catch { }
                }
            }
            catch { }
            lock (_cacheLock)
                _cache[cacheKey] = new CacheItem<HashSet<string>>(processes, DateTime.UtcNow.AddSeconds(30));
            return processes;
        }

        private Task<List<Tuple<string, string[]>>> GetActiveServersAsync(HashSet<string> runningApps)
        {
            var activeServers = new List<Tuple<string, string[]>>();
            if (runningApps.Count == 0)
                return Task.FromResult(FallbackServers.Select(s => new Tuple<string, string[]>(s, new[] { s })).ToList());
            foreach (var app in Apps.Where(a => runningApps.Contains(a.Name)).OrderByDescending(a => a.Priority))
            {
                activeServers.Add(new Tuple<string, string[]>(app.Name, app.Servers));
            }
            return Task.FromResult(activeServers.Any() ? activeServers : FallbackServers.Select(s => new Tuple<string, string[]>(s, new[] { s })).ToList());
        }

        private async Task<Tuple<string, long, bool>> MonitorAppAsync(string appName, string[] servers)
        {
            long ping = await GetPingToMultipleServers(servers);
            UpdatePingHistory(appName, ping);
            return new Tuple<string, long, bool>(appName, ping, ping > 0);
        }

        private async Task<long> GetPingToMultipleServers(string[] servers)
        {
            for (int tries = 0; tries < 2; tries++)
            {
                var pingTasks = servers.Select(async server =>
                {
                    try
                    {
                        using (var ping = new Ping())
                        {
                            var buffer = new byte[32];
                            var times = new List<long>();
                            for (int i = 0; i < 3; i++)
                            {
                                var reply = await ping.SendPingAsync(server, 500, buffer);
                                if (reply.Status == IPStatus.Success)
                                    times.Add(reply.RoundtripTime);
                            }
                            return times.Count > 0 ? (long)times.Average() : -1;
                        }
                    }
                    catch { return -1; }
                });

                var results = await Task.WhenAll(pingTasks);
                var good = results.Where(r => r > 0).OrderBy(r => r).ToArray();

                if (good.Length > 0) return good[0];
                await Task.Delay(250);
            }
            return -1;
        }

        private void UpdatePingHistory(string name, long pingValue)
        {
            if (pingValue <= 0) return;
            var buffer = _pingHistory.GetOrAdd(name, key => new CircularBuffer<long>(MaxHistorySize));
            buffer.Add(pingValue);
        }

        private void DisplayResults(Tuple<string, long, bool>[] results)
        {
            foreach (var result in results.OrderBy(r => r.Item1))
            {
                string app = result.Item1;
                string regionTag = _appRegions.TryGetValue(app, out var region) ? region : null;
                string ipTag = _appServerIps.TryGetValue(app, out var ip) ? ip : null;
                string displayTag = string.Empty;
                if (!string.IsNullOrEmpty(regionTag) && !string.IsNullOrEmpty(ipTag))
                    displayTag = $" [{regionTag} - {ipTag}]";
                else if (!string.IsNullOrEmpty(regionTag))
                    displayTag = $" [{regionTag}]";
                else if (!string.IsNullOrEmpty(ipTag))
                    displayTag = $" [{ipTag}]";
                bool isTimeout = !result.Item3 || result.Item2 < 0;
                if (isTimeout)
                {
                    if (!_consecutiveTimeouts.ContainsKey(app))
                        _consecutiveTimeouts[app] = 0;
                    _consecutiveTimeouts[app]++;
                    if (_consecutiveTimeouts[app] < 3)
                        Console.WriteLine($"[-] {app,-12}{regionTag}: Retrying...");
                    else
                        Console.WriteLine($"[X] {app,-12}{regionTag}: Timeout");
                }
                else
                {
                    _consecutiveTimeouts[app] = 0;
                    var avgPing = GetAveragePing(app);
                    var status = GetPingStatus(result.Item2);
                    var trend = GetPingTrend(app);
                    Console.WriteLine($"[√] {app,-12}{displayTag}: {result.Item2,3}ms | Avg: {avgPing,3}ms | {status} {trend}");
                }
            }
        }

        private long GetAveragePing(string name)
        {
            if (_pingHistory.TryGetValue(name, out var buffer) && buffer.Count > 0)
                return (long)buffer.Average();
            return 0;
        }
        private string GetPingTrend(string name)
        {
            if (!_pingHistory.TryGetValue(name, out var buffer) || buffer.Count < 3)
                return "";
            var recent = buffer.TakeLast(3).ToArray();
            var trend = recent.Last() - recent.First();
            if (trend < -10) return "↗";
            else if (trend > 10) return "↘";
            else return "→";
        }
        private static string GetPingStatus(long ping)
        {
            if (ping <= 20) return "Excellent";
            else if (ping <= 40) return "Very Good";
            else if (ping <= 60) return "Good";
            else if (ping <= 100) return "Fair";
            else return "Poor";
        }

        // ===== זיהוי שרת פורטנייט אמיתי מתוך התהליך =====
        private string TryDetectFortniteServer()
        {
            try
            {
                var logIp = TryDetectFortniteServerFromLogs();
                if (IsValidPublicIp(logIp))
                    return logIp;

                string[] procNames = { "FortniteClient-Win64-Shipping", "FortniteLauncher" };
                foreach (string procName in procNames)
                {
                    var procs = Process.GetProcessesByName(procName);
                    foreach (var proc in procs)
                    {
                        Console.WriteLine($"[DEBUG] Checking process: {proc.ProcessName}, ID: {proc.Id}");
                        var serverIp = GetUdpServerIp(proc.Id);
                        if (!IsValidPublicIp(serverIp))
                            serverIp = GetGameServerIp(proc.Id);

                        if (IsValidPublicIp(serverIp))
                        {
                            Console.WriteLine($"[DEBUG] Found server IP: {serverIp}");
                            return serverIp;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DEBUG] Exception in TryDetectFortniteServer: {ex.Message}");
            }
            return null;
        }


        private string TryDetectFortniteServerFromLogs()
        {
            try
            {
                var logDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "FortniteGame", "Saved", "Logs");
                if (!Directory.Exists(logDir))
                    return null;
                var latest = Directory.GetFiles(logDir, "FortniteGame*.log")
                    .Select(f => new FileInfo(f))
                    .OrderByDescending(f => f.LastWriteTime)
                    .FirstOrDefault();
                if (latest == null)
                    return null;

                foreach (var line in File.ReadLines(latest.FullName).Reverse().Take(1000))
                {
                    var matches = Regex.Matches(line, @"\b\d{1,3}(?:\.\d{1,3}){3}\b");
                    foreach (Match match in matches)
                    {
                        if (IsValidPublicIp(match.Value))
                            return match.Value;
                    }
                }
            }
            catch { }
            return null;
        }

        private string TryDetectEpicGamesServer()
        {
            try
            {
                var logIp = TryDetectEpicGamesServerFromLogs();
                if (IsValidPublicIp(logIp))
                    return logIp;

                string[] procNames = { "EpicGamesLauncher", "EpicWebHelper" };
                foreach (string procName in procNames)
                {
                    var procs = Process.GetProcessesByName(procName);
                    foreach (var proc in procs)
                    {
                        var serverIp = GetGameServerIp(proc.Id);
                        if (!IsValidPublicIp(serverIp))
                            serverIp = GetUdpServerIp(proc.Id);

                        if (IsValidPublicIp(serverIp))
                            return serverIp;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DEBUG] Exception in TryDetectEpicGamesServer: {ex.Message}");
            }
            return null;
        }

        private string TryDetectEpicGamesServerFromLogs()
        {
            try
            {
                var logDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "EpicGamesLauncher", "Saved", "Logs");
                if (!Directory.Exists(logDir))
                    return null;
                var latest = Directory.GetFiles(logDir, "*.log")
                    .Select(f => new FileInfo(f))
                    .OrderByDescending(f => f.LastWriteTime)
                    .FirstOrDefault();
                if (latest == null)
                    return null;

                foreach (var line in File.ReadLines(latest.FullName).Reverse().Take(1000))
                {
                    var matches = Regex.Matches(line, @"\b\d{1,3}(?:\.\d{1,3}){3}\b");
                    foreach (Match match in matches)
                    {
                        if (IsValidPublicIp(match.Value))
                            return match.Value;
                    }
                }
            }
            catch { }
            return null;
        }


        private string GetUdpServerIp(int processId)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "netstat.exe",
                    Arguments = "-ano -p udp",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                };

                using (var process = Process.Start(psi))
                {
                    string output = process.StandardOutput.ReadToEnd();
                    process.WaitForExit(1500);
                    var lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

                    foreach (var line in lines)
                    {
                        var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length >= 4 && parts[0].Equals("UDP", StringComparison.OrdinalIgnoreCase))
                        {

                            if (int.TryParse(parts[parts.Length - 1], out int pid) && pid == processId)

                            if (int.TryParse(parts[^1], out int pid) && pid == processId)

                            {
                                string remoteEndpoint = parts[2];
                                int colonIdx = remoteEndpoint.LastIndexOf(':');
                                if (colonIdx > 0)
                                {
                                    string ip = remoteEndpoint.Substring(0, colonIdx).Trim('[', ']');
                                    if (IPAddress.TryParse(ip, out IPAddress address))
                                    {
                                        if (!IPAddress.IsLoopback(address) && !IsPrivateIp(address))
                                            return ip;
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch { }
            return null;
        }
        private string GetGameServerIp(int processId)
        {
            try
            {
                var ipProps = IPGlobalProperties.GetIPGlobalProperties();
                var conns = ipProps.GetActiveTcpConnections();
                foreach (var conn in conns)
                {
                    // Add debug:
                    if (conn.State == TcpState.Established && conn.LocalEndPoint.Port > 1000 &&
                        conn.RemoteEndPoint.AddressFamily == AddressFamily.InterNetwork)
                    {
                        var ip = conn.RemoteEndPoint.Address.ToString();
                        Console.WriteLine($"[DEBUG] Found TCP connection: PID={processId}, IP={ip}, Port={conn.RemoteEndPoint.Port}");
                        if (!ip.StartsWith("127.") && !ip.StartsWith("10.") && !ip.StartsWith("192.168.") && !ip.StartsWith("172."))
                            return ip;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DEBUG] Exception in GetGameServerIp: {ex.Message}");
            }
            return null;
        }

        // ===== זיהוי שרת Counter-Strike 2 מתוך התהליך (UDP) =====
        private string TryDetectCounterStrikeServer()
        {
            try
            {
                string[] procNames = { "csgo", "csgo_osx64", "csgo_linux64", "cs2", "cs2.exe", "cs2_linux64", "cs2_osx64", "csgo2" };
                foreach (string procName in procNames)
                {
                    var procs = Process.GetProcessesByName(procName);
                    foreach (var proc in procs)
                    {
                        var psi = new ProcessStartInfo
                        {
                            FileName = "netstat.exe",
                            Arguments = "-ano -p udp",
                            UseShellExecute = false,
                            RedirectStandardOutput = true,
                            CreateNoWindow = true
                        };

                        using (var process = Process.Start(psi))
                        {
                            string output = process.StandardOutput.ReadToEnd();
                            process.WaitForExit(1500);
                            var lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

                            foreach (var line in lines)
                            {
                                var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                                if (parts.Length >= 4 && parts[0].Equals("UDP", StringComparison.OrdinalIgnoreCase))
                                {

                                    if (int.TryParse(parts[parts.Length - 1], out int pid) && pid == proc.Id)

                                    if (int.TryParse(parts[^1], out int pid) && pid == proc.Id)

                                    {
                                        string remoteEndpoint = parts[2];
                                        int colonIdx = remoteEndpoint.LastIndexOf(':');
                                        if (colonIdx > 0)
                                        {
                                            string ip = remoteEndpoint.Substring(0, colonIdx).Trim('[', ']');
                                            if (IPAddress.TryParse(ip, out IPAddress address))
                                            {
                                                if (!IPAddress.IsLoopback(address) && !IsPrivateIp(address))
                                                    return ip;
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        // ===== זיהוי כתובת שרת דיסקורד קולי מתוך תהליך Discord (UDP) =====
        private string TryDetectDiscordVoiceServer()
        {
            try
            {
                string[] procNames = { "Discord", "DiscordCanary", "DiscordPTB" };
                foreach (string procName in procNames)
                {
                    var procs = Process.GetProcessesByName(procName);
                    foreach (var proc in procs)
                    {
                        var psi = new ProcessStartInfo
                        {
                            FileName = "netstat.exe",
                            Arguments = "-ano -p udp",
                            UseShellExecute = false,
                            RedirectStandardOutput = true,
                            CreateNoWindow = true
                        };

                        using (var process = Process.Start(psi))
                        {
                            string output = process.StandardOutput.ReadToEnd();
                            process.WaitForExit(1500);
                            var lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

                            foreach (var line in lines)
                            {
                                var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                                if (parts.Length >= 4 && parts[0].Equals("UDP", StringComparison.OrdinalIgnoreCase))
                                {

                                    if (int.TryParse(parts[parts.Length - 1], out int pid) && pid == proc.Id)

                                    if (int.TryParse(parts[^1], out int pid) && pid == proc.Id)

                                    {
                                        string remoteEndpoint = parts[2];
                                        int colonIdx = remoteEndpoint.LastIndexOf(':');
                                        if (colonIdx > 0)
                                        {
                                            string ip = remoteEndpoint.Substring(0, colonIdx).Trim('[', ']');
                                            if (IPAddress.TryParse(ip, out IPAddress address))
                                            {
                                                if (!IPAddress.IsLoopback(address) && !IsPrivateIp(address))
                                                {
                                                    // מצאנו IP חיצוני פעיל - כנראה Voice
                                                    return ip;
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        private bool IsPrivateIp(IPAddress ipAddress)
        {
            byte[] octets = ipAddress.GetAddressBytes();
            switch (octets[0])
            {
                case 10:
                case 127:
                    return true;
                case 172:
                    return octets[1] >= 16 && octets[1] <= 31;
                case 192:
                    return octets[1] == 168;
                default:
                    return false;
            }
        }

        private bool IsValidPublicIp(string ip)
        {
            if (string.IsNullOrWhiteSpace(ip))
                return false;
            if (!IPAddress.TryParse(ip, out var address))
                return false;
            if (IPAddress.IsLoopback(address) || IsPrivateIp(address))
                return false;
            try
            {
                using (var ping = new Ping())
                {
                    var reply = ping.Send(address, 500);
                    return reply.Status == IPStatus.Success;
                }
            }
            catch
            {
                return false;
            }
        }

        private async Task<string> GetRegionForIpAsync(string ip)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(ip)) return null;
                if (_ipRegionCache.TryGetValue(ip, out var cached))
                    return cached;

                var url = $"http://ip-api.com/json/{ip}";
                var json = await _httpClient.GetStringAsync(url);
                dynamic data = JsonConvert.DeserializeObject(json);
                if (data?.status == "success")
                {
                    string region = data.regionName;
                    string country = data.country;
                    string full = string.IsNullOrWhiteSpace(region) ? country : $"{region}, {country}";
                    _ipRegionCache[ip] = full;
                    return full;
                }
            }
            catch { }
            return null;
        }

        private async Task SetAppRegionAsync(string app, string ip)
        {
            if (!string.IsNullOrEmpty(ip))
                _appServerIps[app] = ip;
            var region = await GetRegionForIpAsync(ip);
            if (!string.IsNullOrEmpty(region))
                _appRegions[app] = region;
        }

        private void OptimizeTcpAdvanced()
        {
            var tcpCommands = new[]
            {
                "interface tcp set global autotuninglevel=disabled",
                "interface tcp set global ecncapability=disabled",
                "interface tcp set global rss=enabled",
                "interface tcp set global timestamps=disabled",
                "interface tcp set global initialRto=1000",
                "interface tcp set global rsc=disabled",
                "interface tcp set global nonsackrttresiliency=disabled"
            };
            Parallel.ForEach(tcpCommands, cmd => ExecuteCommand("netsh", cmd));
        }
        private void OptimizeQoSAdvanced()
        {
            var registryOps = new[]
            {
                new { Path = @"SOFTWARE\Policies\Microsoft\Windows\Psched", Key = "NonBestEffortLimit", Value = 0 },
                new { Path = @"SYSTEM\CurrentControlSet\Services\Psched", Key = "NonBestEffortLimit", Value = 0 },
                new { Path = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", Key = "SystemResponsiveness", Value = 1 },
                new { Path = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", Key = "NetworkThrottlingIndex", Value = 10 }
            };
            Parallel.ForEach(registryOps, op =>
            {
                try
                {
                    using (var key = Registry.LocalMachine.CreateSubKey(op.Path))
                    {
                        key?.SetValue(op.Key, op.Value, RegistryValueKind.DWord);
                    }
                }
                catch { }
            });
        }
        private void OptimizeNetworkStackAdvanced()
        {
            try
            {
                using (var key = Registry.LocalMachine.CreateSubKey(@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters"))
                {
                    if (key == null) return;
                    var optimizations = new Dictionary<string, object>
                    {
                        ["TcpWindowSize"] = 131072,
                        ["DefaultTTL"] = 128,
                        ["MaxUserPort"] = 65534,
                        ["TcpTimedWaitDelay"] = 30,
                        ["TcpMaxDataRetransmissions"] = 3,
                        ["TcpAckFrequency"] = 1,
                        ["TCPNoDelay"] = 1,
                        ["TcpDelAckTicks"] = 0,
                        ["SackOpts"] = 0,
                        ["Tcp1323Opts"] = 1
                    };
                    Parallel.ForEach(optimizations, kvp =>
                    {
                        try { key.SetValue(kvp.Key, kvp.Value, RegistryValueKind.DWord); }
                        catch { }
                    });
                }
            }
            catch { }
        }
        private void OptimizeWindowsNetworkSettings()
        {
            try
            {
                using (var ipv6Key = Registry.LocalMachine.CreateSubKey(@"SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters"))
                {
                    ipv6Key?.SetValue("DisabledComponents", 0xFF, RegistryValueKind.DWord);
                }
            }
            catch { }
            try
            {
                using (var interfacesKey = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces", true))
                {
                    if (interfacesKey == null) return;
                    Parallel.ForEach(interfacesKey.GetSubKeyNames(), interfaceName =>
                    {
                        try
                        {
                            using (var intf = interfacesKey.OpenSubKey(interfaceName, true))
                            {
                                if (intf == null) return;
                                intf.SetValue("TcpAckFrequency", 1, RegistryValueKind.DWord);
                                intf.SetValue("TCPNoDelay", 1, RegistryValueKind.DWord);
                                intf.SetValue("TcpDelAckTicks", 0, RegistryValueKind.DWord);
                            }
                        }
                        catch { }
                    });
                }
            }
            catch { }
        }
        private void FlushNetworkAdvanced()
        {
            var networkCommands = new[]
            {
                new { File = "ipconfig", Args = "/flushdns" },
                new { File = "ipconfig", Args = "/registerdns" },
                new { File = "netsh", Args = "winsock reset" },
                new { File = "netsh", Args = "int ip reset" },
                new { File = "netsh", Args = "interface ip delete arpcache" },
                new { File = "arp", Args = "-d *" }
            };
            Parallel.ForEach(networkCommands, cmd => ExecuteCommand(cmd.File, cmd.Args));
        }
        private async Task<string> FindOptimalDnsAsync()
        {
            try
            {
                var dnsTests = OptimizedDnsServers.Take(4).Select(async dns =>
                {
                    var ping = await GetPingToMultipleServers(new[] { dns.Address });
                    var score = ping > 0 ? ping + (10 - dns.Priority) : int.MaxValue;
                    return new { Dns = dns, Ping = ping, Score = score };
                });
                var results = await Task.WhenAll(dnsTests);
                var bestDns = results.Where(r => r.Ping > 0)
                                     .OrderBy(r => r.Score)
                                     .FirstOrDefault();
                return bestDns?.Dns.Address ?? OptimizedDnsServers.First().Address;
            }
            catch { return OptimizedDnsServers.First().Address; }
        }
        private async Task ApplyDnsAdvanced(string primaryDns)
        {
            var secondaryDns = OptimizedDnsServers.FirstOrDefault(d => d.Address != primaryDns)?.Address ?? "1.0.0.1";
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces", true))
                {
                    if (key == null) return;
                    await Task.Run(() =>
                    {
                        Parallel.ForEach(key.GetSubKeyNames(), interfaceName =>
                        {
                            try
                            {
                                using (var intf = key.OpenSubKey(interfaceName, true))
                                {
                                    if (intf?.GetValue("EnableDHCP")?.ToString() == "1")
                                    {
                                        intf.SetValue("NameServer", $"{primaryDns},{secondaryDns}");
                                        intf.SetValue("DhcpNameServer", $"{primaryDns},{secondaryDns}");
                                    }
                                }
                            }
                            catch { }
                        });
                    });
                }
                Console.WriteLine($"[√] DNS optimized: {primaryDns}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[!] DNS optimization failed: {ex.Message}");
            }
        }
        private async Task WaitWithKeyCheck(int seconds)
        {
            var checks = seconds * 10;
            for (int i = 0; i < checks && !_cts.Token.IsCancellationRequested; i++)
            {
                if (Console.KeyAvailable)
                {
                    var key = Console.ReadKey(true);
                    if (key.Key == ConsoleKey.Q || key.Key == ConsoleKey.Escape || key.KeyChar == 'ק')
                    {
                        StopAutoOptimize();
                        return;
                    }
                }
                await Task.Delay(100, _cts.Token);
            }
        }
        private async Task ApplyQuiet()
        {
            if (!await _optimizationSemaphore.WaitAsync(5000)) return;
            try
            {
                var optimizationTasks = new[]
                {
                    Task.Run(() => OptimizeTcpAdvanced()),
                    Task.Run(() => OptimizeQoSAdvanced()),
                    Task.Run(() => OptimizeNetworkStackAdvanced()),
                    Task.Run(() => OptimizeWindowsNetworkSettings()),
                    Task.Run(() => FlushNetworkAdvanced())
                };
                var dnsTask = FindOptimalDnsAsync();
                await Task.WhenAll(optimizationTasks.Concat(new[] { dnsTask }));
                var bestDns = await dnsTask;
                if (!string.IsNullOrEmpty(bestDns))
                    await ApplyDnsQuiet(bestDns);
            }
            finally
            {
                _optimizationSemaphore.Release();
            }
        }
        private async Task ApplyDnsQuiet(string primaryDns)
        {
            var secondaryDns = OptimizedDnsServers.FirstOrDefault(d => d.Address != primaryDns)?.Address ?? "1.0.0.1";
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces", true))
                {
                    if (key == null) return;
                    await Task.Run(() =>
                    {
                        Parallel.ForEach(key.GetSubKeyNames(), interfaceName =>
                        {
                            try
                            {
                                using (var intf = key.OpenSubKey(interfaceName, true))
                                {
                                    if (intf?.GetValue("EnableDHCP")?.ToString() == "1")
                                    {
                                        intf.SetValue("NameServer", $"{primaryDns},{secondaryDns}");
                                        intf.SetValue("DhcpNameServer", $"{primaryDns},{secondaryDns}");
                                    }
                                }
                            }
                            catch { }
                        });
                    });
                }
            }
            catch { }
        }

        public void StopAutoOptimize() => _cts?.Cancel();
        private bool ExecuteCommand(string fileName, string arguments)
        {
            try
            {
                using (var process = new Process())
                {
                    process.StartInfo = new ProcessStartInfo
                    {
                        FileName = fileName,
                        Arguments = arguments,
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true
                    };
                    process.Start();
                    return process.WaitForExit(2000) && process.ExitCode == 0;
                }
            }
            catch { return false; }
        }
        public void Dispose()
        {
            _cts?.Dispose();
            _optimizationSemaphore?.Dispose();
        }

        // ===== מחלקות עזר =====
        public class CacheItem<T>
        {
            public T Value { get; }
            public DateTime Expiry { get; }
            public CacheItem(T value, DateTime expiry)
            {
                Value = value;
                Expiry = expiry;
            }
        }
        public class AppInfo
        {
            public string Name { get; set; }
            public string[] ProcessNames { get; set; }
            public string[] Servers { get; set; }
            public int Priority { get; set; } = 5;
        }
        public class DnsServer
        {
            public string Address { get; }
            public string Name { get; }
            public int Priority { get; }
            public DnsServer(string address, string name, int priority)
            {
                Address = address;
                Name = name;
                Priority = priority;
            }
        }
        public class CircularBuffer<T>
        {
            private readonly T[] _buffer;
            private int _head, _tail;
            private bool _isFull;
            public int Count => _isFull ? _buffer.Length : (_tail >= _head ? _tail - _head : _buffer.Length - _head + _tail);
            public CircularBuffer(int capacity) { _buffer = new T[capacity]; }
            public void Add(T item)
            {
                _buffer[_tail] = item;
                _tail = (_tail + 1) % _buffer.Length;
                if (_isFull) _head = (_head + 1) % _buffer.Length;
                else _isFull = _tail == _head;
            }
            public IEnumerable<T> TakeLast(int count)
            {
                var items = new List<T>();
                var actualCount = Math.Min(count, Count);
                for (int i = 0; i < actualCount; i++)
                {
                    var index = (_tail - actualCount + i + _buffer.Length) % _buffer.Length;
                    items.Add(_buffer[index]);
                }
                return items;
            }
            public double Average()
            {
                if (Count == 0) return 0;
                double sum = 0;
                int realCount = 0;
                for (int i = _head; realCount < Count; i = (i + 1) % _buffer.Length, realCount++)
                    sum += Convert.ToDouble(_buffer[i]);
                return sum / realCount;
            }
        }
    }
}
