using System;
using System.Collections.Generic;
using Microsoft.Win32;
using System.IO;
using System.Security.Principal;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Tweeks
{
    /// <summary>
    /// Memory Optimizations
    /// </summary>
    public class MemoryOptimizer : SystemInfo
    {
        [DllImport("psapi.dll")]
        static extern bool EmptyWorkingSet(IntPtr hProcess);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool SetProcessWorkingSetSize(IntPtr process, IntPtr minimumWorkingSetSize, IntPtr maximumWorkingSetSize);

        [StructLayout(LayoutKind.Sequential)]
        struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        private bool TrimProcessMemory(Process process)
        {
            bool trimmed = false;
            try
            {
                if (EmptyWorkingSet(process.Handle))
                    trimmed = true;
                trimmed |= SetProcessWorkingSetSize(process.Handle, new IntPtr(-1), new IntPtr(-1));
            }
            catch
            {
                // ignore failures for protected processes
            }
            return trimmed;
        }

        private void TrimOwnProcess()
        {
            using (Process current = Process.GetCurrentProcess())
            {
                TrimProcessMemory(current);
            }
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true);

            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true);
        }

        // Processes that should not be touched during memory cleanup
        private static readonly HashSet<string> ExcludedProcesses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "steam",
            "csgo",
            "cs2",
            "csgo2",
            "cs2_linux64",
            "cs2_osx64",
            "cstrike",
            "hl",
            "hl2"
        };

        public void Apply()
        {
            if (!TweakRegistry.Register(nameof(MemoryOptimizer) + ".Apply"))
            {
                WriteColored("[!] Memory optimizations already applied.", ConsoleColor.DarkYellow);
                return;
            }
            Console.WriteLine("\n[Memory Optimizations]");
            try
            {
                double totalRamMB = GetTotalRamMB();
                int cpuCores = GetCpuCores();

                using (var memKey = Registry.LocalMachine.OpenSubKey(
                    @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management", true))
                {
                    ApplyStandardMemoryTweeks(memKey);
                    ApplyRamDependentTweeks(memKey, totalRamMB);
                    ConditionalMemoryCleanup(totalRamMB);
                }

                WriteColored("[+] Memory optimizations applied successfully", ConsoleColor.Green);
            }
            catch (Exception ex)
            {
                WriteColored($"[-] Memory optimizations: {ex.Message}", ConsoleColor.Red);
            }
        }

        /// <summary>
        /// Standard memory optimizations
        /// </summary>
        private void ApplyStandardMemoryTweeks(RegistryKey memKey)
        {
            if (memKey == null) return;

            memKey.SetValue("ClearPageFileAtShutdown", 1, RegistryValueKind.DWord);
            WriteColored(" [+] Clear page file at shutdown: Enabled", ConsoleColor.Green);

            memKey.SetValue("DisablePagingExecutive", 1, RegistryValueKind.DWord);
            WriteColored(" [+] Disable paging for executive: Enabled", ConsoleColor.Green);

            memKey.SetValue("LargeSystemCache", 1, RegistryValueKind.DWord);
            WriteColored(" [+] Large system cache: Enabled", ConsoleColor.Green);
        }

        /// <summary>
        /// Force memory cleanup from all user processes
        /// </summary>
        public void CleanUpMemory(long minProcessMemoryMB = 50)
        {
            ulong availMemBefore = GetAvailableMemory();
            ulong totalMem = GetTotalRamBytes();

            double freePercent = (double)availMemBefore / totalMem;

            WriteColored($" [*] Available memory before cleanup: {availMemBefore / 1024 / 1024} MB ({freePercent:P1} free)", ConsoleColor.Cyan);

            if (freePercent > 0.2)
            {
                WriteColored(" [*] Plenty of free memory, skipping cleanup.", ConsoleColor.Cyan);
                return;
            }

            WriteColored(" [!] Starting memory cleanup...", ConsoleColor.Yellow);

            int cleanedProcesses = 0;
            foreach (Process process in Process.GetProcesses())
            {
                try
                {
                    if (process.SessionId == 0) continue;
                    if (ExcludedProcesses.Contains(process.ProcessName)) continue;
                    if (process.WorkingSet64 < minProcessMemoryMB * 1024 * 1024) continue;

                    if (TrimProcessMemory(process))
                        cleanedProcesses++;
                }
                catch (Exception ex)
                {
                    WriteColored($"[!] Could not clean process {process.ProcessName}: {ex.Message}", ConsoleColor.Yellow);
                }
                finally
                {
                    process.Dispose();
                }
            }

            ulong availMemAfter = GetAvailableMemory();
            TrimOwnProcess();
            double freedMB = (availMemAfter > availMemBefore) ? ((availMemAfter - availMemBefore) / 1024.0 / 1024.0) : 0;

            WriteColored($" [+] Memory cleanup complete. Cleaned {cleanedProcesses} processes.", ConsoleColor.Green);
            WriteColored($" [+] Freed approximately {freedMB:F2} MB of RAM.", ConsoleColor.Green);
        }

        public void BoostRam()
        {
            WriteColored(" [!] Starting memory cleanup...", ConsoleColor.Yellow);

            ulong before = GetAvailableMemory();
            if (before == 0)
            {
                WriteColored(" [!] Warning: Failed to read memory status before cleanup.", ConsoleColor.Yellow);
            }

            int cleanedProcesses = 0;

            foreach (Process process in Process.GetProcesses())
            {
                try
                {
                    if (process.SessionId == 0) continue;
                    if (ExcludedProcesses.Contains(process.ProcessName)) continue;
                    if (TrimProcessMemory(process))
                    {
                        cleanedProcesses++;
                    }
                }
                catch
                {
                    // Ignore processes we can't access
                }
                finally
                {
                    process.Dispose();
                }
            }

            ulong after = GetAvailableMemory();
            if (after == 0)
            {
                WriteColored(" [!] Warning: Failed to read memory status after cleanup.", ConsoleColor.Yellow);
            }

            TrimOwnProcess();
            double freedMB = (after > before) ? ((after - before) / 1024.0 / 1024.0) : 0;

            WriteColored($" [+] Memory cleanup complete. Cleaned {cleanedProcesses} processes.", ConsoleColor.Green);
            WriteColored($" [+] Freed approximately {freedMB:F2} MB of RAM.", ConsoleColor.Green);
        }

        private ulong GetAvailableMemory()
        {
            MEMORYSTATUSEX mem = new MEMORYSTATUSEX();
            mem.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            if (GlobalMemoryStatusEx(ref mem))
            {
                return mem.ullAvailPhys;
            }
            return 0;
        }

        /// <summary>
        /// RAM-dependent memory optimizations
        /// </summary>
        private void ApplyRamDependentTweeks(RegistryKey memKey, double totalRamMB)
        {
            if (memKey == null) return;

            double totalRamGB = totalRamMB / 1024;
            WriteColored($" [*] Detected memory: {totalRamGB}GB", ConsoleColor.Cyan);

            if (totalRamGB >= 32)
            {
                memKey.SetValue("EnableLargePages", 1, RegistryValueKind.DWord);
                memKey.SetValue("LargePageMinimum", 33554432, RegistryValueKind.DWord); // 32MB
                memKey.SetValue("IoPageLockLimit", 262144, RegistryValueKind.DWord); // 256MB
                memKey.DeleteValue("PagedPoolSize", false);

                WriteColored(" [+] Configured for 32GB+ RAM", ConsoleColor.Green);
            }
            else if (totalRamGB >= 8)
            {
                memKey.SetValue("EnableLargePages", 1, RegistryValueKind.DWord);
                memKey.SetValue("LargePageMinimum", 16777216, RegistryValueKind.DWord); // 16MB
                memKey.DeleteValue("IoPageLockLimit", false);
                memKey.DeleteValue("PagedPoolSize", false);

                WriteColored(" [+] Configured for 8-31GB RAM", ConsoleColor.Green);
            }
            else
            {
                memKey.SetValue("EnableLargePages", 0, RegistryValueKind.DWord);
                memKey.DeleteValue("LargePageMinimum", false);
                memKey.SetValue("IoPageLockLimit", 131072, RegistryValueKind.DWord); // 128MB
                memKey.SetValue("PagedPoolSize", 0, RegistryValueKind.DWord); // אוטומטי

                WriteColored(" [+] Configured for less than 8GB RAM", ConsoleColor.Green);
            }
        }
        private void ConditionalMemoryCleanup(double totalRamMB)
        {
            double totalRamGB = totalRamMB / 1024;

            WriteColored(" [!] Starting conditional memory cleanup...", ConsoleColor.Yellow);

            // ניקוי זיכרון אגרסיבי יותר כשיש מעט RAM
            if (totalRamGB < 8)
            {
                WriteColored(" [!] Low RAM detected, performing aggressive cleanup.", ConsoleColor.Yellow);
                CleanUpMemory();
            }
            else if (totalRamGB < 16)
            {
                WriteColored(" [!] Moderate RAM detected, performing standard cleanup.", ConsoleColor.Yellow);
                CleanUpMemory();
            }
            else
            {
                WriteColored(" [*] High RAM detected, performing selective cleanup.", ConsoleColor.Cyan);

                // ניקוי זיכרון רק לתהליכים מסוימים כדי לא לגרום להאטות מיותרות
                int cleanedProcesses = 0;
                ulong before = GetAvailableMemory();

                foreach (Process process in Process.GetProcesses())
                {
                    try
                    {
                        // ניקוי רק תהליכים שמשתמשים בזיכרון מעל סף גבוה (לדוגמה 100MB)
                        if (process.SessionId == 0) continue;
                        if (ExcludedProcesses.Contains(process.ProcessName)) continue;
                        if (process.WorkingSet64 < 100 * 1024 * 1024) continue;

                        if (TrimProcessMemory(process))
                            cleanedProcesses++;
                    }
                    catch { }
                    finally
                    {
                        process.Dispose();
                    }
                }

                ulong after = GetAvailableMemory();
                double freedMB = (after > before) ? ((after - before) / 1024.0 / 1024.0) : 0;

                TrimOwnProcess();
                WriteColored($" [+] Selective cleanup complete. Cleaned {cleanedProcesses} heavy processes.", ConsoleColor.Green);
                WriteColored($" [+] Freed approximately {freedMB:F2} MB of RAM.", ConsoleColor.Green);
            }
        }

  
    }
}

