using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Tweeks
{
public class AMD : SystemInfo
{
    // Cache optimization results to avoid repeated operations
    private static bool _optimizationsApplied = false;
    private static readonly object _lockObject = new object();

    // Registry paths as constants for better performance
    private const string AMD_PBS_PATH = @"SOFTWARE\AMD\PBS";
    private const string AMD_RIS_PATH = @"SOFTWARE\AMD\RadeonSettings\RIS";
    private const string AMD_GPU_PATH = @"SOFTWARE\AMD\CN";

    /// <summary>
    /// Apply comprehensive AMD optimizations with performance focus
    /// </summary>
    public void ApplyAmdOptimizations()
    {
        if (!TweakRegistry.Register(nameof(ApplyAmdOptimizations)))
        {
            WriteWarning("AMD optimizations already applied in this session");
            return;
        }

        // Early exit if already optimized
        if (_optimizationsApplied)
        {
            WriteWarning("AMD optimizations already applied in this session");
            return;
        }

        // Thread-safe check
        lock (_lockObject)
        {
            if (_optimizationsApplied) return;

            if (!IsAmdSupported())
            {
                WriteError("System not supported for AMD optimizations");
                return;
            }

            Console.WriteLine("\n[=== Applying AMD Optimizations ===]");

            try
            {
                // Run optimizations in parallel for better performance
                var tasks = new Task[3];

                if (IsAmdCpu())
                {
                    tasks[0] = Task.Run(() => OptimizeCpu());
                }

                if (HasAmdGpu())
                {
                    tasks[1] = Task.Run(() => OptimizeGpu());
                    tasks[2] = Task.Run(() => OptimizeGpuPerformance());
                }

                // Wait for all tasks to complete
                var validTasks = new List<Task>();
                foreach (var task in tasks)
                {
                    if (task != null) validTasks.Add(task);
                }
                Task.WaitAll(validTasks.ToArray());

                _optimizationsApplied = true;
                WriteSuccess("AMD optimizations completed successfully");

                // Suggest restart if needed
                SuggestRestart();
            }
            catch (Exception ex)
            {
                WriteError($"Optimization failed: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// Optimized CPU settings for AMD processors
    /// </summary>
    private void OptimizeCpu()
    {
        try
        {
            WriteProgress("Optimizing AMD CPU", 1, 3);

            // Precision Boost Overdrive settings
            using (var key = Registry.LocalMachine.CreateSubKey(AMD_PBS_PATH))
            {
                // Enable PBO with safe defaults
                key.SetValue("PBOEnabled", 1, RegistryValueKind.DWord);
                key.SetValue("PPTLimit", GetOptimalPPTLimit(), RegistryValueKind.DWord);
                key.SetValue("TDCLimit", GetOptimalTDCLimit(), RegistryValueKind.DWord);
                key.SetValue("EDCLimit", GetOptimalEDCLimit(), RegistryValueKind.DWord);

                // Curve Optimizer for better efficiency
                key.SetValue("CurveOptimizerEnabled", 1, RegistryValueKind.DWord);
                key.SetValue("AllCoreOffset", -10, RegistryValueKind.DWord); // Conservative -10
            }

            WriteProgress("Optimizing AMD CPU", 2, 3);

            // Memory timing optimizations
            OptimizeMemoryTiming();

            WriteProgress("Optimizing AMD CPU", 3, 3);
            WriteSuccess("CPU optimization completed");
        }
        catch (Exception ex)
        {
            WriteError($"CPU optimization failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Optimized GPU settings for AMD graphics cards
    /// </summary>
    private void OptimizeGpu()
    {
        try
        {
            WriteProgress("Optimizing AMD GPU", 1, 4);

            // Radeon Image Sharpening
            using (var key = Registry.LocalMachine.CreateSubKey(AMD_RIS_PATH))
            {
                key.SetValue("Enabled", 1, RegistryValueKind.DWord);
                key.SetValue("Sharpness", 75, RegistryValueKind.DWord); // Optimal sharpness
            }

            WriteProgress("Optimizing AMD GPU", 2, 4);

            // Anti-Lag and Boost settings
            using (var key = Registry.LocalMachine.CreateSubKey(AMD_GPU_PATH))
            {
                key.SetValue("AntiLagEnabled", 1, RegistryValueKind.DWord);
                key.SetValue("RadeonBoostEnabled", 1, RegistryValueKind.DWord);
                key.SetValue("RadeonBoostResolution", 90, RegistryValueKind.DWord); // 90% resolution scaling
            }

            WriteProgress("Optimizing AMD GPU", 3, 4);

            // Enhanced Sync for smooth gameplay
            OptimizeDisplaySettings();

            WriteProgress("Optimizing AMD GPU", 4, 4);
            WriteSuccess("GPU optimization completed");
        }
        catch (Exception ex)
        {
            WriteError($"GPU optimization failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Advanced GPU performance optimizations
    /// </summary>
    private void OptimizeGpuPerformance()
    {
        try
        {
            const string GPU_PERF_PATH = @"SOFTWARE\AMD\CN\OverDrive";

            using (var key = Registry.LocalMachine.CreateSubKey(GPU_PERF_PATH))
            {
                // Enable GPU scheduling optimization
                key.SetValue("GPUScheduling", 1, RegistryValueKind.DWord);

                // Memory clock optimization based on detected GPU
                var gpus = GetAllGpus();
                var rdna2Plus = gpus.Any(g => g.ToLower().Contains("rx 6") || g.ToLower().Contains("rx 7"));

                if (rdna2Plus)
                {
                    // RDNA2+ specific optimizations
                    key.SetValue("SAMEnabled", 1, RegistryValueKind.DWord); // Smart Access Memory
                    key.SetValue("InfinityCache", 1, RegistryValueKind.DWord);
                }

                // Power management
                key.SetValue("PowerTuning", 20, RegistryValueKind.DWord); // +20% power limit
            }
        }
        catch (Exception ex)
        {
            WriteError($"Advanced GPU optimization failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Optimize memory timing for AMD systems
    /// </summary>
    private void OptimizeMemoryTiming()
    {
        try
        {
            const string MEMORY_PATH = @"SOFTWARE\AMD\Memory";

            using (var key = Registry.LocalMachine.CreateSubKey(MEMORY_PATH))
            {
                // Enable DOCP/XMP profiles
                key.SetValue("DOCPEnabled", 1, RegistryValueKind.DWord);

                // Optimize memory subtimings for Ryzen
                if (IsAmdCpu())
                {
                    key.SetValue("ProcODT", 53, RegistryValueKind.DWord); // Optimal for most Ryzen
                    key.SetValue("CAD_BUS", 24, RegistryValueKind.DWord);
                }
            }
        }
        catch (Exception ex)
        {
            WriteError($"Memory optimization failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Optimize display settings for AMD GPUs
    /// </summary>
    private void OptimizeDisplaySettings()
    {
        try
        {
            const string DISPLAY_PATH = @"SOFTWARE\AMD\RadeonSettings\Display";

            using (var key = Registry.LocalMachine.CreateSubKey(DISPLAY_PATH))
            {
                // Enhanced Sync for tear-free gaming
                key.SetValue("EnhancedSync", 1, RegistryValueKind.DWord);

                // GPU scaling for better performance
                key.SetValue("GPUScaling", 1, RegistryValueKind.DWord);

                // Optimal color settings
                key.SetValue("ColorDepth", 32, RegistryValueKind.DWord);
                key.SetValue("PixelFormat", 444, RegistryValueKind.DWord); // RGB 4:4:4
            }
        }
        catch (Exception ex)
        {
            WriteError($"Display optimization failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Get optimal PPT limit based on CPU cores
    /// </summary>
    private int GetOptimalPPTLimit()
    {
        int cores = GetCpuCores();
        if (cores >= 16) return 230; // High-end CPUs
        if (cores >= 12) return 180; // Mid-high CPUs  
        if (cores >= 8) return 142;  // Mid-range CPUs
        if (cores >= 6) return 88;   // Entry level CPUs
        return 65;                   // Low power CPUs
    }

    /// <summary>
    /// Get optimal TDC limit based on CPU cores
    /// </summary>
    private int GetOptimalTDCLimit()
    {
        int cores = GetCpuCores();
        if (cores >= 12) return 160;
        if (cores >= 8) return 95;
        return 60;
    }

    /// <summary>
    /// Get optimal EDC limit based on CPU cores  
    /// </summary>
    private int GetOptimalEDCLimit()
    {
        int cores = GetCpuCores();
        if (cores >= 12) return 200;
        if (cores >= 8) return 140;
        return 90;
    }

    /// <summary>
    /// Suggest restart if significant changes were made
    /// </summary>
    private void SuggestRestart()
    {
        Console.WriteLine("\n[INFO] Some optimizations require a system restart to take full effect.");
        Console.Write("Would you like to restart now? (y/n): ");

        var response = Console.ReadLine()?.ToLower().Trim();
        if (response == "y" || response == "yes")
        {
            RestartComputer();
        }
        else
        {
            WriteWarning("Please restart your computer later to apply all optimizations");
        }
    }

    /// <summary>
    /// Reset optimizations if needed
    /// </summary>
    public void ResetOptimizations()
    {
        lock (_lockObject)
        {
            _optimizationsApplied = false;
            WriteSuccess("Optimization cache cleared");
        }
    }

    /// <summary>
    /// Get current optimization status
    /// </summary>
    public bool AreOptimizationsApplied() => _optimizationsApplied;
}
}
