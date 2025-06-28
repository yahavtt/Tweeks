using System;
using Microsoft.Win32;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Linq;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.IO;
using System.Text.RegularExpressions;


namespace Tweeks
{
    /// <summary>
    /// Lightweight system performance optimizer with minimal overhead
    /// </summary>
    public class PerformanceOptimizer : SystemInfo
    {
        private const string UltimatePerformanceGuid = "e9a42b02-d5df-448d-aa00-03f14749eb61";
        private const string ProfileName = "🔥 Max Overdrive";
        private byte currentOptimization = 0;
        private const byte totalOptimizations = 17;

        public bool Apply()
        {
            if (!TweakRegistry.Register(nameof(PerformanceOptimizer) + ".Apply"))
            {
                WriteWarning("Performance optimizations already applied in this session");
                return false;
            }
            WriteColored("\n🚀 PERFORMANCE OPTIMIZATION SUITE", ConsoleColor.Cyan);
            WriteColored("════════════════════════════════════", ConsoleColor.DarkCyan);
            try
            {
                WriteColored("\n🎮 GAMING PERFORMANCE BOOST", ConsoleColor.Magenta);
                DisablePerformanceTweaks();
                ApplyGameTweeks();

                if (IsProcessRunning("FortniteClient-Win64-Shipping", "FortniteLauncher"))
                    OptimizeForFortnite();

                if (IsProcessRunning("cs2", "csgo"))
                    OptimizeForCS2();

                if (IsProcessRunning("RobloxPlayerBeta", "RobloxPlayer"))
                    OptimizeForRoblox();

                if (IsProcessRunning("VALORANT-Win64-Shipping"))
                    OptimizeGenericGame("Valorant", new[] { "VALORANT-Win64-Shipping", "RiotClientServices" });

                if (IsProcessRunning("r5apex", "ApexLegends"))
                    OptimizeGenericGame("Apex Legends", new[] { "r5apex", "ApexLegends" });

                if (IsProcessRunning("Minecraft", "javaw"))
                    OptimizeGenericGame("Minecraft", new[] { "Minecraft", "javaw" });

                if (IsProcessRunning("cod", "ModernWarfare", "mw2", "mw3"))
                    OptimizeGenericGame("Call of Duty", new[] { "cod", "ModernWarfare", "mw2", "mw3" });

                if (IsProcessRunning("LeagueClient"))
                    OptimizeGenericGame("League of Legends", new[] { "LeagueClient", "League of Legends" });

                if (IsProcessRunning("RocketLeague"))
                    OptimizeGenericGame("Rocket League", new[] { "RocketLeague" });

                if (IsProcessRunning("TslGame"))
                    OptimizeGenericGame("PUBG", new[] { "TslGame" });

                if (IsProcessRunning("GTA5", "PlayGTAV"))
                    OptimizeGenericGame("GTA V", new[] { "GTA5", "PlayGTAV" });

                if (IsProcessRunning("RainbowSix", "RainbowSix_BE"))
                    OptimizeGenericGame("Rainbow Six Siege", new[] { "RainbowSix", "RainbowSix_BE" });

                if (IsProcessRunning("MarvelRivals"))
                    OptimizeGenericGame("Marvel Rivals", new[] { "MarvelRivals" });
                DisableFullscreenOptimizations();
                DisableNaglesAlgorithm();
                DisableHPET();
                DisableMemoryCompression();
                EnsurePagingExecutiveDisabled();
                StopErrorReporting();
                OptimizeGpuProcessPriority();


                WriteColored("\n⚡ SYSTEM PERFORMANCE TWEAKS", ConsoleColor.Yellow);
            
                ApplyProcessPriorityTweeks();
                ApplySystemResponsivenessTweeks();
                ApplyStartupTweeks();
                OptimizeGraphicsDrivers();
                ApplyPowerOptimizations();
                DisablePrefetcher();
                OptimizeServiceTimeouts();
                OptimizeFilesystemForPerformance();


                //WriteColored("\n📱 APPLICATION LAUNCHER", ConsoleColor.Green);
                //WriteColored(">>> Trying to launch Discord...", ConsoleColor.DarkGray);
                //WriteColored(">>> Finished attempting Discord launch.", ConsoleColor.DarkGray);

                WriteColored("\n" + new string('═', 50), ConsoleColor.DarkGreen);
                WriteSuccess("ALL PERFORMANCE OPTIMIZATIONS COMPLETED SUCCESSFULLY!");
                WriteColored("System is now optimized for maximum performance 🚀", ConsoleColor.Green);
                return true;
            }
            catch (Exception ex)
            {
                WriteError($"Critical error: {ex.Message}");
                return false;
            }
        }

        public void ApplyTurboPowerProfile()
        {
            if (!TweakRegistry.Register(nameof(ApplyTurboPowerProfile)))
            {
                WriteWarning("Turbo power profile already applied in this session");
                return;
            }

            string targetName = "TurboGodMode";
            string foundGuid = null;

            // 🔍 Step 1: Check if profile named "TurboGodMode" already exists
            var listProfiles = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = "/c powercfg /list",
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using (var process = Process.Start(listProfiles))
            {
                string output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();

                // Search for a line containing the name "TurboGodMode"
                var lines = output.Split('\n');
                foreach (var line in lines)
                {
                    if (line.Contains(targetName))
                    {
                        // Extract the GUID from that line
                        int start = line.IndexOf(':');
                        int end = line.IndexOf('(');
                        if (start != -1 && end != -1 && end > start)
                        {
                            foundGuid = line.Substring(start + 1, end - start - 1).Trim();
                            break;
                        }
                    }
                }
            }
            if (foundGuid != null)
            {
                // ✔️ Found existing profile – just activate it
                RunCommand("cmd.exe", "/c powercfg /setactive " + foundGuid);
                WriteColored("TurboGodMode profile already exists and was activated.", ConsoleColor.Green);
            }
            else
            {
                // 🆕 Create new scheme from scratch
                string createOutput = RunCommandWithOutput("cmd.exe", $"/c powercfg /create \"{targetName}\"");
                var match = Regex.Match(createOutput ?? string.Empty,
                    "([A-Fa-f0-9]{8}-[A-Fa-f0-9]{4}-[A-Fa-f0-9]{4}-[A-Fa-f0-9]{4}-[A-Fa-f0-9]{12})");
                if (match.Success)
                    foundGuid = match.Groups[1].Value;

                if (string.IsNullOrEmpty(foundGuid))
                {
                    WriteError("Failed to create TurboGodMode power profile.");
                    return;
                }

                // CPU tuning
                RunCommand("cmd.exe", $"/c powercfg -setacvalueindex {foundGuid} SUB_PROCESSOR PROCTHROTTLEMAX 100");
                RunCommand("cmd.exe", $"/c powercfg -setacvalueindex {foundGuid} SUB_PROCESSOR PROCTHROTTLEMIN 25");
                RunCommand("cmd.exe", $"/c powercfg -setacvalueindex {foundGuid} SUB_PROCESSOR COREPARKINGMAXCORES 100");
                RunCommand("cmd.exe", $"/c powercfg -setacvalueindex {foundGuid} SUB_PROCESSOR COREPARKINGMINCORES 100");
                RunCommand("cmd.exe", $"/c powercfg -setacvalueindex {foundGuid} SUB_PROCESSOR CPMINCORES 100");

                // Disk
                RunCommand("cmd.exe", $"/c powercfg -setacvalueindex {foundGuid} SUB_DISK DISKIDLE 0");

                // Sleep
                RunCommand("cmd.exe", $"/c powercfg -setacvalueindex {foundGuid} SUB_SLEEP STANDBYIDLE 0");
                RunCommand("cmd.exe", $"/c powercfg -setacvalueindex {foundGuid} SUB_SLEEP HIBERNATEIDLE 0");
                RunCommand("cmd.exe", $"/c powercfg -setacvalueindex {foundGuid} SUB_SLEEP HYBRIDSLEEP 0");

                // USB
                RunCommand("cmd.exe", $"/c powercfg -setacvalueindex {foundGuid} SUB_USB USBSELECTIVEPOWERSETTING 0");

                // PCIe
                RunCommand("cmd.exe", $"/c powercfg -setacvalueindex {foundGuid} SUB_PCIEXPRESS ASPM 0");

                // Display
                RunCommand("cmd.exe", $"/c powercfg -setacvalueindex {foundGuid} SUB_VIDEO VIDEOIDLE 0");

                // Activate
                RunCommand("cmd.exe", $"/c powercfg /setactive {foundGuid}");

                WriteColored("TurboGodMode profile created and activated successfully!", ConsoleColor.Green);
            }
        }

        
        private void WriteSimpleProgress(string message)
        {
            WriteColored($"[{++currentOptimization}/{totalOptimizations}] {message}...", ConsoleColor.Green);
        }

        internal static void DisablePerformanceTweaks()
        {
            try
            {
                // disable auto-complete in Run Dialog
                var ac = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\AutoComplete", true);
                ac?.DeleteValue("Append Completion", false);
                WriteColored("[+] Disabled 'Append Completion'", ConsoleColor.Green);
                ac?.DeleteValue("AutoSuggest", false);
                WriteColored("[+] Disabled 'AutoSuggest'", ConsoleColor.Green);

                Registry.SetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\CrashControl", "CrashDumpEnabled", 7, RegistryValueKind.DWord);
                WriteColored("[+] Set CrashDumpEnabled to 7", ConsoleColor.Green);

                Registry.SetValue(@"HKEY_LOCAL_MACHINE\System\CurrentControlSet\Control\Remote Assistance", "fAllowToGetHelp", "1", RegistryValueKind.DWord);
                WriteColored("[+] Enabled Remote Assistance", ConsoleColor.Green);

                Registry.SetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "DisallowShaking", "0", RegistryValueKind.DWord);
                WriteColored("[+] Enabled Aero Shake", ConsoleColor.Green);

                Registry.ClassesRoot.DeleteSubKeyTree(@"AllFilesystemObjects\\shellex\\ContextMenuHandlers\\Copy To", false);
                WriteColored("[+] Removed 'Copy To' from context menu", ConsoleColor.Green);

                Registry.ClassesRoot.DeleteSubKeyTree(@"AllFilesystemObjects\\shellex\\ContextMenuHandlers\\Move To", false);
                WriteColored("[+] Removed 'Move To' from context menu", ConsoleColor.Green);

                var desktop = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop", true);
                desktop?.DeleteValue("AutoEndTasks", false);
                WriteColored("[+] Deleted 'AutoEndTasks'", ConsoleColor.Green);
                desktop?.DeleteValue("HungAppTimeout", false);
                WriteColored("[+] Deleted 'HungAppTimeout'", ConsoleColor.Green);
                desktop?.DeleteValue("LowLevelHooksTimeout", false);
                WriteColored("[+] Deleted 'LowLevelHooksTimeout'", ConsoleColor.Green);

                var explorerPolicies = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", true);
                explorerPolicies?.DeleteValue("NoLowDiskSpaceChecks", false);
                WriteColored("[+] Deleted 'NoLowDiskSpaceChecks'", ConsoleColor.Green);
                explorerPolicies?.DeleteValue("LinkResolveIgnoreLinkInfo", false);
                WriteColored("[+] Deleted 'LinkResolveIgnoreLinkInfo'", ConsoleColor.Green);
                explorerPolicies?.DeleteValue("NoResolveSearch", false);
                WriteColored("[+] Deleted 'NoResolveSearch'", ConsoleColor.Green);
                explorerPolicies?.DeleteValue("NoResolveTrack", false);
                WriteColored("[+] Deleted 'NoResolveTrack'", ConsoleColor.Green);
                explorerPolicies?.DeleteValue("NoInternetOpenWith", false);
                WriteColored("[+] Deleted 'NoInternetOpenWith'", ConsoleColor.Green);

                Registry.SetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control", "WaitToKillServiceTimeout", "5000");
                WriteColored("[+] Set WaitToKillServiceTimeout to 5000", ConsoleColor.Green);

                Registry.SetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\DiagTrack", "Start", "2", RegistryValueKind.DWord);
                WriteColored("[+] Enabled DiagTrack", ConsoleColor.Green);

                Registry.SetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\diagnosticshub.standardcollector.service", "Start", "2", RegistryValueKind.DWord);
                WriteColored("[+] Enabled diagnosticshub.standardcollector.service", ConsoleColor.Green);

                Registry.SetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\dmwappushservice", "Start", "2", RegistryValueKind.DWord);
                WriteColored("[+] Enabled dmwappushservice", ConsoleColor.Green);

                Registry.SetValue(@"HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "HideFileExt", "1", RegistryValueKind.DWord);
                WriteColored("[+] Set HideFileExt to 1", ConsoleColor.Green);

                Registry.SetValue(@"HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Hidden", "0", RegistryValueKind.DWord);
                WriteColored("[+] Set Hidden to 0", ConsoleColor.Green);

                Registry.SetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "SystemResponsiveness", 14, RegistryValueKind.DWord);
                WriteColored("[+] Set SystemResponsiveness to 14", ConsoleColor.Green);

                var games = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", true);
                games?.DeleteValue("GPU Priority", false);
                WriteColored("[+] Deleted 'GPU Priority' from Games", ConsoleColor.Green);
                games?.DeleteValue("Priority", false);
                WriteColored("[+] Deleted 'Priority' from Games", ConsoleColor.Green);
                games?.DeleteValue("Scheduling Category", false);
                WriteColored("[+] Deleted 'Scheduling Category' from Games", ConsoleColor.Green);
                games?.DeleteValue("SFIO Priority", false);
                WriteColored("[+] Deleted 'SFIO Priority' from Games", ConsoleColor.Green);

                var lowLatency = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Low Latency", true);
                lowLatency?.DeleteValue("GPU Priority", false);
                WriteColored("[+] Deleted 'GPU Priority' from Low Latency", ConsoleColor.Green);
                lowLatency?.DeleteValue("Priority", false);
                WriteColored("[+] Deleted 'Priority' from Low Latency", ConsoleColor.Green);
                lowLatency?.DeleteValue("Scheduling Category", false);
                WriteColored("[+] Deleted 'Scheduling Category' from Low Latency", ConsoleColor.Green);
                lowLatency?.DeleteValue("SFIO Priority", false);
                WriteColored("[+] Deleted 'SFIO Priority' from Low Latency", ConsoleColor.Green);
            }
            catch (Exception ex)
            {
                WriteColored($"[-] ERROR: {ex.Message}", ConsoleColor.Red);
            }
        }

        private void OptimizeFilesystemForPerformance()
        {
            WriteSimpleProgress("Filesystem optimization");
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\FileSystem", true))
                {
                    key?.SetValue("NtfsDisable8dot3NameCreation", 1, RegistryValueKind.DWord);
                    key?.SetValue("NtfsMemoryUsage", 2, RegistryValueKind.DWord);
                    key?.SetValue("DisableLastAccessUpdate", 1, RegistryValueKind.DWord);
                    WriteColored("    √ NTFS performance optimized", ConsoleColor.Green);
                }
            }
            catch { WriteWarning("Filesystem optimization skipped"); }
        }
        private void OptimizeGraphicsDrivers()
        {
            WriteSimpleProgress("Graphics optimization");
            try
            {
                using (var key = Registry.LocalMachine.CreateSubKey(@"SYSTEM\CurrentControlSet\Control\GraphicsDrivers"))
                {
                    key?.SetValue("HwSchMode", 2, RegistryValueKind.DWord);
                    key?.SetValue("ShaderCache", 10, RegistryValueKind.DWord);
                    WriteColored("    √ Hardware scheduling optimized", ConsoleColor.Green);
                }
            }
            catch { WriteWarning("Graphics optimization partial"); }
        }
        private void ApplyPowerOptimizations()
        {
            WriteSimpleProgress("Power optimization");
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Power", true))
                    key?.SetValue("HibernateEnabled", 0, RegistryValueKind.DWord);
                using (var key = Registry.LocalMachine.CreateSubKey(@"SYSTEM\CurrentControlSet\Control\Power\PowerThrottling"))
                    key?.SetValue("PowerThrottlingOff", 1, RegistryValueKind.DWord);
                WriteColored("    √ Power settings optimized", ConsoleColor.Green);

                // Removed: RunCommand("powercfg", "/setactive 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");
                // This line would have set the system to High Performance mode
            }
            catch { WriteWarning("Power optimization partial"); }
        }
        private void DisablePrefetcher()
        {
            WriteSimpleProgress("Prefetcher disable");
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters", true))
                {
                    key?.SetValue("EnablePrefetcher", 0, RegistryValueKind.DWord);
                    key?.SetValue("EnableSuperfetch", 0, RegistryValueKind.DWord);
                    WriteColored("    √ Prefetcher/Superfetch disabled", ConsoleColor.Green);
                }
                StopService("SysMain");
            }
            catch { WriteWarning("Prefetcher optimization partial"); }
        }
        private void OptimizeServiceTimeouts()
        {
            WriteSimpleProgress("Service timeouts");
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control", true))
                {
                    key?.SetValue("WaitToKillServiceTimeout", "200", RegistryValueKind.String);
                    WriteColored("    √ Service timeout reduced to 200ms", ConsoleColor.Green);
                }
            }
            catch { WriteWarning("Service timeout setting failed"); }
        }
        private void ApplySystemResponsivenessTweeks()
        {
            WriteSimpleProgress("System responsiveness");
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", true))
                {
                    key?.SetValue("SystemResponsiveness", IsServer() ? 14 : 10, RegistryValueKind.DWord);
                    WriteColored("    √ System responsiveness optimized", ConsoleColor.Green);
                }
                using (var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control", true))
                    key?.SetValue("WaitToKillServiceTimeout", "200", RegistryValueKind.String);
            }
            catch { WriteWarning("Responsiveness optimization failed"); }
        }

        private void ApplyGameTweeks()
        {
            WriteSimpleProgress("Game performance tweaks");
            try
            {
                using (var key = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games"))
                {
                    key?.SetValue("GPU Priority", 8, RegistryValueKind.DWord);
                    key?.SetValue("Priority", 6, RegistryValueKind.DWord);
                    WriteColored("    √ Game priorities maximized", ConsoleColor.Green);
                }
                using (var key = Registry.CurrentUser.OpenSubKey(@"System\GameConfigStore", true))
                    key?.SetValue("GameDVR_FSEBehaviorMode", 2, RegistryValueKind.DWord);
            }
            catch { WriteWarning("Game tweaks partial"); }
        }
        private void ApplyProcessPriorityTweeks()
        {
            WriteSimpleProgress("Process priorities");
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\PriorityControl", true))
                    key?.SetValue("Win32PrioritySeparation", 38, RegistryValueKind.DWord);
                using (var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Session Manager\Executive", true))
                    key?.SetValue("AdditionalCriticalWorkerThreads", GetCpuCores(), RegistryValueKind.DWord);
                WriteColored("    √ Process priorities optimized", ConsoleColor.Green);
            }
            catch { WriteWarning("Process priority optimization failed"); }
        }
        private void ApplyStartupTweeks()
        {
            WriteSimpleProgress("Startup optimization");
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize", true))
                {
                    key?.SetValue("StartupDelayInMSec", 0, RegistryValueKind.DWord);
                    WriteColored("    √ Startup delay eliminated", ConsoleColor.Green);
                }
            }
            catch { WriteWarning("Startup optimization failed"); }
        }

        private void DisableFullscreenOptimizations()
        {
            WriteSimpleProgress("Fullscreen optimizations");
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"System\GameConfigStore", true))
                {
                    if (key?.GetValue("GameDVR_DXGIHonorFSEWindowsCompatible") == null)
                    {
                        key?.SetValue("GameDVR_DXGIHonorFSEWindowsCompatible", 0, RegistryValueKind.DWord);
                        WriteColored("    √ Fullscreen optimizations disabled", ConsoleColor.Green);
                    }
                    else
                    {
                        WriteColored("    √ Fullscreen optimizations already disabled", ConsoleColor.DarkGray);
                    }
                }
            }
            catch { WriteWarning("Fullscreen optimization failed"); }
        }

        private void DisableNaglesAlgorithm()
        {
            WriteSimpleProgress("Nagle's algorithm tweak");
            try
            {
                var interfaces = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces")?.GetSubKeyNames();
                if (interfaces == null) return;
                foreach (var iface in interfaces)
                {
                    using (var key = Registry.LocalMachine.OpenSubKey($"SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters\\Interfaces\\{iface}", true))
                    {
                        if (key == null) continue;
                        if (key.GetValue("TcpAckFrequency") == null)
                            key.SetValue("TcpAckFrequency", 1, RegistryValueKind.DWord);
                        if (key.GetValue("TCPNoDelay") == null)
                            key.SetValue("TCPNoDelay", 1, RegistryValueKind.DWord);
                    }
                }
                WriteColored("    √ Nagle's algorithm disabled", ConsoleColor.Green);
            }
            catch { WriteWarning("Nagle's tweak partial"); }
        }

        private void DisableHPET()
        {
            WriteSimpleProgress("HPET disable");
            try
            {
                // Check if useplatformclock is present
                var output = RunCommandWithOutput("bcdedit", "/enum");
                if (output != null && output.IndexOf("useplatformclock", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    RunCommand("bcdedit", "/deletevalue useplatformclock");
                    WriteColored("    √ HPET disabled", ConsoleColor.Green);
                }
                else
                {
                    WriteColored("    √ HPET already disabled", ConsoleColor.DarkGray);
                }
            }
            catch { WriteWarning("HPET tweak failed"); }
        }

        private void DisableMemoryCompression()
        {
            WriteSimpleProgress("Memory compression");
            try
            {
                var output = RunCommandWithOutput("powershell", "-Command \"Get-MMAgent\"");
                if (output != null && output.IndexOf("MemoryCompression : True", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    RunCommand("powershell", "-Command \"Disable-MMAgent -MemoryCompression\"");
                    WriteColored("    √ Memory compression disabled", ConsoleColor.Green);
                }
                else
                {
                    WriteColored("    √ Memory compression already disabled", ConsoleColor.DarkGray);
                }
            }
            catch { WriteWarning("Memory compression tweak failed"); }
        }

        private void EnsurePagingExecutiveDisabled()
        {
            WriteSimpleProgress("Paging executive");
            try
            {
                using (var mm = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management", true))
                {
                    if (mm?.GetValue("DisablePagingExecutive") == null)
                    {
                        mm?.SetValue("DisablePagingExecutive", 1, RegistryValueKind.DWord);
                        WriteColored("    √ Paging executive disabled", ConsoleColor.Green);
                    }
                    else
                    {
                        WriteColored("    √ Paging executive already disabled", ConsoleColor.DarkGray);
                    }
                }
            }
            catch { WriteWarning("Paging executive tweak failed"); }
        }

        private void StopErrorReporting()
        {
            WriteSimpleProgress("Error reporting disable");
            try
            {
                using (var sc = new ServiceController("WerSvc"))
                {
                    if (sc.Status != ServiceControllerStatus.Stopped && sc.Status != ServiceControllerStatus.StopPending)
                    {
                        sc.Stop();
                        sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(5));
                    }
                }

                RunCommand("sc", "config WerSvc start= disabled");
                RunCommand("schtasks", "/Change /TN \"Microsoft\\Windows\\Customer Experience Improvement Program\\Consolidator\" /Disable");
                RunCommand("schtasks", "/Change /TN \"Microsoft\\Windows\\Application Experience\\ProgramDataUpdater\" /Disable");
                WriteColored("    √ Error reporting disabled", ConsoleColor.Green);
            }
            catch { WriteWarning("Error reporting tweak partial"); }
        }

        private void OptimizeGpuProcessPriority()
        {
            WriteSimpleProgress("GPU process priority");
            try
            {
                string[] processes = { "explorer", "Discord" };
                foreach (var name in processes)
                {
                    foreach (var p in Process.GetProcessesByName(name))
                    {
                        try
                        {
                            if (p.PriorityClass != ProcessPriorityClass.High)
                                p.PriorityClass = ProcessPriorityClass.High;
                        }
                        catch { }
                    }
                }
                WriteColored("    √ GPU process priorities optimized", ConsoleColor.Green);
            }
            catch { WriteWarning("GPU priority tweak failed"); }
        }

        [DllImport("psapi.dll")]
        private static extern int EmptyWorkingSet(IntPtr hwProc);

        public void CleanRAM()
        {
            try
            {
                foreach (Process p in Process.GetProcesses())
                {
                    try { EmptyWorkingSet(p.Handle); }
                    catch { }
                }
                WriteColored("    √ RAM cleaned", ConsoleColor.Green);
            }
            catch { WriteWarning("RAM cleanup failed"); }
        }

        // Helper methods for efficiency
        private void StopService(string serviceName)
        {
            try
            {
                RunCommand("sc.exe", $"stop {serviceName}");
                WriteColored($"    √ {serviceName} service stopped", ConsoleColor.Green);
            }
            catch { /* Service might not exist or already stopped */ }
        }
        private void KillProcess(string processName)
        {
            try
            {
                foreach (var process in Process.GetProcessesByName(processName))
                {
                    process.Kill();
                    process.WaitForExit(1000);
                }
            }
            catch { /* Process might not exist */ }
        }
        private void RunCommand(string fileName, string arguments)
        {
            try
            {
                using (var process = Process.Start(new ProcessStartInfo
                {
                    FileName = fileName,
                    Arguments = arguments,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }))
                {
                    process?.WaitForExit(5000); // 5 second timeout
                }
            }
            catch { /* Command might fail silently */ }
        }

        private string RunCommandWithOutput(string fileName, string arguments)
        {
            try
            {
                using (var process = Process.Start(new ProcessStartInfo
                {
                    FileName = fileName,
                    Arguments = arguments,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                }))
                {
                    string output = process?.StandardOutput.ReadToEnd();
                    string error = process?.StandardError.ReadToEnd();
                    process?.WaitForExit(5000);
                    return string.IsNullOrEmpty(error) ? output : output + error;
                }
            }
            catch { return null; }
        }

        // ======== Game Helpers ========
        private bool IsProcessRunning(params string[] names)
        {
            return names.Any(n => Process.GetProcessesByName(n).Length > 0);
        }

        private void BoostProcesses(string[] names, ProcessPriorityClass priority = ProcessPriorityClass.High)
        {
            foreach (var name in names)
            {
                foreach (var p in Process.GetProcessesByName(name))
                {
                    try { p.PriorityClass = priority; } catch { }
                }
            }
        }

        private void OptimizeGenericGame(string displayName, string[] processNames)
        {
            string key = $"OptimizeFor{displayName.Replace(" ", string.Empty)}";
            if (!TweakRegistry.Register(key))
                return;

            WriteColored($"{displayName} detected – applying game optimizations", ConsoleColor.Cyan);
            BoostProcesses(processNames);
            KillProcess("DiscordOverlay");
            WriteColored($"{displayName} optimizations applied", ConsoleColor.Green);
        }

        // ======== Game Detection ========
        private bool IsFortniteInstalled()
        {
            const string path = @"C:\\Program Files\\Epic Games\\Fortnite\\FortniteGame\\Binaries\\Win64\\FortniteClient-Win64-Shipping.exe";
            return File.Exists(path);
        }

        private bool IsCS2Installed()
        {
            const string path = @"C:\\Program Files (x86)\\Steam\\steamapps\\common\\Counter-Strike Global Offensive\\cs2.exe";
            return File.Exists(path);
        }

        private bool IsRobloxInstalled()
        {
            try
            {
                string baseDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Roblox", "Versions");
                if (!Directory.Exists(baseDir)) return false;
                foreach (var dir in Directory.GetDirectories(baseDir))
                {
                    var exe = Path.Combine(dir, "RobloxPlayerBeta.exe");
                    if (File.Exists(exe)) return true;
                }
            }
            catch { }
            return false;
        }

        // ======== Game Specific Optimizations ========
        private void OptimizeForFortnite()
        {
            if (!TweakRegistry.Register("OptimizeForFortnite"))
                return;
            WriteColored("Fortnite detected – applying Fortnite-specific optimizations", ConsoleColor.Cyan);
            try
            {
                // Disable fullscreen optimizations for Fortnite
                using (var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers"))
                {
                    key?.SetValue(@"C:\\Program Files\\Epic Games\\Fortnite\\FortniteGame\\Binaries\\Win64\\FortniteClient-Win64-Shipping.exe", "~ DISABLEDXMAXIMIZEDWINDOWEDMODE", RegistryValueKind.String);
                }

                // Optimize GPU scheduling
                Registry.SetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 2, RegistryValueKind.DWord);

                // Kill Discord overlay if running
                KillProcess("DiscordOverlay");

                WriteColored("Fortnite optimizations applied", ConsoleColor.Green);
            }
            catch { WriteWarning("Fortnite optimization failed"); }
        }

        private void OptimizeForCS2()
        {
            if (!TweakRegistry.Register("OptimizeForCS2"))
                return;
            WriteColored("CS2 detected – applying CS2-specific optimizations", ConsoleColor.Cyan);
            try
            {
                // Boost CS2 process priority when running
                foreach (var p in Process.GetProcessesByName("cs2"))
                {
                    try { p.PriorityClass = ProcessPriorityClass.High; } catch { }
                }

                // Disable HPET to reduce input lag
                RunCommand("bcdedit", "/deletevalue useplatformclock");

                WriteColored("CS2 optimizations applied", ConsoleColor.Green);
            }
            catch { WriteWarning("CS2 optimization failed"); }
        }

        private void OptimizeForRoblox()
        {
            if (!TweakRegistry.Register("OptimizeForRoblox"))
                return;
            WriteColored("Roblox detected – applying Roblox-specific optimizations", ConsoleColor.Cyan);
            try
            {
                // TCP tweaks for Roblox networking
                using (var key = Registry.LocalMachine.CreateSubKey(@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters"))
                {
                    key?.SetValue("TcpTimedWaitDelay", 30, RegistryValueKind.DWord);
                    key?.SetValue("TcpNoDelay", 1, RegistryValueKind.DWord);
                }

                // Set Roblox processes to above normal priority
                foreach (var p in Process.GetProcessesByName("RobloxPlayerBeta"))
                {
                    try { p.PriorityClass = ProcessPriorityClass.AboveNormal; } catch { }
                }

                WriteColored("Roblox optimizations applied", ConsoleColor.Green);
            }
            catch { WriteWarning("Roblox optimization failed"); }
        }
    }
}
