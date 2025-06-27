using System;
using Microsoft.Win32;
using System.IO;
using System.Security.Principal;

namespace Tweeks
{
    /// <summary>
    /// Storage optimizations – including SSD
    /// </summary>
    public class StorageOptimizer
    {
        public void Apply()
        {
            if (!TweakRegistry.Register(nameof(StorageOptimizer) + ".Apply"))
            {
                WriteColored("[!] Storage optimizations already applied.", ConsoleColor.DarkYellow);
                return;
            }
            Console.WriteLine("\n[Storage Optimizations]");
            try
            {
                // File system optimizations
                ApplyFileSystemTweeks();

                WriteColored("[+] Storage optimizations applied successfully", ConsoleColor.Green);
            }
            catch (Exception ex)
            {
                WriteColored($"[-] Storage optimizations: {ex.Message}", ConsoleColor.Red);
            }
        }

        /// <summary>
        /// File system optimizations
        /// </summary>
        private void ApplyFileSystemTweeks()
        {
            using (var fsKey = Registry.LocalMachine.OpenSubKey(
                @"SYSTEM\CurrentControlSet\Control\FileSystem", true))
            {
                if (fsKey == null) return;

                // Disable last access timestamp updates
                fsKey.SetValue("DisableLastAccessUpdate", 1, RegistryValueKind.DWord);
                WriteColored(" [+] Disable last access update: Enabled", ConsoleColor.Green);

                // Disable 8.3 short name creation
                fsKey.SetValue("NtfsDisable8dot3NameCreation", 1, RegistryValueKind.DWord);
                WriteColored(" [+] Disable 8.3 short name creation: Enabled", ConsoleColor.Green);

                // Maximize NTFS memory usage
                fsKey.SetValue("NtfsMemoryUsage", 2, RegistryValueKind.DWord);
                WriteColored(" [+] NTFS memory usage: Maximized", ConsoleColor.Green);
            }

            // Additional NTFS optimizations
            ApplyNtfsTweeks();
        }

        /// <summary>
        /// Additional NTFS optimizations
        /// </summary>
        private void ApplyNtfsTweeks()
        {
            try
            {
                using (var ntfsKey = Registry.LocalMachine.OpenSubKey(
                    @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management", true))
                {
                    if (ntfsKey != null)
                    {
                        // Reduce file system cache flush frequency
                        ntfsKey.SetValue("LargeSystemCache", 1, RegistryValueKind.DWord);
                        WriteColored(" [+] Large system cache: Enabled", ConsoleColor.Green);
                    }
                }
            }
            catch (Exception ex)
            {
                WriteColored($" [-] NTFS optimization error: {ex.Message}", ConsoleColor.Red);
            }
        }

        private void WriteColored(string message, ConsoleColor color)
        {
            var previousColor = Console.ForegroundColor;
            Console.ForegroundColor = color;
            Console.WriteLine(message);
            Console.ForegroundColor = previousColor;
        }
    }
}