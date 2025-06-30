using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.Caching;
using System.IO;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Microsoft.Win32;

namespace Tweeks
{
    public class NetworkOptimizer : IDisposable
    {
        private CancellationTokenSource _cts;
        private readonly ConcurrentDictionary<string, CircularBuffer<long>> _pingHistory = new ConcurrentDictionary<string, CircularBuffer<long>>();
        private static readonly MemoryCache Cache = MemoryCache.Default;
        private readonly SemaphoreSlim _optimizationSemaphore = new SemaphoreSlim(1, 1);
        private const int MaxHistorySize = 8;
        private const int CacheExpirationMinutes = 2;
        private volatile HashSet<string> _lastRunningGames = new HashSet<string>();
        private DateTime _lastProcessScan = DateTime.MinValue;
        private readonly TimeSpan ProcessScanInterval = TimeSpan.FromSeconds(1);
        private DateTime _lastDnsCheck = DateTime.MinValue;
        private readonly TimeSpan DnsCheckInterval = TimeSpan.FromSeconds(60);

        private long _lastBytesSent = 0;
        private long _lastBytesReceived = 0;
        private DateTime _lastBandwidthTime = DateTime.UtcNow;
        private double _lastBandwidthKbps = 0;


        private readonly Dictionary<string, int> _consecutiveTimeouts = new Dictionary<string, int>();

        public NetworkOptimizer()
        {
            try
            {
                var serversFromJson = LoadServersFromJson();
                foreach (var app in Apps)
                {
                    if (serversFromJson.TryGetValue(app.Name, out var list))
                        app.Servers = list;
                }
            }
            catch { }
        }

        // ========== רשימת משחקים ואפליקציות ==========
        private readonly AppInfo[] Apps =
    {
            new AppInfo
            {
                Name = "Roblox",
                ProcessNames = new[] { "RobloxPlayerBeta", "RobloxPlayer", "Roblox" },
               Servers = new[]
               {
                  "13.82.114.182",  // דוגמה IP שרת Roblox EU (צריך לעדכן לפי מה שמצאת)
                  "13.82.114.183",
                  "setup.roblox.com",
                  "assetgame.roblox.com",
                  "games.roblox.com",
                  "api.roblox.com",
                  "data.roblox.com"
               },

                Priority = 10
            },
            //new AppInfo
            //{
            //    Name = "Discord",
            //    ProcessNames = new[] { "Discord", "DiscordCanary", "DiscordPTB" },
            //    Servers = new[] { "discord.com", "gateway.discord.gg" },
            //    Priority = 8
            //},
            new AppInfo
            {
                Name = "Fortnite",
                ProcessNames = new[] { "FortniteClient-Win64-Shipping", "FortniteLauncher", "FortniteClient-Win64-Shipping_EAC", "FortniteClient-Win64-Shipping_BE" },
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
                Name = "Call of Duty",
                ProcessNames = new[] { "cod", "ModernWarfare", "mw2", "mw3" },
                Servers = new[]
                {
                    "demonware.net",
                    "cod.tracker.gg"
                },
                Priority = 10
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
            new AppInfo
            {
                Name = "League of Legends",
                ProcessNames = new[] { "LeagueClient", "League of Legends" },
                Servers = new[]
                {
                    "104.160.141.3", // EUW
                    "104.160.131.3", // NA
                    "104.160.136.3"  // OCE
                },
                Priority = 10
            },
            new AppInfo
            {
                Name = "Rocket League",
                ProcessNames = new[] { "RocketLeague" },
                Servers = new[]
                {
                    "rlserver.psyonix.com",
                    "rl-cdn.psyonix.com",
                    "psychat.playstation.com"
                },
                Priority = 9
            },
            new AppInfo
            {
                Name = "PUBG",
                ProcessNames = new[] { "TslGame" },
                Servers = new[]
                {
                    "prod-live-front.playbattlegrounds.com",
                    "dynamodb.ap-northeast-1.amazonaws.com",
                    "dynamodb.ap-southeast-1.amazonaws.com"
                },
                Priority = 9
            },
            new AppInfo
            {
                Name = "Rainbow Six Siege",
                ProcessNames = new[] { "RainbowSix", "RainbowSix_BE" },
                Servers = new[]
                {
                    "prod.cloudmatchmaking.ubisoft.com",
                    "r6-prod.ubi.com"
                },
                Priority = 9
            },
            new AppInfo
            {
                Name = "Marvel Rivals",
                ProcessNames = new[] { "MarvelRivals" },
                Servers = new[]
                {
                    "game.marvelrivals.com",
                    "cdn.marvelrivals.com"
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
            if (!TweakRegistry.Register(nameof(NetworkOptimizer) + ".Apply"))
            {
                Console.WriteLine("[!] Network optimization already applied.");
                return;
            }
            if (!await _optimizationSemaphore.WaitAsync(5000))
            {
                Console.WriteLine("[!] Optimization already in progress...");
                return;
            }
            try
            {
                Console.WriteLine("[+] Starting Network Optimization...");
                var runningAppsResult = await GetRunningAppsOptimized();
                _lastRunningGames = runningAppsResult.Item1;

                var optimizationTasks = new[]
                {
            Task.Run(() => OptimizeTcpAdvanced()),
            Task.Run(() => OptimizeQoSAdvanced()),
            Task.Run(() => OptimizeNetworkStackAdvanced()),
            Task.Run(() => OptimizeWindowsNetworkSettings()),
            Task.Run(() => OptimizeTcpHeuristics()),
            Task.Run(() => FlushNetworkAdvanced()),
            Task.Run(() => EnableTcpFastOpen()),
            Task.Run(() => AggressiveFlushNetworkCache()),
            Task.Run(() => SetQoSPolicyForRunningGames(_lastRunningGames)),
            Task.Run(() => SetHighPriorityForRunningGames(_lastRunningGames))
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
                    var fortniteInfo = Apps.FirstOrDefault(a => a.Name == "Fortnite");
                    if (string.IsNullOrEmpty(ip))
                    {
                        Console.WriteLine("Fallback for Fortnite, servers count: " + (fortniteInfo?.Servers?.Length ?? 0));
                        if (!activeServers.Any(t => t.Item1 == "Fortnite"))
                        {
                            activeServers.Add(new Tuple<string, string[]>("Fortnite", fortniteInfo?.Servers?.Length > 0 ? fortniteInfo.Servers : FallbackServers));
                        }
                    }
                    else
                    {
                        Console.WriteLine("Detected Fortnite server " + ip);
                        activeServers.RemoveAll(t => t.Item1 == "Fortnite");
                        activeServers.Add(new Tuple<string, string[]>("Fortnite", new[] { ip }));
                    }
                }
                if (runningApps.Contains("Roblox"))
                {
                    var ip = TryDetectRobloxServer();
                    var robloxInfo = Apps.FirstOrDefault(a => a.Name == "Roblox");
                    if (string.IsNullOrEmpty(ip))
                    {
                        Console.WriteLine("Fallback for Roblox, servers count: " + (robloxInfo?.Servers?.Length ?? 0));
                        if (!activeServers.Any(t => t.Item1 == "Roblox"))
                            activeServers.Add(new Tuple<string, string[]>("Roblox", robloxInfo?.Servers?.Length > 0 ? robloxInfo.Servers : FallbackServers));
                    }
                    else
                    {
                        Console.WriteLine("Detected Roblox server " + ip);
                        activeServers.RemoveAll(t => t.Item1 == "Roblox");
                        activeServers.Add(new Tuple<string, string[]>("Roblox", new[] { ip }));
                    }
                }

                if (runningApps.Contains("Epic Games"))
                {
                    var ip = TryDetectEpicGamesServer();
                    var epicInfo = Apps.FirstOrDefault(a => a.Name == "Epic Games");
                    if (string.IsNullOrEmpty(ip))
                    {
                        Console.WriteLine("Fallback for Epic Games, servers count: " + (epicInfo?.Servers?.Length ?? 0));
                        if (!activeServers.Any(t => t.Item1 == "Epic Games"))
                            activeServers.Add(new Tuple<string, string[]>("Epic Games", epicInfo?.Servers?.Length > 0 ? epicInfo.Servers : FallbackServers));
                    }
                    else
                    {
                        Console.WriteLine("Detected Epic Games server " + ip);
                        activeServers.RemoveAll(t => t.Item1 == "Epic Games");
                        activeServers.Add(new Tuple<string, string[]>("Epic Games", new[] { ip }));
                    }
                }

                // אם Counter-Strike 2 פתוח – ננסה לזהות שרת פעיל
                if (runningApps.Contains("Counter-Strike 2"))
                {
                    var ip = TryDetectCounterStrikeServer();
                    var csInfo = Apps.FirstOrDefault(a => a.Name == "Counter-Strike 2");
                    if (string.IsNullOrEmpty(ip))
                    {
                        Console.WriteLine("Fallback for Counter-Strike 2, servers count: " + (csInfo?.Servers?.Length ?? 0));
                        if (!activeServers.Any(t => t.Item1 == "Counter-Strike 2"))
                            activeServers.Add(new Tuple<string, string[]>("Counter-Strike 2", csInfo?.Servers?.Length > 0 ? csInfo.Servers : FallbackServers));
                    }
                    else
                    {
                        Console.WriteLine("Detected Counter-Strike 2 server " + ip);
                        activeServers.RemoveAll(t => t.Item1 == "Counter-Strike 2");
                        activeServers.Add(new Tuple<string, string[]>("Counter-Strike 2", new[] { ip }));
                    }
                }

                //// אם Discord פתוח – נסה לזהות שרת קול ולמדוד אליו פינג
                //if (runningApps.Contains("Discord"))
                //{
                //    var voiceIp = TryDetectDiscordVoiceServer();
                //    activeServers.RemoveAll(t => t.Item1 == "Discord");

                //    if (!string.IsNullOrEmpty(voiceIp))
                //    {
                //        Console.WriteLine("Detected Discord voice server " + voiceIp);
                //        // מצא IP של שרת קול – תן פינג אמיתי
                //        activeServers.Add(new Tuple<string, string[]>("Discord", new[] { voiceIp }));
                //    }
                //    else
                //    {
                //        Console.WriteLine("Fallback for Discord voice (gateway)");
                //        // לא נמצא IP של קול – פינג לשרת גיבוי (יותר דומה למציאות מה-6ms)
                //        activeServers.Add(new Tuple<string, string[]>("Discord", new[] { "gateway.discord.gg" }));
                //    }
                //}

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
                Console.WriteLine("│     Press Q, ESC,  to exit monitor          │");
                Console.WriteLine("└─────────────────────────────────────────────┘\n");
                DisplayResults(results);
                Console.WriteLine($"Bandwidth: {GetTotalBandwidthKbps():F0} kbps");
                Console.WriteLine($"\nNext check in {intervalSeconds}s... (Q/ESC/ to exit)");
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
                if (app.ProcessNames.Any(p => runningProcesses.Contains(p)))
                    runningApps.Add(app.Name);
            }
            var shouldReoptimize = !runningApps.SetEquals(_lastRunningGames);
            _lastRunningGames = runningApps;
            _lastProcessScan = currentTime;
            return new Tuple<HashSet<string>, bool>(runningApps, shouldReoptimize);
        }

        private HashSet<string> GetRunningProcessesOptimized()
        {
            const string cacheKey = "RunningProcesses";
            if (Cache.Get(cacheKey) is HashSet<string> cached)
                return cached;

            var processes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                foreach (var process in Process.GetProcesses())
                {
                    try { processes.Add(process.ProcessName); }
                    catch { }
                }
            }
            catch { }

            Cache.Set(cacheKey, processes, DateTimeOffset.UtcNow.AddMinutes(CacheExpirationMinutes));
            return processes;
        }

        private Task<List<Tuple<string, string[]>>> GetActiveServersAsync(HashSet<string> runningApps)
        {
            var activeServers = new List<Tuple<string, string[]>>();
            if (runningApps.Count == 0)
                return Task.FromResult(FallbackServers.Select(s => new Tuple<string, string[]>(s, new[] { s })).ToList());
            foreach (var app in Apps.Where(a => runningApps.Contains(a.Name)).OrderByDescending(a => a.Priority))
            {
                var servers = (app.Servers == null || app.Servers.Length == 0) ? FallbackServers : app.Servers;
                if (servers == FallbackServers)
                    Console.WriteLine($"Fallback for {app.Name}, servers count: {(app.Servers?.Length ?? FallbackServers.Length)}");
                activeServers.Add(new Tuple<string, string[]>(app.Name, servers));
            }
            return Task.FromResult(activeServers.Any() ? activeServers : FallbackServers.Select(s => new Tuple<string, string[]>(s, new[] { s })).ToList());
        }

        private async Task<Tuple<string, long, bool, double>> MonitorAppAsync(string appName, string[] servers)
        {
            if (servers == null || servers.Length == 0)
                return new Tuple<string, long, bool, double>(appName, -1, false, 100);

            var stats = await MeasurePingAsync(servers[0]);
            if (stats.Average > 0)
                UpdatePingHistory(appName, (long)stats.Average);

            return new Tuple<string, long, bool, double>(appName, (long)stats.Average, stats.Average > 0, stats.PacketLoss);
        }
        private string TryDetectRobloxServer()
        {
            var logIp = TryDetectRobloxServerFromLogs();
            if (!string.IsNullOrEmpty(logIp))
                return logIp;

            try
            {
                var procs = Process.GetProcessesByName("RobloxPlayerBeta");
                if (procs.Length == 0)
                    procs = Process.GetProcessesByName("RobloxPlayer");

                foreach (var proc in procs)
                {
                    var ip = GetGameServerIp(proc.Id);
                    if (!string.IsNullOrEmpty(ip))
                        return ip;
                }
            }
            catch { }
            return null;
        }

        // ===== Detect Roblox server from logs =====
        private string TryDetectRobloxServerFromLogs()
        {
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Roblox", "logs");
                if (!Directory.Exists(dir))
                    return null;

                var files = Directory.GetFiles(dir, "*.log").OrderByDescending(f => f).Take(3);
                var ipRegex = new Regex(@"(\d+\.\d+\.\d+\.\d+):\d+");
                foreach (var file in files)
                {
                    var lines = File.ReadLines(file).Reverse().Take(200);
                    foreach (var line in lines)
                    {
                        var m = ipRegex.Match(line);
                        if (m.Success)
                            return m.Groups[1].Value;
                    }
                }
            }
            catch { }
            return null;
        }


        private async Task<long> GetPingToMultipleServers(string[] servers)
        {
            const int attemptsPerServer = 4;
            var results = new List<long>();

            foreach (var server in servers)
            {
                for (int i = 0; i < attemptsPerServer; i++)
                {
                    var r = await SendPingAsync(server);
                    if (r > 0)
                        results.Add(r);
                    await Task.Delay(50);
                }
            }

            if (results.Count == 0)
                return -1;
            results.Sort();
            if (results.Count > 2)
                results = results.Skip(1).Take(results.Count - 2).ToList();
            return (long)results.Average();
        }
        private void SetHighPriorityForRunningGames(HashSet<string> runningApps)
        {
            var processesToBoost = Apps
                .Where(app => runningApps.Contains(app.Name))
                .SelectMany(app => app.ProcessNames);

            foreach (var procName in processesToBoost)
            {
                var processes = Process.GetProcessesByName(procName);
                foreach (var proc in processes)
                {
                    try
                    {
                        proc.PriorityClass = ProcessPriorityClass.High;
                    }
                    catch { }
                }
            }
        }

        private void SetQoSPolicyForRunningGames(HashSet<string> runningApps)
        {
            foreach (var app in Apps.Where(a => runningApps.Contains(a.Name)))
            {
                foreach (var proc in app.ProcessNames)
                {
                    ExecuteCommand("powershell", $"New-NetQosPolicy -Name \"QoS_{proc}\" -AppPathNameMatchCondition \"{proc}.exe\" -PriorityValue8021Action 5");
                }
            }
        }
        private void EnableTcpFastOpen()
        {
            ExecuteCommand("netsh", "int tcp set global fastopen=enabled");
        }

        private void AggressiveFlushNetworkCache()
        {
            ExecuteCommand("ipconfig", "/flushdns");
            ExecuteCommand("arp", "-d *");
        }




        // ===== Resolve host names with caching =====
        private Task<IPAddress> ResolveHostAsync(string server)
        {
            if (IPAddress.TryParse(server, out var ip))
                return Task.FromResult(ip);

            string cacheKey = $"dns_{server}";
            if (Cache.Get(cacheKey) is IPAddress cached)
                return Task.FromResult(cached);

            return Task.Run(() =>
            {
                try
                {
                    var addresses = Dns.GetHostAddresses(server);
                    var address = addresses.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork);
                    if (address != null)
                        Cache.Set(cacheKey, address, DateTimeOffset.UtcNow.AddMinutes(CacheExpirationMinutes));
                    return address;
                }
                catch
                {
                    return null;
                }
            });
        }

        // ===== Improved async ping with timeout =====
        private async Task<long> SendPingAsync(string server, int timeoutMs = 500)
        {
            try
            {
                var ip = await ResolveHostAsync(server);
                if (ip == null) return -1;
                using (var ping = new Ping())
                {
                    var options = new PingOptions { DontFragment = true };
                    byte[] buffer = new byte[32];
                    var reply = await ping.SendPingAsync(ip, timeoutMs, buffer, options);
                    return reply.Status == IPStatus.Success ? reply.RoundtripTime : -1;
                }
            }
            catch (PingException)
            {
                return -1;
            }
            catch (SocketException)
            {
                return -1;
            }
        }

        private async Task<PingStats> MeasurePingAsync(string server)
        {
            const int attempts = 10;

            List<long> times = new List<long>();

            List<long> times = new();

            int lost = 0;

            var address = await ResolveHostAsync(server);
            if (address == null) return new PingStats { PacketLoss = 100 };


            using (var ping = new Ping())
            {
                for (int i = 0; i < attempts; i++)
                {
                    try
                    {
                        var reply = await ping.SendPingAsync(address, 1000);
                        if (reply.Status == IPStatus.Success)
                            times.Add(reply.RoundtripTime);
                        else
                            lost++;
                    }
                    catch
                    {
                        lost++;
                    }
                    await Task.Delay(100);
                }

            using var ping = new Ping();
            for (int i = 0; i < attempts; i++)
            {
                try
                {
                    var reply = await ping.SendPingAsync(address, 1000);
                    if (reply.Status == IPStatus.Success)
                        times.Add(reply.RoundtripTime);
                    else
                        lost++;
                }
                catch
                {
                    lost++;
                }
                await Task.Delay(100);

            }

            if (times.Count == 0)
                return new PingStats { PacketLoss = 100 };

            double avg = times.Average();
            double jitter = CalculateJitter(times, avg);
            double loss = 100.0 * lost / attempts;
            return new PingStats { Average = avg, Jitter = jitter, PacketLoss = loss };
        }

        private static double CalculateJitter(List<long> samples, double average)
        {
            if (samples.Count <= 1) return 0;
            double sumSquares = samples.Sum(t => Math.Pow(t - average, 2));
            return Math.Sqrt(sumSquares / samples.Count);
        }

        // ===== Calculate packet loss percentage =====
        private async Task<double> GetPacketLossAsync(string server, int attempts = 20)
        {
            int failed = 0;
            for (int i = 0; i < attempts; i++)
            {
                if (await SendPingAsync(server) == -1)
                    failed++;
                await Task.Delay(50);
            }
            return (failed / (double)attempts) * 100;
        }

        private void UpdatePingHistory(string name, long pingValue)
        {
            if (pingValue <= 0) return;
            var buffer = _pingHistory.GetOrAdd(name, key => new CircularBuffer<long>(MaxHistorySize));
            buffer.Add(pingValue);
        }

        private void DisplayResults(Tuple<string, long, bool, double>[] results)
        {
            foreach (var result in results.OrderBy(r => r.Item1))
            {
                string app = result.Item1;
                bool isTimeout = !result.Item3 || result.Item2 < 0;
                if (isTimeout)
                {
                    if (!_consecutiveTimeouts.ContainsKey(app))
                        _consecutiveTimeouts[app] = 0;
                    _consecutiveTimeouts[app]++;
                    if (_consecutiveTimeouts[app] < 3)
                        Console.WriteLine($"[-] {app,-12}: Retrying...");
                    else
                        Console.WriteLine($"[X] {app,-12}: Timeout");
                }
                else
                {
                    _consecutiveTimeouts[app] = 0;
                    var jitter = CalculateJitter(app);
                    long avg = GetAveragePing(app);
                    string avgDisplay = avg > 0 ? $" | Avg: {avg,3}ms" : "";
                    Console.WriteLine($"[√] {app,-12}: {result.Item2,3}ms{avgDisplay} | Loss: {result.Item4,4:0}% | Jit: {jitter,4:0.#}ms");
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
            if (trend < -10) return "↘";
            else if (trend > 10) return "↗";
            else return "→";
        }

        // ===== Calculate jitter from ping history =====
        private double CalculateJitter(string appName)
        {
            if (!_pingHistory.TryGetValue(appName, out var buffer) || buffer.Count < 2)
                return 0;

            var pings = buffer.TakeLast(5).ToArray();
            double jitter = 0;
            for (int i = 1; i < pings.Length; i++)
                jitter += Math.Abs(pings[i] - pings[i - 1]);

            return jitter / (pings.Length - 1);
        }

        private double GetTotalBandwidthKbps()
        {
            try
            {
                var interfaces = NetworkInterface.GetAllNetworkInterfaces()
                    .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback);
                long sent = 0;
                long received = 0;
                foreach (var ni in interfaces)
                {
                    var stats = ni.GetIPv4Statistics();
                    sent += stats.BytesSent;
                    received += stats.BytesReceived;
                }
                var now = DateTime.UtcNow;
                var diffBytes = (sent - _lastBytesSent) + (received - _lastBytesReceived);
                var seconds = (now - _lastBandwidthTime).TotalSeconds;
                if (seconds > 0)
                    _lastBandwidthKbps = diffBytes / seconds / 1024.0;
                _lastBytesSent = sent;
                _lastBytesReceived = received;
                _lastBandwidthTime = now;
                return _lastBandwidthKbps;
            }
            catch { return _lastBandwidthKbps; }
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
            var logIp = TryDetectFortniteServerFromLogs();
            if (!string.IsNullOrEmpty(logIp))
                return logIp;

            try
            {
                var procs = Process.GetProcessesByName("FortniteClient-Win64-Shipping");
                if (procs.Length == 0)
                    procs = Process.GetProcessesByName("FortniteLauncher");

                foreach (var proc in procs)
                {
                    // Fortnite primarily communicates over UDP, so try detecting
                    // an active UDP connection first.
                    var udp = TryDetectUdpRemote(proc.Id);
                    if (!string.IsNullOrEmpty(udp))
                        return udp;

                    var serverIp = GetGameServerIp(proc.Id);
                    if (!string.IsNullOrEmpty(serverIp))
                        return serverIp;
                }
            }
            catch { }
            return null;
        }

        // ===== Detect Fortnite server from logs =====
        private string TryDetectFortniteServerFromLogs()
        {
            try
            {
                string logsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    @"FortniteGame\Saved\Logs");
                if (!Directory.Exists(logsDir))
                    return null;

                var logFiles = Directory.GetFiles(logsDir, "FortniteGame*.log")
                    .OrderByDescending(File.GetLastWriteTime)
                    .Take(3);
                var ipRegex = new Regex(@"Connecting to.*?(\d+\.\d+\.\d+\.\d+)");

                foreach (var file in logFiles)
                {
                    var lines = File.ReadLines(file).Reverse().Take(500);
                    foreach (var line in lines)
                    {
                        var match = ipRegex.Match(line);
                        if (match.Success)
                            return match.Groups[1].Value;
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
                var procs = Process.GetProcessesByName("EpicGamesLauncher");
                if (procs.Length == 0)
                    procs = Process.GetProcessesByName("EpicWebHelper");

                foreach (var proc in procs)
                {
                    var ip = GetGameServerIp(proc.Id);
                    if (!string.IsNullOrEmpty(ip))
                        return ip;
                }
            }
            catch { }
            return null;
        }


        private string GetGameServerIp(int processId)
        {
            var netstatIp = DetectTcpRemoteByNetstat(processId);
            if (!string.IsNullOrEmpty(netstatIp))
                return netstatIp;

            try
            {
                var ipProps = IPGlobalProperties.GetIPGlobalProperties();
                var conns = ipProps.GetActiveTcpConnections();
                foreach (var conn in conns)
                {
                    if (conn.State == TcpState.Established &&
                        conn.LocalEndPoint.Port > 1000 &&
                        conn.RemoteEndPoint.AddressFamily == AddressFamily.InterNetwork &&
                        conn.RemoteEndPoint.Port >= 3000 && conn.RemoteEndPoint.Port <= 65535)
                    {
                        var ip = conn.RemoteEndPoint.Address.ToString();
                        if (!IsPrivateIp(IPAddress.Parse(ip)))
                            return ip;
                    }
                }
            }
            catch { }
            return null;
        }


        //// ===== זיהוי כתובת שרת דיסקורד קולי מתוך תהליך Discord (UDP) =====
        //private string TryDetectDiscordVoiceServer()
        //{
        //    var logIp = TryDetectDiscordVoiceServerFromLogs();
        //    if (!string.IsNullOrEmpty(logIp))
        //        return logIp;

        //    try
        //    {
        //        string[] procNames = { "Discord", "DiscordCanary", "DiscordPTB" };
        //        foreach (string procName in procNames)
        //        {
        //            var procs = Process.GetProcessesByName(procName);
        //            foreach (var proc in procs)
        //            {
        //                var psi = new ProcessStartInfo
        //                {
        //                    FileName = "netstat.exe",
        //                    Arguments = "-ano -p udp",
        //                    UseShellExecute = false,
        //                    RedirectStandardOutput = true,
        //                    CreateNoWindow = true
        //                };

        //                using (var process = Process.Start(psi))
        //                {
        //                    string output = process.StandardOutput.ReadToEnd();
        //                    process.WaitForExit(1500);
        //                    var lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

        //                    foreach (var line in lines)
        //                    {
        //                        var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        //                        // UDP rows contain four tokens. PID is at index 3.
        //                        if (parts.Length >= 4 && parts[0].Equals("UDP", StringComparison.OrdinalIgnoreCase))
        //                        {
        //                            if (int.TryParse(parts[3], out int pid) && pid == proc.Id)
        //                            {
        //                                string remoteEndpoint = parts[2];
        //                                var ipPort = remoteEndpoint.Split(':');
        //                                if (ipPort.Length == 2)
        //                                {
        //                                    string ip = ipPort[0];
        //                                    if (IPAddress.TryParse(ip, out IPAddress address))
        //                                    {
        //                                        if (!IPAddress.IsLoopback(address) && !IsPrivateIp(address))
        //                                        {
        //                                            // מצאנו IP חיצוני פעיל - כנראה Voice
        //                                            return ip;
        //                                        }
        //                                    }
        //                                }
        //                            }
        //                        }
        //                    }
        //                }
        //            }
        //        }
        //    }
        //    catch { }
        //    return null;
        //}

        //// ===== Detect Discord voice server from logs =====
        //private string TryDetectDiscordVoiceServerFromLogs()
        //{
        //    try
        //    {
        //        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "discord", "logs");
        //        if (!Directory.Exists(dir))
        //            return null;

        //        var file = Directory.GetFiles(dir, "*.log").OrderByDescending(f => f).FirstOrDefault();
        //        if (file == null) return null;

        //        var lines = File.ReadLines(file).Reverse().Take(300);
        //        var ipRegex = new Regex(@"voice\/([0-9]+\.[0-9]+\.[0-9]+\.[0-9]+)");
        //        foreach (var line in lines)
        //        {
        //            var m = ipRegex.Match(line);
        //            if (m.Success)
        //                return m.Groups[1].Value;
        //        }
        //    }
        //    catch { }
        //    return null;
        //}

        // ===== זיהוי שרת Counter-Strike 2 מתוך התהליך (UDP/TCP) =====
        private string TryDetectCounterStrikeServer()
        {
            var logIp = TryDetectCounterStrikeServerFromLogs();
            if (!string.IsNullOrEmpty(logIp))
                return logIp;

            try
            {
                string[] procNames =
                {
                    "csgo", "csgo_osx64", "csgo_linux64",
                    "cs2", "cs2.exe", "cs2_linux64", "cs2_osx64", "csgo2"
                };
                foreach (string procName in procNames)
                {
                    var procs = Process.GetProcessesByName(procName);
                    foreach (var proc in procs)
                    {
                        // בדיקה ל-UDP תחילה
                        var udp = TryDetectUdpRemote(proc.Id);
                        if (!string.IsNullOrEmpty(udp))
                            return udp;

                        // אם אין – ננסה TCP
                        var tcp = GetGameServerIp(proc.Id);
                        if (!string.IsNullOrEmpty(tcp))
                            return tcp;
                    }
                }
            }
            catch { }
            return null;
        }

        // ===== Detect Counter-Strike server from logs =====
        private string TryDetectCounterStrikeServerFromLogs()
        {
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Steam", "logs");
                if (!Directory.Exists(dir))
                    return null;

                var file = Directory.GetFiles(dir, "connection_log.txt").FirstOrDefault();
                if (file == null) return null;

                var lines = File.ReadLines(file).Reverse().Take(200);
                var ipRegex = new Regex(@"\b(\d+\.\d+\.\d+\.\d+):(\d+)\b");
                foreach (var line in lines)
                {
                    var m = ipRegex.Match(line);
                    if (m.Success)
                        return m.Groups[1].Value;
                }
            }
            catch { }
            return null;
        }

        private string TryDetectUdpRemote(int processId)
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
                        // Windows netstat UDP output has four columns: Proto, Local Address,
                        // Foreign Address and PID. The PID is at index 3.
                        if (parts.Length >= 4 && parts[0].Equals("UDP", StringComparison.OrdinalIgnoreCase))
                        {
                            if (int.TryParse(parts[3], out int pid) && pid == processId)
                            {
                                string remote = parts[2];
                                var ipPort = remote.Split(':');
                                if (ipPort.Length == 2)
                                {
                                    string ip = ipPort[0];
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

        private string DetectTcpRemoteByNetstat(int processId)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "netstat.exe",
                    Arguments = "-n -p tcp -o",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                };

                using (var process = Process.Start(psi))
                {
                    string output = process.StandardOutput.ReadToEnd();
                    process.WaitForExit(1500);
                    var lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    var regex = new Regex(@"^\s*TCP\s+[\d.:]+\s+([\d.]+):\d+\s+ESTABLISHED\s+" + processId + "$", RegexOptions.IgnoreCase);
                    foreach (var line in lines)
                    {
                        var m = regex.Match(line);
                        if (m.Success)
                        {
                            var ip = m.Groups[1].Value;
                            if (IPAddress.TryParse(ip, out var addr) && !IsPrivateIp(addr))
                                return ip;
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

        private void OptimizeTcpAdvanced()
        {
            var tcpCommands = new[]
            {
                "interface tcp set global autotuninglevel=highlyrestricted",
                "interface tcp set global ecncapability=enabled",
                "interface tcp set global rss=enabled",
                "interface tcp set global timestamps=enabled",
                "interface tcp set global initialRto=1000",
                "interface tcp set global rsc=disabled",
                "interface tcp set global nonsackrttresiliency=disabled"
            };
            var options = new ParallelOptions { MaxDegreeOfParallelism = 4 };
            Parallel.ForEach(tcpCommands, options, cmd => ExecuteCommand("netsh", cmd));
        }

        private void RestoreTcpDefaults()
        {
            // Restore standard Windows defaults for throughput safety
            ExecuteCommand("netsh", "interface tcp set global autotuninglevel=normal");
            ExecuteCommand("netsh", "interface tcp set global ecncapability=enabled");
            ExecuteCommand("netsh", "interface tcp set global timestamps=enabled");
            ExecuteCommand("netsh", "interface tcp set global initialrto=3000");
            ExecuteCommand("netsh", "interface tcp set global rsc=enabled");
            ExecuteCommand("netsh", "interface tcp set global nonsackrttresiliency=enabled");

            Console.WriteLine("[~] Restored default TCP global settings.");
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
            var options = new ParallelOptions { MaxDegreeOfParallelism = 4 };
            Parallel.ForEach(registryOps, options, op =>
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
                    var options = new ParallelOptions { MaxDegreeOfParallelism = 4 };
                    Parallel.ForEach(optimizations, options, kvp =>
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
                    var options = new ParallelOptions { MaxDegreeOfParallelism = 4 };
                    Parallel.ForEach(interfacesKey.GetSubKeyNames(), options, interfaceName =>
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
            var options = new ParallelOptions { MaxDegreeOfParallelism = 4 };
            Parallel.ForEach(networkCommands, options, cmd => ExecuteCommand(cmd.File, cmd.Args));
        }
        private async Task<string> FindOptimalDnsAsync()
        {
            const string cacheKey = "OptimalDns";
            var now = DateTime.UtcNow;
            if (now - _lastDnsCheck < DnsCheckInterval && Cache.Get(cacheKey) is string cached)
                return cached;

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
                var best = bestDns?.Dns.Address ?? OptimizedDnsServers.First().Address;
                Cache.Set(cacheKey, best, DateTimeOffset.UtcNow.AddMinutes(CacheExpirationMinutes));
                _lastDnsCheck = now;
                return best;
            }
            catch
            {
                return OptimizedDnsServers.First().Address;
            }
        }

        // ===== Disable TCP heuristics =====
        private void OptimizeTcpHeuristics()
        {
            ExecuteCommand("netsh", "interface tcp set heuristics disabled");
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
                        var options = new ParallelOptions { MaxDegreeOfParallelism = 4 };
                        Parallel.ForEach(key.GetSubKeyNames(), options, interfaceName =>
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
            for (int i = 0; i < seconds * 20; i++)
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
                await Task.Delay(50, _cts.Token);
            }
        }

        // ===== Load server list from servers.json =====
        private Dictionary<string, string[]> LoadServersFromJson()
        {
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "servers.json");
            if (!File.Exists(path))
                return new Dictionary<string, string[]>();

            string json = File.ReadAllText(path);
            return JsonConvert.DeserializeObject<Dictionary<string, string[]>>(json);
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
                    Task.Run(() => OptimizeTcpHeuristics()),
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
                        var options = new ParallelOptions { MaxDegreeOfParallelism = 4 };
                        Parallel.ForEach(key.GetSubKeyNames(), options, interfaceName =>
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

        public void StopAutoOptimize()
        {
            _cts?.Cancel();
            RestoreTcpDefaults();
        }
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

        public class PingStats
        {
            public double Average { get; set; }
            public double Jitter { get; set; }
            public double PacketLoss { get; set; }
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
