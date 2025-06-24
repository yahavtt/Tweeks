using System;
using System.Management;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Win32;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;

public class SystemInfo
{
    // Cache system information to avoid repeated WMI queries
    private static readonly Lazy<SystemData> _systemData = new Lazy<SystemData>(LoadSystemData);

    private class SystemData
    {
        public string CpuName { get; set; }
        public int CpuCores { get; set; }
        public double TotalRamMB { get; set; }
        public List<string> GpuList { get; set; }
        public bool IsServer { get; set; }
        public bool HasNvidiaGpu { get; set; }
        public bool HasAmdGpu { get; set; }
        public bool IsAmdCpu { get; set; }
        public bool HasOnlyIntegratedGpu { get; set; }
    }

    /// <summary>
    /// Load all system data once using optimized WMI queries
    /// </summary>
    private static SystemData LoadSystemData()
    {
        var data = new SystemData
        {
            CpuCores = Environment.ProcessorCount,
            GpuList = new List<string>()
        };

        try
        {
            // Single WMI query for CPU info
            using (var searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_Processor"))
            {
                var result = searcher.Get().Cast<ManagementObject>().FirstOrDefault();
                data.CpuName = result?["Name"]?.ToString()?.Trim() ?? "Unknown CPU";
                data.IsAmdCpu = data.CpuName.ToLower().Contains("amd") || data.CpuName.ToLower().Contains("ryzen");
            }

            // Single WMI query for RAM info
            using (var searcher = new ManagementObjectSearcher("SELECT TotalVisibleMemorySize FROM Win32_OperatingSystem"))
            {
                var result = searcher.Get().Cast<ManagementObject>().FirstOrDefault();
                if (result?["TotalVisibleMemorySize"] != null)
                {
                    var totalRamKB = Convert.ToUInt64(result["TotalVisibleMemorySize"]);
                    data.TotalRamMB = totalRamKB / 1024.0;
                }
            }

            // Single WMI query for GPU info
            using (var searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController"))
            {
                foreach (ManagementObject obj in searcher.Get())
                {
                    var gpuName = obj["Name"]?.ToString();
                    if (!string.IsNullOrEmpty(gpuName))
                    {
                        data.GpuList.Add(gpuName);
                    }
                }
            }

            // Analyze GPU data
            var gpuNamesLower = data.GpuList.Select(g => g.ToLower()).ToList();
            data.HasNvidiaGpu = gpuNamesLower.Any(g => g.Contains("nvidia"));
            data.HasAmdGpu = gpuNamesLower.Any(g => g.Contains("amd") || g.Contains("radeon"));
            data.HasOnlyIntegratedGpu = gpuNamesLower.All(g =>
                g.Contains("intel") || g.Contains("integrated") ||
                g.Contains("onboard") || g.Contains("uhd graphics") ||
                g.Contains("hd graphics"));

            // Single WMI query for OS type
            using (var searcher = new ManagementObjectSearcher("SELECT ProductType FROM Win32_OperatingSystem"))
            {
                var result = searcher.Get().Cast<ManagementObject>().FirstOrDefault();
                if (result?["ProductType"] != null)
                {
                    int productType = Convert.ToInt32(result["ProductType"]);
                    data.IsServer = productType == 2 || productType == 3;
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ERROR] Loading system data: {ex.Message}");
        }

        return data;
    }

    // Console output methods - kept lightweight
    public void WriteProgress(string message, int current, int total)
    {
        const int barWidth = 30;
        int progress = Math.Min((current * barWidth) / Math.Max(total, 1), barWidth);

        Console.Write($"\r{message} [");
        Console.ForegroundColor = ConsoleColor.Green;
        Console.Write(new string('█', progress));
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.Write(new string('░', barWidth - progress));
        Console.ResetColor();
        Console.Write($"] {current}/{total}");

        if (current >= total) Console.WriteLine();
    }

    public static void WriteColored(string message, ConsoleColor color)
    {
        var prevColor = Console.ForegroundColor;
        Console.ForegroundColor = color;
        Console.WriteLine($"  {message}");
        Console.ForegroundColor = prevColor;
    }

    public void WriteSuccess(string message) => WriteStatusMessage("✓", ConsoleColor.Green, message);
    public void WriteError(string message) => WriteStatusMessage("✗", ConsoleColor.Red, message);
    public void WriteWarning(string message) => WriteStatusMessage("⚠", ConsoleColor.DarkYellow, message);

    private void WriteStatusMessage(string icon, ConsoleColor color, string message)
    {
        Console.Write("    ");
        Console.ForegroundColor = color;
        Console.Write($"{icon} ");
        Console.ResetColor();
        Console.WriteLine(message);
    }

    // System information methods - using cached data
    public void PrintSystemSpecs()
    {
        var data = _systemData.Value;

        Console.WriteLine("\n[=== System Specifications ===]");
        Console.WriteLine($"CPU: {data.CpuName} ({data.CpuCores} cores)");
        Console.WriteLine($"RAM: {data.TotalRamMB:F2} GB");

        if (data.GpuList.Any())
        {
            Console.WriteLine("GPUs:");
            data.GpuList.ForEach(gpu => Console.WriteLine($"- {gpu}"));
        }
        else
        {
            Console.WriteLine("GPUs: No graphics cards detected");
        }

        Console.WriteLine("===============================\n");
    }

    // Hardware detection methods - using cached data
    public string GetCpuInfo() => _systemData.Value.CpuName;
    public int GetCpuCores() => _systemData.Value.CpuCores;
    public double GetTotalRamMB() => _systemData.Value.TotalRamMB;
    public ulong GetTotalRamBytes() => (ulong)(_systemData.Value.TotalRamMB * 1024 * 1024);
    public List<string> GetAllGpus() => new List<string>(_systemData.Value.GpuList);

    public bool IsAmdCpu() => _systemData.Value.IsAmdCpu;
    public bool HasAmdGpu() => _systemData.Value.HasAmdGpu;
    public bool HasAmdHardware() => IsAmdCpu() || HasAmdGpu();
    public bool HasNvidiaGpu() => _systemData.Value.HasNvidiaGpu;
    public bool HasAnyGpu() => _systemData.Value.GpuList.Any();
    public bool HasOnlyIntegratedGpu() => _systemData.Value.HasOnlyIntegratedGpu;
    protected bool IsServer() => _systemData.Value.IsServer;

    // Support check methods
    public bool IsAmdSupported()
    {
        if (!HasAmdHardware())
        {
            Console.WriteLine("[AMD] No AMD hardware detected");
            return false;
        }

        if (HasOnlyIntegratedGpu())
        {
            Console.WriteLine("[AMD] Only integrated graphics detected");
            return false;
        }

        return true;
    }

    public bool IsNvidiaSupported()
    {
        if (!HasAnyGpu())
        {
            Console.WriteLine("[GPU] No GPU detected");
            return false;
        }

        if (HasOnlyIntegratedGpu())
        {
            Console.WriteLine("[GPU] Integrated graphics detected");
            return false;
        }

        if (!HasNvidiaGpu())
        {
            Console.WriteLine("[GPU] Non-NVIDIA GPU detected");
            return false;
        }

        return true;
    }

    // Utility methods
    public bool CheckNvidiaDriverVersion(int minVersion = 45600)
    {
        try
        {
            using (var searcher = new ManagementObjectSearcher(
                "SELECT DriverVersion FROM Win32_PnPSignedDriver WHERE DeviceClass = 'DISPLAY' AND DriverVersion IS NOT NULL"))
            {
                var result = searcher.Get().Cast<ManagementObject>()
                    .Select(obj => obj["DriverVersion"]?.ToString()?.Replace(".", ""))
                    .Where(version => !string.IsNullOrEmpty(version) && int.TryParse(version, out _))
                    .FirstOrDefault();

                return result != null && int.Parse(result) >= minVersion;
            }
        }
        catch
        {
            return false;
        }
    }

    public void RestartComputer()
    {
        Console.Write("Do you want to restart the computer? (y/n): ");
        var response = Console.ReadLine()?.ToLower().Trim();

        switch (response)
        {
            case "y":
                Console.WriteLine("The system will restart...");
                System.Diagnostics.Process.Start("shutdown", "/r /t 0");
                break;
            case "n":
                Console.WriteLine("Restart canceled.");
                break;
            default:
                Console.WriteLine("Invalid input. Please type 'y' or 'n'.");
                break;
        }
    }

    // Method to refresh cached data if needed
    public static void RefreshSystemData()
    {
        if (_systemData.IsValueCreated)
        {
            // Force reload on next access
            var field = typeof(Lazy<SystemData>).GetField("m_value",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            field?.SetValue(_systemData, null);
        }
    }

    protected void WriteNetworkSuccess(string message)
    {
        WriteColored($" [+] {message}", ConsoleColor.Green);
    }

    protected void WriteNetworkError(string message)
    {
        WriteColored($" [-] {message}", ConsoleColor.Red);
    }
}