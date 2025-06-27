using Microsoft.Win32;
using System;   
using System.Diagnostics;
using System.ServiceProcess;
namespace Tweeks
{
    internal class Windows : SystemInfo
    {

        private static readonly TimeSpan ServiceStopTimeout = TimeSpan.FromSeconds(5);

        public bool Apply()
        {
            if (!TweakRegistry.Register(nameof(Windows) + ".Apply"))
            {
                WriteWarning("Windows optimizations already applied in this session");
                return false;
            }
            WriteColored("\n🚀 Windows OPTIMIZATION", ConsoleColor.Cyan);
            WriteColored("════════════════════════════════════", ConsoleColor.DarkCyan);

            try
            {


                WriteColored("\n⚡ SYSTEM PERFORMANCE TWEAKS", ConsoleColor.Yellow);

                DisableSearchIndexing();
                DisableTransparencyEffects();
                DisableVisualEffects();
                DisableXboxScheduledTasks();
                DisableXboxLive();
                DisableAutomaticUpdates();
                DisableStoreUpdates();
                DisableOneDrive();
                DisableCortana();
                EnableGamingMode();


                WriteColored("\n🖥️ DESKTOP OPTIMIZATION", ConsoleColor.Blue);

                DesktopTweeks();
                DisableGameBar();
                DisableBackgroundApps();


                WriteColored("\n" + new string('═', 50), ConsoleColor.DarkGreen);
                WriteSuccess("ALL Windows OPTIMIZATIONS COMPLETED SUCCESSFULLY!");
                WriteColored("System is now optimized for maximum performance 🚀", ConsoleColor.Green);
                return true;
            }
            catch (Exception ex)
            {
                WriteError($"Critical error: {ex.Message}");
                return false;
            }
        }

        internal static void EnableGamingMode()
        {
            Registry.SetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", "2", RegistryValueKind.DWord);
            Registry.SetValue(@"HKEY_CURRENT_USER\Software\Microsoft\GameBar", "AllowAutoGameMode", 1, RegistryValueKind.DWord);
            Registry.SetValue(@"HKEY_CURRENT_USER\Software\Microsoft\GameBar", "AutoGameModeEnabled", 1, RegistryValueKind.DWord);
            Registry.SetValue(@"HKEY_CURRENT_USER\System\GameConfigStore", "GameDVR_FSEBehaviorMode", 2, RegistryValueKind.DWord);
        }

        internal static void DisableCortana()
        {
            Registry.SetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\SearchSettings", "IsDeviceSearchHistoryEnabled", "0", RegistryValueKind.DWord);
            Registry.SetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowCortana", "0", RegistryValueKind.DWord);
            Registry.SetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\Windows Search", "DisableWebSearch", "1", RegistryValueKind.DWord);
            Registry.SetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\Windows Search", "ConnectedSearchUseWeb", "0", RegistryValueKind.DWord);
            Registry.SetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\Windows Search", "ConnectedSearchUseWebOverMeteredConnections", "0", RegistryValueKind.DWord);

            Registry.SetValue(@"HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\Search", "HistoryViewEnabled", "0", RegistryValueKind.DWord);
            Registry.SetValue(@"HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\Search", "DeviceHistoryEnabled", "0", RegistryValueKind.DWord);

            Registry.SetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Search", "AllowSearchToUseLocation", "0", RegistryValueKind.DWord);
            Registry.SetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Search", "BingSearchEnabled", "0", RegistryValueKind.DWord);
            Registry.SetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Search", "CortanaConsent", "0", RegistryValueKind.DWord);
            Registry.SetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowCloudSearch", "0", RegistryValueKind.DWord);
        }

        internal static void DisableXboxLive()
        {
            string[] services = {
            "XboxNetApiSvc", "XblAuthManager", "XblGameSave", "XboxGipSvc", "xbgm"
        };

            foreach (string name in services)
            {
                Try(() =>
                {
                    using (var sc = new ServiceController(name))
                    if (sc.Status != ServiceControllerStatus.Stopped &&
                        sc.Status != ServiceControllerStatus.StopPending)
                    {
                        sc.Stop();
                        sc.WaitForStatus(ServiceControllerStatus.Stopped, ServiceStopTimeout);
                    }
                });

                Try(() =>
                    Registry.SetValue(
                        @"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\" + name,
                        "Start", 4, RegistryValueKind.DWord));
            }

            DisableXboxScheduledTasks();
        }

        private static void DisableXboxScheduledTasks()
        {
            string[] tasks =
            {
                @"\Microsoft\XblGameSave\XblGameSaveTask",
                @"\Microsoft\XblGameSave\XblGameSaveTaskLogon"
            };

            foreach (string task in tasks)
            {
                Try(() =>
                {
                    using (var proc = Process.Start(new ProcessStartInfo
                    {
                        FileName = "schtasks",
                        Arguments = $"/change /tn {task} /disable",
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }))
                    {
                        proc?.WaitForExit(5000);
                    }
                });
            }
        }

        internal static void DisableAutomaticUpdates()
        {
            Registry.SetValue(@"HKEY_USERS\S-1-5-20\Software\Microsoft\Windows\CurrentVersion\DeliveryOptimization\Settings", "DownloadMode", "0", RegistryValueKind.DWord);
            Registry.SetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings", "UxOption", "1", RegistryValueKind.DWord);
            Registry.SetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", "NoAutoUpdate", "0", RegistryValueKind.DWord);
            Registry.SetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", "AUOptions", "2", RegistryValueKind.DWord);
            Registry.SetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", "NoAutoRebootWithLoggedOnUsers", "1", RegistryValueKind.DWord);
            Registry.SetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\DeliveryOptimization\Config", "DODownloadMode", "0", RegistryValueKind.DWord);
            Registry.SetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Speech", "AllowSpeechModelUpdate", 0);

        }
        internal static void DisableStoreUpdates()
        {
            Registry.SetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SilentInstalledAppsEnabled", "0", RegistryValueKind.DWord);
            Registry.SetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\CloudContent", "DisableSoftLanding", "1", RegistryValueKind.DWord);
            Registry.SetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "PreInstalledAppsEnabled", "0", RegistryValueKind.DWord);
            Registry.SetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\CloudContent", "DisableWindowsConsumerFeatures", "1", RegistryValueKind.DWord);
            Registry.SetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "OemPreInstalledAppsEnabled", "0", RegistryValueKind.DWord);
            Registry.SetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\WindowsStore", "AutoDownload", "2", RegistryValueKind.DWord);
        }

        internal static void DisableOneDrive()
        {
            Registry.SetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\OneDrive", "DisableFileSyncNGSC", "1", RegistryValueKind.DWord);
        }

        private byte currentOptimization = 0;
        private const byte totalOptimizations = 12;

        private void WriteSimpleProgress(string message)
        {
            WriteColored($"[{++currentOptimization}/{totalOptimizations}] {message}...", ConsoleColor.Green);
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

        private void DisableGameBar()
        {
            WriteSimpleProgress("Disabling Game Bar");
            try
            {
                KillProcess("GameBar");
                WriteColored("    √ Game Bar process terminated", ConsoleColor.Green);
            }
            catch
            {
                WriteWarning("Failed to terminate Game Bar process");
            }
            try
            {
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

                using (var key = Registry.CurrentUser.OpenSubKey(@"System\GameConfigStore", writable: true))
                {
                    key?.SetValue("GameDVR_Enabled", 0, RegistryValueKind.DWord);
                }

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

        private void DesktopTweeks()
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

        private void StopService(string serviceName)
        {
            try
            {
                RunCommand("sc.exe", $"stop {serviceName}");
                WriteColored($"    √ {serviceName} service stopped", ConsoleColor.Green);
            }
            catch { }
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
            catch { }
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
                    process?.WaitForExit(5000);
                }
            }
            catch { }
        }

        private static void Try(Action action)
        {
            try { action(); }
            catch (Exception ex) { Console.WriteLine(ex.Message); }
        }

    }
}
