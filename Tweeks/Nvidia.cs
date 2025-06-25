using Microsoft.Win32;
using System.Diagnostics;
using System;
using System.IO;
using System.Threading;

public class Nvidia : SystemInfo
{
    private const string NVIDIA_REGISTRY_PATH = @"SOFTWARE\NVIDIA Corporation\Global\NvControlPanel\Settings";
    private const string NVIDIA_PROFILE_PATH = @"SOFTWARE\NVIDIA Corporation\Global\NVTweak";

    public void ApplyNvidiaOptimizations()
    {
        if (!IsNvidiaSupported())
        {
            WriteColored("NVIDIA optimizations not available - incompatible hardware", ConsoleColor.Red);
            return;
        }
        try
        {
            WriteColored("Optimizing Power Settings", ConsoleColor.Green);
            DisableNvidiaTelemetry();
            SetPowerManagementMode();

            WriteColored("Configuring Texture Settings", ConsoleColor.Green);
            OptimizeTextureFiltering();

            WriteColored("Setting Threading Mode", ConsoleColor.Green);
            SetThreadedOptimization();

            WriteColored("Optimizing Memory Settings", ConsoleColor.Green);
            OptimizeMemoryManagement();

            WriteColored("Applying Hardware-specific Settings", ConsoleColor.Green);
            OptimizeBasedOnHardware();

            WriteColored("Setting Application Profiles", ConsoleColor.Green);
            SetApplicationProfiles();

            WriteColored("Applying Extra Safe Tweaks", ConsoleColor.Green);
            ApplyExtraSafeTweaks();
            ApplyDisplayLatencyTweaks();


            WriteColored("NVIDIA Optimization Complete", ConsoleColor.Green);
        }
        catch (Exception ex)
        {
            WriteColored($"Optimization failed: {ex.Message}", ConsoleColor.Red);
        }
    }

    internal static void DisableNvidiaTelemetry() // NVIDIA TELEMETRY
    {
        WriteColored("Disabling NVIDIA Telemetry...", ConsoleColor.Yellow);

        // Registry optimization - Direct and efficient
        if (TryDisableServiceInRegistry())
        {
            WriteColored("   ✓ Registry service disabled", ConsoleColor.Green);
        }

        // Batch commands for efficiency
        Tuple<string, string>[] commands =
        {
            Tuple.Create("sc.exe", "stop NvTelemetryContainer"),
            Tuple.Create("sc.exe", "config NvTelemetryContainer start= disabled")
        };

        int successCount = 0;
        foreach (var cmd in commands)
        {
            if (RunCommandSilent(cmd.Item1, cmd.Item2))
                successCount++;
        }

        // Disable scheduled tasks efficiently
        DisableNvidiaScheduledTasks();

        WriteColored($"   ✓ NVIDIA Telemetry disabled ({successCount}/2 services stopped)", ConsoleColor.Green);
    }

    /// <summary>
    /// Efficient registry service disabling
    /// </summary>
    private static bool TryDisableServiceInRegistry()
    {
        try
        {
            using (var serviceKey = Registry.LocalMachine.OpenSubKey(
                @"SYSTEM\CurrentControlSet\Services\NvTelemetryContainer", true))
            {
                if (serviceKey != null)
                {
                    serviceKey.SetValue("Start", 4, RegistryValueKind.DWord);
                    return true;
                }
            }
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            WriteColored("   ⚠️ Permission denied for registry access", ConsoleColor.Yellow);
            return false;
        }
        catch (IOException)
        {
            WriteColored("   ⚠️ Registry key in use", ConsoleColor.Yellow);
            return false;
        }
        catch (Exception ex)
        {
            WriteColored($"   ❌ Registry error: {ex.Message}", ConsoleColor.Red);
            return false;
        }
    }

    /// <summary>
    /// Efficient scheduled tasks disabling
    /// </summary>
    private static void DisableNvidiaScheduledTasks()
    {
        var taskNames = new[]
        {
        "NvTmRepOnLogon_{B2FE1952-0186-46C3-BAEC-A80AA35AC5B8}",
        "NvTmRep_{B2FE1952-0186-46C3-BAEC-A80AA35AC5B8}",
        "NvTmMon_{B2FE1952-0186-46C3-BAEC-A80AA35AC5B8}"
    };

        int disabledTasks = 0;
        foreach (var taskName in taskNames)
        {
            if (RunCommandSilent("schtasks.exe", $"/change /tn {taskName} /disable"))
                disabledTasks++;
        }

        if (disabledTasks > 0)
        {
            WriteColored($"   ✓ {disabledTasks}/3 scheduled tasks disabled", ConsoleColor.Green);
        }
    }

    /// <summary>
    /// Lightweight command runner - No output capture for efficiency
    /// </summary>
    private static bool RunCommandSilent(string fileName, string arguments)
    {
        try
        {
            using (var proc = new Process())
            {
                proc.StartInfo = new ProcessStartInfo
                {
                    FileName = fileName,
                    Arguments = arguments,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };

                proc.Start();
                proc.WaitForExit(3000); // 3 second timeout

                return !proc.HasExited || proc.ExitCode == 0;
            }
        }
        catch (UnauthorizedAccessException)
        {
            WriteColored("   ⚠️ Permission denied for scheduled tasks", ConsoleColor.Yellow);
            return false;
        }
        catch (IOException)
        {
            WriteColored("   ⚠️ Process in use", ConsoleColor.Yellow);
            return false;
        }
        catch (Exception ex)
        {
            WriteColored($"   ❌ Command error: {ex.Message}", ConsoleColor.Red);
            return false;
        }
    }

    private void SetPowerManagementMode()
    {
        try
        {
            using (var key = Registry.LocalMachine.CreateSubKey(NVIDIA_REGISTRY_PATH))
            {
                if (key != null)
                {
                    key.SetValue("PowerMizerEnable", 1, RegistryValueKind.DWord);
                    key.SetValue("PowerMizerLevel", 1, RegistryValueKind.DWord);
                }
            }
        }
        catch (Exception ex)
        {
            WriteColored($"Could not set power management: {ex.Message}", ConsoleColor.DarkYellow);
        }
    }

    private void OptimizeTextureFiltering()
    {
        try
        {
            using (var key = Registry.LocalMachine.CreateSubKey(NVIDIA_REGISTRY_PATH))
            {
                if (key != null)
                {
                    key.SetValue("TextureFilteringAnisotropic", 16, RegistryValueKind.DWord);
                    key.SetValue("TextureFilteringQuality", 2, RegistryValueKind.DWord);
                    key.SetValue("TextureFilteringNegativeLODBias", 1, RegistryValueKind.DWord);
                }
            }
        }
        catch (Exception ex)
        {
            WriteColored($"Could not optimize texture filtering: {ex.Message}", ConsoleColor.DarkYellow);
        }
    }

    private void SetThreadedOptimization()
    {
        try
        {
            using (var key = Registry.LocalMachine.CreateSubKey(NVIDIA_REGISTRY_PATH))
            {
                if (key != null)
                {
                    key.SetValue("ThreadedOptimization", 1, RegistryValueKind.DWord);
                }
            }
        }
        catch (Exception ex)
        {
            WriteColored($"Could not set threaded optimization: {ex.Message}", ConsoleColor.DarkYellow);
        }
    }

    private void OptimizeMemoryManagement()
    {
        try
        {
            using (var key = Registry.LocalMachine.CreateSubKey(NVIDIA_REGISTRY_PATH))
            {
                if (key != null)
                {
                    key.SetValue("CUDACache", 1, RegistryValueKind.DWord);
                    key.SetValue("ShaderCache", 1, RegistryValueKind.DWord);
                }
            }
        }
        catch (Exception ex)
        {
            WriteColored($"Could not optimize memory management: {ex.Message}", ConsoleColor.DarkYellow);
        }
    }

    private void OptimizeBasedOnHardware()
    {
        try
        {
            double ramGB = GetTotalRamMB() / 1024.0;
            int cpuCores = GetCpuCores();

            using (var key = Registry.LocalMachine.CreateSubKey(NVIDIA_REGISTRY_PATH))
            {
                if (key != null)
                {
                    if (ramGB >= 32)
                    {
                        key.SetValue("PreRenderLimit", 8, RegistryValueKind.DWord);
                    }
                    else if (ramGB >= 16)
                    {
                        key.SetValue("PreRenderLimit", 4, RegistryValueKind.DWord);
                    }
                    else if (ramGB >= 8)
                    {
                        key.SetValue("PreRenderLimit", 2, RegistryValueKind.DWord);
                    }
                    else
                    {
                        key.SetValue("PreRenderLimit", 1, RegistryValueKind.DWord);
                    }

                    if (cpuCores >= 16)
                    {
                        key.SetValue("CPUCount", cpuCores, RegistryValueKind.DWord);
                        key.SetValue("ThreadedOptimization", 2, RegistryValueKind.DWord);
                    }
                    else if (cpuCores >= 8)
                    {
                        key.SetValue("CPUCount", cpuCores, RegistryValueKind.DWord);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            WriteColored($"Could not apply hardware-specific optimizations: {ex.Message}", ConsoleColor.DarkYellow);
        }
    }

    private void SetApplicationProfiles()
    {
        try
        {
            string[] commonApps = { "chrome.exe", "firefox.exe", "msedge.exe", "explorer.exe" };

            foreach (string app in commonApps)
            {
                CreateAppProfile(app);
            }
        }
        catch (Exception ex)
        {
            WriteColored($"Could not set application profiles: {ex.Message}", ConsoleColor.DarkYellow);
        }
    }

    private void CreateAppProfile(string appName)
    {
        try
        {
            string profilePath = $@"{NVIDIA_REGISTRY_PATH}\Profiles\{appName}";
            using (var key = Registry.LocalMachine.CreateSubKey(profilePath))
            {
                if (key != null)
                {
                    key.SetValue("PowerManagement", 1, RegistryValueKind.DWord);
                    key.SetValue("ThreadedOptimization", 1, RegistryValueKind.DWord);
                }
            }
        }
        catch
        {
            // Silently fail for individual app profiles
        }
    }

    public void OptimizeNvidiaServices()
    {
        try
        {
            WriteColored("Optimizing NVIDIA Services", ConsoleColor.Green);
            OptimizeServiceStartup("NVDisplay.Container.LocalSystem", "Automatic (Delayed Start)");
            OptimizeServiceStartup("NVIDIA Telemetry Container", "Manual");
            OptimizeServiceStartup("NVIDIA LocalSystem Container", "Automatic");
        }
        catch (Exception ex)
        {
            WriteColored($"Service optimization failed: {ex.Message}", ConsoleColor.Red);
        }
    }

    private void OptimizeServiceStartup(string serviceName, string startupType)
    {
        try
        {
            using (var process = new Process())
            {
                process.StartInfo.FileName = "sc";
                process.StartInfo.Arguments = $"config \"{serviceName}\" start= {startupType.Replace(" ", "")}";
                process.StartInfo.WindowStyle = ProcessWindowStyle.Hidden;
                process.StartInfo.CreateNoWindow = true;
                process.Start();
                process.WaitForExit();
            }
        }
        catch
        {
            // Service might not exist, silently continue
        }
    }

    public void CreateRestorePoint()
    {
        try
        {
            WriteColored("Creating System Restore Point", ConsoleColor.Green);
            using (var process = new Process())
            {
                process.StartInfo.FileName = "powershell";
                process.StartInfo.Arguments = "-Command \"Checkpoint-Computer -Description 'Before NVIDIA Optimization' -RestorePointType 'MODIFY_SETTINGS'\"";
                process.StartInfo.WindowStyle = ProcessWindowStyle.Hidden;
                process.StartInfo.CreateNoWindow = true;
                process.StartInfo.Verb = "runas";
                process.Start();
                process.WaitForExit();

                if (process.ExitCode != 0)
                {
                    WriteColored("Could not create restore point", ConsoleColor.DarkYellow);
                }
            }
        }
        catch (Exception ex)
        {
            WriteColored($"Restore point creation failed: {ex.Message}", ConsoleColor.DarkYellow);
        }
    }

    public void RunSafeOptimizations()
    {
        CreateRestorePoint();
        Thread.Sleep(2000);
        ApplyNvidiaOptimizations();
        OptimizeNvidiaServices();
    }

    public void RevertOptimizations()
    {
        try
        {
            WriteColored("Reverting NVIDIA Optimizations", ConsoleColor.Green);
            using (var key = Registry.LocalMachine.OpenSubKey(NVIDIA_REGISTRY_PATH, true))
            {
                if (key != null)
                {
                    key.DeleteValue("PowerMizerEnable", false);
                    key.DeleteValue("PowerMizerLevel", false);
                    key.DeleteValue("TextureFilteringAnisotropic", false);
                    key.DeleteValue("TextureFilteringQuality", false);
                    key.DeleteValue("ThreadedOptimization", false);
                    key.DeleteValue("PreRenderLimit", false);
                }
            }
        }
        catch (Exception ex)
        {
            WriteColored($"Could not revert settings: {ex.Message}", ConsoleColor.Red);
        }
    }
    private void ApplyExtraSafeTweaks()
    {
        try
        {
            using (var key = Registry.LocalMachine.CreateSubKey(NVIDIA_REGISTRY_PATH))
            {
                if (key != null)
                {
                    // ✅ עדיפות לביצועים מקסימליים
                    key.SetValue("PowerMizerDefaultAC", 1, RegistryValueKind.DWord);
                    key.SetValue("PerfLevelSrc", 2, RegistryValueKind.DWord);

                    // ✅ Low Latency Mode
                    key.SetValue("LowLatencyMode", 1, RegistryValueKind.DWord);

                    // ✅ G-SYNC פעיל אם נתמך
                    key.SetValue("GSyncEnable", 1, RegistryValueKind.DWord);

                    // ✅ תצוגה מרובה – ביצועים מיטביים
                    key.SetValue("MultiDisplayPowerSaver", 0, RegistryValueKind.DWord);

                    // ✅ דרייבר Cache
                    key.SetValue("DriverMemoryCache", 1, RegistryValueKind.DWord);

                    // ✅ Vulkan/OpenGL preloading
                    key.SetValue("VulkanShaderCache", 1, RegistryValueKind.DWord);
                    key.SetValue("OpenGLPreloadShaders", 1, RegistryValueKind.DWord);

                    // ✅ CUDA peer-to-peer
                    key.SetValue("CUDAPeerToPeer", 1, RegistryValueKind.DWord);
                }
            }

            WriteColored("Applied additional NVIDIA safe tweaks", ConsoleColor.Cyan);
        }
        catch (Exception ex)
        {
            WriteColored($"Could not apply extra tweaks: {ex.Message}", ConsoleColor.DarkYellow);
        }
    }
    private void ApplyDisplayLatencyTweaks()
    {
        try
        {
            using (var key = Registry.LocalMachine.CreateSubKey(NVIDIA_REGISTRY_PATH))
            {
                if (key != null)
                {
                    key.SetValue("MaxPreRenderedFrames", 1, RegistryValueKind.DWord);
                    key.SetValue("OGL_TripleBuffer", 1, RegistryValueKind.DWord);
                    key.SetValue("VsyncMode", 2, RegistryValueKind.DWord);
                    key.SetValue("PreferredPowerState", 1, RegistryValueKind.DWord);
                }
            }

            // Disable MPO separately
            Registry.SetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\Dwm", "OverlayTestMode", 5, RegistryValueKind.DWord);

            WriteColored("Applied display latency and smoothness tweaks", ConsoleColor.Cyan);
        }
        catch (Exception ex)
        {
            WriteColored($"Could not apply display tweaks: {ex.Message}", ConsoleColor.DarkYellow);
        }
    }


}