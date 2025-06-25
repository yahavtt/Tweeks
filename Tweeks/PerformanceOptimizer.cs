using System;
using Microsoft.Win32;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Linq;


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
            WriteColored("\n🚀 PERFORMANCE OPTIMIZATION SUITE", ConsoleColor.Cyan);
            WriteColored("════════════════════════════════════", ConsoleColor.DarkCyan);
            try
            {
                WriteColored("\n🎮 GAMING PERFORMANCE BOOST", ConsoleColor.Magenta);
                DisablePerformanceTweaks();
                ApplyGameTweeks();
                EnableGameMode();
                

                WriteColored("\n⚡ SYSTEM PERFORMANCE TWEAKS", ConsoleColor.Yellow);
            
                ApplyProcessPriorityTweeks();
                ApplySystemResponsivenessTweeks();
                ApplyStartupTweeks();
                DisableSearchIndexing();
                DisableTransparencyEffects();
                OptimizeGraphicsDrivers();
                ApplyPowerOptimizations();
                DisablePrefetcher();
                OptimizeServiceTimeouts();
                DisableVisualEffects();
                OptimizeFilesystemForPerformance();

                WriteColored("\n🖥️ DESKTOP OPTIMIZATION", ConsoleColor.Blue);
                DesktopTweeks();
                DisableGameBar();
                DisableBackgroundApps();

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

                // מחפש שורה שמכילה את השם "TurboGodMode"
                var lines = output.Split('\n');
                foreach (var line in lines)
                {
                    if (line.Contains(targetName))
                    {
                        // דוגם את ה-GUID מהשורה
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
                // 🆕 Not found – duplicate Ultimate and rename
                RunCommand("cmd.exe", "/c powercfg /duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61");
                RunCommand("cmd.exe", "/c powercfg -changename SCHEME_CURRENT \"TurboGodMode\"");

                // CPU tuning
                RunCommand("cmd.exe", "/c powercfg -setacvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMAX 100");
                RunCommand("cmd.exe", "/c powercfg -setacvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMIN 25");
                RunCommand("cmd.exe", "/c powercfg -setacvalueindex SCHEME_CURRENT SUB_PROCESSOR COREPARKINGMAXCORES 100");
                RunCommand("cmd.exe", "/c powercfg -setacvalueindex SCHEME_CURRENT SUB_PROCESSOR COREPARKINGMINCORES 100");
                RunCommand("cmd.exe", "/c powercfg -setacvalueindex SCHEME_CURRENT SUB_PROCESSOR CPMINCORES 100");

                // Disk
                RunCommand("cmd.exe", "/c powercfg -setacvalueindex SCHEME_CURRENT SUB_DISK DISKIDLE 0");

                // Sleep
                RunCommand("cmd.exe", "/c powercfg -setacvalueindex SCHEME_CURRENT SUB_SLEEP STANDBYIDLE 0");
                RunCommand("cmd.exe", "/c powercfg -setacvalueindex SCHEME_CURRENT SUB_SLEEP HIBERNATEIDLE 0");
                RunCommand("cmd.exe", "/c powercfg -setacvalueindex SCHEME_CURRENT SUB_SLEEP HYBRIDSLEEP 0");

                // USB
                RunCommand("cmd.exe", "/c powercfg -setacvalueindex SCHEME_CURRENT SUB_USB USBSELECTIVEPOWERSETTING 0");

                // PCIe
                RunCommand("cmd.exe", "/c powercfg -setacvalueindex SCHEME_CURRENT SUB_PCIEXPRESS ASPM 0");

                // Display
                RunCommand("cmd.exe", "/c powercfg -setacvalueindex SCHEME_CURRENT SUB_VIDEO VIDEOIDLE 0");

                // Activate
                RunCommand("cmd.exe", "/c powercfg /setactive SCHEME_CURRENT");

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
        private void DisableSearchIndexing()
        {
            WriteSimpleProgress("Windows Search disable");
            try
            {
                using (var key = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Microsoft\Windows Search"))
                    key?.SetValue("SetupCompletedSuccessfully", 0, RegistryValueKind.DWord);
                using (var key = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Policies\Microsoft\Windows\Windows Search"))
                    key?.SetValue("DisableIndexing", 1, RegistryValueKind.DWord);
                WriteColored("    √ Search indexing disabled", ConsoleColor.Green);

                StopService("WSearch");
            }
            catch { WriteWarning("Search indexing partially disabled"); }
        }
        private void DisableTransparencyEffects()
        {
            WriteSimpleProgress("Transparency disable");
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", true))
                {
                    key?.SetValue("EnableTransparency", 0, RegistryValueKind.DWord);
                    WriteColored("    √ Visual transparency disabled", ConsoleColor.Green);
                }
            }
            catch { WriteWarning("Transparency setting failed"); }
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

                // הוסר: RunCommand("powercfg", "/setactive 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");
                // השורה הזו הייתה מגדירה את המחשב למצב ביצועים גבוהים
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
        private void DisableVisualEffects()
        {
            WriteSimpleProgress("Visual effects disable");
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects"))
                    key?.SetValue("VisualFXSetting", 2, RegistryValueKind.DWord);
                using (var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop\WindowMetrics", true))
                    key?.SetValue("MinAnimate", "0", RegistryValueKind.String);
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", true))
                {
                    key?.SetValue("TaskbarAnimations", 0, RegistryValueKind.DWord);
                    key?.SetValue("ListviewShadow", 0, RegistryValueKind.DWord);
                    key?.SetValue("ListviewAlphaSelect", 0, RegistryValueKind.DWord);
                }
                WriteColored("    √ Visual effects disabled", ConsoleColor.Green);
            }
            catch { WriteWarning("Visual effects partial disable"); }
        }
        private void EnableGameMode()
        {
            WriteSimpleProgress("Game Mode enable");
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\GameBar"))
                {
                    key.SetValue("AutoGameModeEnabled", 1, RegistryValueKind.DWord);
                    WriteColored("    √ Windows Game Mode enabled", ConsoleColor.Green);
                }
            }
            catch { WriteWarning("Game Mode activation failed"); }
        }
        private void DisableBackgroundApps()
        {
            WriteSimpleProgress("Background apps disable");
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", true))
                    key?.SetValue("GlobalUserDisabled", 1, RegistryValueKind.DWord);
                using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\Microsoft\Windows\AppPrivacy", true))
                    key?.SetValue("LetAppsRunInBackground", 2, RegistryValueKind.DWord);
                WriteColored("    √ Background apps disabled", ConsoleColor.Green);
            }
            catch { WriteWarning("Background apps partial disable"); }
        }
        internal void DisableGameBar()
        {
            WriteSimpleProgress("Disabling Game Bar");
            try
            {
                // ניסיון לסגור את התהליך "GameBar"
                KillProcess("GameBar");
                WriteColored("    √ Game Bar process terminated", ConsoleColor.Green);
            }
            catch
            {
                WriteWarning("Failed to terminate Game Bar process");
            }
            try
            {
                // עדכון ערכי Registry תחת CurrentUser
                using (var key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\GameDVR", writable: true))
                {
                    key?.SetValue("AppCaptureEnabled", 0, RegistryValueKind.DWord);
                    key?.SetValue("AudioCaptureEnabled", 0, RegistryValueKind.DWord);
                    key?.SetValue("CursorCaptureEnabled", 0, RegistryValueKind.DWord);
                    key?.SetValue("GameDVR_Enabled", 0, RegistryValueKind.DWord);
                }
                using (var key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\GameBar", writable: true))
                {
                    key?.SetValue("UseNexusForGameBarEnabled", 0, RegistryValueKind.DWord);
                    key?.SetValue("ShowStartupPanel", 0, RegistryValueKind.DWord);
                }

                // עדכון ערך Registry תחת System
                using (var key = Registry.CurrentUser.OpenSubKey(@"System\GameConfigStore", writable: true))
                {
                    key?.SetValue("GameDVR_Enabled", 0, RegistryValueKind.DWord);
                }

                // עדכון ערך Registry תחת LocalMachine - צריך להריץ עם הרשאות מנהל
                using (var key = Registry.LocalMachine.OpenSubKey(@"Software\Policies\Microsoft\Windows\GameDVR", writable: true))
                {
                    key?.SetValue("AllowGameDVR", 0, RegistryValueKind.DWord);
                }
                WriteColored("    √ Registry keys updated successfully", ConsoleColor.Green);
            }
            catch
            {
                WriteWarning("Partial or full failure updating Registry keys");
            }
        }
        public void DesktopTweeks()
        {
            WriteSimpleProgress("Desktop tweaks");
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop", true))
                {
                    key?.SetValue("VisualFXSetting", 2, RegistryValueKind.DWord);
                    key?.SetValue("DragFullWindows", 0, RegistryValueKind.DWord);
                    key?.SetValue("MenuAnim", 0, RegistryValueKind.DWord);
                    key?.SetValue("ListBoxSmoothScrolling", 0, RegistryValueKind.DWord);
                    key?.SetValue("MenuShowDelay", 0, RegistryValueKind.DWord);
                    key?.SetValue("WaitToKillAppTimeout", 2000, RegistryValueKind.DWord);
                    WriteColored("    √ Desktop tweaks applied", ConsoleColor.Green);
                }
            }
            catch { WriteWarning("Desktop tweaks partial"); }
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
                    CreateNoWindow = true,
                    RedirectStandardOutput = true
                }))
                {
                    process?.WaitForExit(5000); // 5 second timeout
                }
            }
            catch { /* Command might fail silently */ }
        }
    }
}