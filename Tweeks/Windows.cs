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
            WriteColored("\n🚀 Windows OPTIMIZATION", ConsoleColor.Cyan);
            WriteColored("════════════════════════════════════", ConsoleColor.DarkCyan);

            try
            {


                WriteColored("\n⚡ SYSTEM PERFORMANCE TWEAKS", ConsoleColor.Yellow);

                //ApplyProcessPriorityTweeks();
                //ApplySystemResponsivenessTweeks();
                //ApplyStartupTweeks();
                //DisableSearchIndexing();
                //DisableTransparencyEffects();
                //OptimizeGraphicsDrivers();
                //ApplyPowerOptimizations();
                //DisablePrefetcher();
                //OptimizeServiceTimeouts();
                //DisableVisualEffects();
                //OptimizeFilesystemForPerformance();
                DisableXboxScheduledTasks();
                DisableXboxLive();
                DisableAutomaticUpdates();
                DisableStoreUpdates();


                WriteColored("\n🖥️ DESKTOP OPTIMIZATION", ConsoleColor.Blue);
                //DesktopTweeks();
                //DisableGameBar();
                //DisableBackgroundApps();
                DisableCortana();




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

        private static void Try(Action action)
        {
            try { action(); }
            catch (Exception ex) { Console.WriteLine(ex.Message); }
        }

    }
}
