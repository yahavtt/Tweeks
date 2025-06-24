using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace Tweeks
{
    class CleanTempFiles
    {
        // Windows API for Recycle Bin
        [DllImport("Shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHEmptyRecycleBin(IntPtr hwnd, string pszRootPath, RecycleFlag dwFlags);

        [Flags]
        private enum RecycleFlag : uint
        {
            SHERB_NOCONFIRMATION = 0x00000001,
            SHERB_NOPROGRESSUI = 0x00000002,
            SHERB_NOSOUND = 0x00000004
        }

        // Statistics
        private long totalFreedBytes = 0;
        private int deletedFiles = 0;
        private int skippedFiles = 0;
        private int deletedDirs = 0;

        // System Folders
        private readonly string System32Folder = Environment.GetFolderPath(Environment.SpecialFolder.System);
        private readonly string TempFolder = Path.GetTempPath();
        private readonly string ProfileAppDataRoaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        private readonly string ProgramData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
        private readonly string ProfileAppDataLocal = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        private readonly string UserProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        private readonly string WindowsFolder = Environment.GetEnvironmentVariable("WINDIR") ?? @"C:\Windows";

        // Original system temp paths
        private string[] pathsToClean = new string[]
        {
            Path.GetTempPath(),
            @"C:\Windows\Temp",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Recent"),
            @"C:\Windows\Prefetch",
            @"C:\Windows\SoftwareDistribution\Download",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CrashDumps")
        };

        // Browser processes to close
        private readonly string[] browserProcesses = new string[]
        {
            "chrome", "msedge", "brave", "firefox", "iexplore"
        };

        // Browser cache paths - Chrome
        private string[] chromePaths;

        // Browser cache paths - Edge
        private string[] edgePaths;

        // Browser cache paths - Brave
        private string[] bravePaths;

        // Firefox paths
        private string firefoxRoaming;
        private string firefoxLocal;

        // Internet Explorer paths
        private string[] ieCachePaths;

        public CleanTempFiles()
        {
            InitializeBrowserPaths();
        }

        private void InitializeBrowserPaths()
        {
            // Chrome comprehensive paths
            string chromeBase = Path.Combine(ProfileAppDataLocal, "Google\\Chrome\\User Data");
            chromePaths = new[]
            {
                // Cache directories
                Path.Combine(chromeBase, "Default\\Cache"),
                Path.Combine(chromeBase, "Default\\Code Cache"),
                Path.Combine(chromeBase, "Default\\GPUCache"),
                Path.Combine(chromeBase, "ShaderCache"),
                Path.Combine(chromeBase, "GrShaderCache"),
                Path.Combine(chromeBase, "Default\\Service Worker\\CacheStorage"),
                Path.Combine(chromeBase, "Default\\Service Worker\\ScriptCache"),
                Path.Combine(chromeBase, "Default\\Service Worker\\Database"),
                Path.Combine(chromeBase, "Default\\File System"),
                Path.Combine(chromeBase, "Default\\Application Cache"),
                
                // Temporary and session data
                Path.Combine(chromeBase, "Default\\Sessions"),
                Path.Combine(chromeBase, "Default\\Session Storage"),
                Path.Combine(chromeBase, "Default\\Extension State"),
                Path.Combine(chromeBase, "Default\\Local Storage"),
                Path.Combine(chromeBase, "Default\\IndexedDB"),
                
                // Jump list and thumbnails
                Path.Combine(chromeBase, "Default\\JumpListIconsMostVisited"),
                Path.Combine(chromeBase, "Default\\JumpListIconsRecentClosed"),
                Path.Combine(chromeBase, "Default\\Top Sites Thumbnails"),
                
                // Other temp data
                Path.Combine(chromeBase, "Temp"),
                Path.Combine(chromeBase, "CertificateTransparency"),
                Path.Combine(chromeBase, "Default\\BudgetDatabase"),
                Path.Combine(chromeBase, "Default\\VideoDecodeStats")
            };

            // Edge comprehensive paths
            string edgeBase = Path.Combine(ProfileAppDataLocal, "Microsoft\\Edge\\User Data");
            edgePaths = new[]
            {
                // Cache directories
                Path.Combine(edgeBase, "Default\\Cache"),
                Path.Combine(edgeBase, "Default\\Code Cache"),
                Path.Combine(edgeBase, "Default\\GPUCache"),
                Path.Combine(edgeBase, "ShaderCache"),
                Path.Combine(edgeBase, "GrShaderCache"),
                Path.Combine(edgeBase, "Default\\Service Worker\\CacheStorage"),
                Path.Combine(edgeBase, "Default\\Service Worker\\ScriptCache"),
                Path.Combine(edgeBase, "Default\\Service Worker\\Database"),
                Path.Combine(edgeBase, "Default\\Service Worker"),
                Path.Combine(edgeBase, "Default\\LocalCache"),
                Path.Combine(edgeBase, "Default\\#!001\\Cache"),
                Path.Combine(edgeBase, "Default\\Application Cache"),
                
                // Temporary and session data
                Path.Combine(edgeBase, "Default\\Sessions"),
                Path.Combine(edgeBase, "Default\\Session Storage"),
                Path.Combine(edgeBase, "Default\\Extension State"),
                Path.Combine(edgeBase, "Default\\Local Extension Settings"),
                Path.Combine(edgeBase, "Default\\Local Storage"),
                Path.Combine(edgeBase, "Default\\IndexedDB"),
                
                // Other temp data
                Path.Combine(edgeBase, "Temp"),
                Path.Combine(edgeBase, "Default\\BudgetDatabase"),
                Path.Combine(edgeBase, "Default\\VideoDecodeStats")
            };

            // Brave comprehensive paths
            string braveBase = Path.Combine(ProfileAppDataLocal, "BraveSoftware\\Brave-Browser\\User Data");
            bravePaths = new[]
            {
                // Cache directories
                Path.Combine(braveBase, "Default\\Cache"),
                Path.Combine(braveBase, "Default\\Code Cache"),
                Path.Combine(braveBase, "Default\\GPUCache"),
                Path.Combine(braveBase, "ShaderCache"),
                Path.Combine(braveBase, "GrShaderCache"),
                Path.Combine(braveBase, "Default\\Service Worker\\CacheStorage"),
                Path.Combine(braveBase, "Default\\Service Worker\\ScriptCache"),
                Path.Combine(braveBase, "Default\\Service Worker\\Database"),
                Path.Combine(braveBase, "Default\\File System"),
                Path.Combine(braveBase, "Default\\Application Cache"),
                
                // Temporary and session data
                Path.Combine(braveBase, "Default\\Sessions"),
                Path.Combine(braveBase, "Default\\Session Storage"),
                Path.Combine(braveBase, "Default\\Extension State"),
                Path.Combine(braveBase, "Default\\Local Storage"),
                Path.Combine(braveBase, "Default\\IndexedDB"),
                Path.Combine(braveBase, "Default\\Service Worker"),
                
                // Jump list and thumbnails
                Path.Combine(braveBase, "Default\\JumpListIconsMostVisited"),
                Path.Combine(braveBase, "Default\\JumpListIconsRecentClosed"),
                Path.Combine(braveBase, "Default\\Top Sites Thumbnails"),
                
                // Other temp data
                Path.Combine(braveBase, "Temp"),
                Path.Combine(braveBase, "Default\\BudgetDatabase"),
                Path.Combine(braveBase, "Default\\VideoDecodeStats")
            };

            // Firefox paths
            firefoxRoaming = Path.Combine(ProfileAppDataRoaming, "Mozilla\\Firefox\\Profiles");
            firefoxLocal = Path.Combine(ProfileAppDataLocal, "Mozilla\\Firefox\\Profiles");

            // Internet Explorer paths
            ieCachePaths = new[]
            {
                Path.Combine(ProfileAppDataLocal, "Microsoft\\Windows\\INetCache"),
                Path.Combine(ProfileAppDataLocal, "Microsoft\\Windows\\WebCache"),
                Path.Combine(ProfileAppDataLocal, "Microsoft\\Windows\\WebCache.old"),
                Path.Combine(ProfileAppDataLocal, "Microsoft\\Windows\\Temporary Internet Files"),
                Path.Combine(ProfileAppDataLocal, "Temp\\Low")
            };
        }

        // Main Apply method - Enhanced with proper browser closure
        public void Apply()
        {
            Console.WriteLine("\n[!] Starting comprehensive system cleanup...\n");

            // Reset counters
            totalFreedBytes = 0;
            deletedFiles = 0;
            skippedFiles = 0;
            deletedDirs = 0;

            // Close browsers first to prevent file locks
            CloseBrowsers();

            // Wait a moment for processes to fully close
            Thread.Sleep(2000);

            // Clean basic system temp files
            CleanSystemTempFiles();

            // Clean browser cache and temp data
            CleanBrowserData();

            // Clean Windows error reports
            CleanErrorReports();

            // Clean Windows minidumps
            CleanMinidumps();

            // Clean Internet Explorer cache
            CleanInternetExplorerCache();

            // Clean additional Windows temp locations
            CleanAdditionalTempLocations();

            // Empty recycle bin
            EmptyRecycleBin();

            PrintSummary();
        }

        private void CloseBrowsers()
        {
            WriteColored("[*] Closing browser processes to prevent file locks...", ConsoleColor.Cyan);

            foreach (string processName in browserProcesses)
            {
                try
                {
                    Process[] processes = Process.GetProcessesByName(processName);
                    if (processes.Length > 0)
                    {
                        WriteColored($"[*] Closing {processes.Length} {processName} process(es)...", ConsoleColor.Yellow);

                        foreach (Process process in processes)
                        {
                            try
                            {
                                process.CloseMainWindow();
                                if (!process.WaitForExit(5000)) // Wait 5 seconds
                                {
                                    process.Kill(); // Force kill if doesn't close gracefully
                                }
                                WriteColored($"[+] Closed {processName} (PID: {process.Id})", ConsoleColor.Green);
                            }
                            catch (Exception ex)
                            {
                                WriteColored($"[-] Failed to close {processName} (PID: {process.Id}): {ex.Message}", ConsoleColor.Red);
                            }
                            finally
                            {
                                process.Dispose();
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    WriteColored($"[-] Error checking for {processName} processes: {ex.Message}", ConsoleColor.Red);
                }
            }
        }

        private void CleanSystemTempFiles()
        {
            WriteColored("[*] Cleaning system temporary files...", ConsoleColor.Cyan);

            foreach (var path in pathsToClean)
            {
                if (Directory.Exists(path))
                {
                    CleanDirectoryContents(path); // Clean contents but keep directory structure
                }
                else if (File.Exists(path))
                {
                    CleanSingleFile(path);
                }
            }
        }

        private void CleanBrowserData()
        {
            WriteColored("[*] Cleaning browser cache and temporary data...", ConsoleColor.Cyan);

            // Clean Chrome
            if (Directory.Exists(Path.GetDirectoryName(chromePaths[0])))
            {
                WriteColored("[*] Cleaning Chrome data...", ConsoleColor.Yellow);
                foreach (var path in chromePaths)
                {
                    CleanPath(path);
                }
            }

            // Clean Edge
            if (Directory.Exists(Path.GetDirectoryName(edgePaths[0])))
            {
                WriteColored("[*] Cleaning Edge data...", ConsoleColor.Yellow);
                foreach (var path in edgePaths)
                {
                    CleanPath(path);
                }
            }

            // Clean Brave
            if (Directory.Exists(Path.GetDirectoryName(bravePaths[0])))
            {
                WriteColored("[*] Cleaning Brave data...", ConsoleColor.Yellow);
                foreach (var path in bravePaths)
                {
                    CleanPath(path);
                }
            }

            // Clean Firefox
            CleanFirefoxData();
        }

        private void CleanFirefoxData()
        {
            WriteColored("[*] Cleaning Firefox data...", ConsoleColor.Yellow);

            // Clean both roaming and local profiles
            string[] firefoxPaths = { firefoxRoaming, firefoxLocal };

            foreach (string firefoxPath in firefoxPaths)
            {
                if (Directory.Exists(firefoxPath))
                {
                    foreach (var profileDir in Directory.GetDirectories(firefoxPath))
                    {
                        try
                        {
                            // Clean cache and temporary data
                            var tempPaths = new[]
                            {
                                Path.Combine(profileDir, "cache2"),
                                Path.Combine(profileDir, "shader-cache"),
                                Path.Combine(profileDir, "thumbnails"),
                                Path.Combine(profileDir, "crashes"),
                                Path.Combine(profileDir, "minidumps"),
                                Path.Combine(profileDir, "sessionstore-backups"),
                                Path.Combine(profileDir, "storage\\temporary"),
                                Path.Combine(profileDir, "storage\\default\\*\\cache"),
                                Path.Combine(profileDir, "OfflineCache")
                            };

                            foreach (var tempPath in tempPaths)
                            {
                                CleanPath(tempPath);
                            }
                        }
                        catch (Exception ex)
                        {
                            WriteColored($"[-] Error cleaning Firefox profile {profileDir}: {ex.Message}", ConsoleColor.Red);
                        }
                    }
                }
            }
        }

        private void CleanInternetExplorerCache()
        {
            WriteColored("[*] Cleaning Internet Explorer cache...", ConsoleColor.Yellow);
            foreach (var path in ieCachePaths)
            {
                CleanPath(path);
            }
        }

        private void CleanAdditionalTempLocations()
        {
            WriteColored("[*] Cleaning additional temporary locations...", ConsoleColor.Cyan);

            var additionalPaths = new[]
            {
                // User temp directories
                Path.Combine(UserProfile, "AppData\\Local\\Temp"),
                Path.Combine(UserProfile, "AppData\\LocalLow\\Temp"),
                
                // System temp locations
                @"C:\Temp",
                @"C:\Tmp",
                
                // Windows installer cache
                @"C:\Windows\Installer\$PatchCache$",
                
                // Windows update temp
                @"C:\Windows\SoftwareDistribution\DataStore",
                
                // Event viewer logs (old)
                @"C:\Windows\System32\winevt\Logs\Archive-*",
                
                // Thumbnail cache
                Path.Combine(ProfileAppDataLocal, "Microsoft\\Windows\\Explorer\\thumbcache_*.db"),
                Path.Combine(ProfileAppDataLocal, "IconCache.db"),
                
                // Recent documents
                Path.Combine(ProfileAppDataRoaming, "Microsoft\\Windows\\Recent\\AutomaticDestinations"),
                Path.Combine(ProfileAppDataRoaming, "Microsoft\\Windows\\Recent\\CustomDestinations")
            };

            foreach (var path in additionalPaths)
            {
                CleanPath(path);
            }
        }

        private void CleanErrorReports()
        {
            WriteColored("[*] Cleaning Windows error reports...", ConsoleColor.Cyan);

            var errorPaths = new[]
            {
                Path.Combine(ProfileAppDataLocal, "Microsoft\\Windows\\WER\\ReportArchive"),
                Path.Combine(ProfileAppDataLocal, "Microsoft\\Windows\\WER\\ReportQueue"),
                Path.Combine(ProfileAppDataLocal, "Microsoft\\Windows\\WER\\Temp"),
                Path.Combine(ProfileAppDataLocal, "Microsoft\\Windows\\WER\\ERC"),
                Path.Combine(ProgramData, "Microsoft\\Windows\\WER\\ReportArchive"),
                Path.Combine(ProgramData, "Microsoft\\Windows\\WER\\ReportQueue"),
                Path.Combine(ProgramData, "Microsoft\\Windows\\WER\\Temp"),
                Path.Combine(ProgramData, "Microsoft\\Windows\\WER\\ERC")
            };

            foreach (var path in errorPaths)
            {
                CleanPath(path);
            }
        }

        private void CleanMinidumps()
        {
            WriteColored("[*] Cleaning Windows minidumps...", ConsoleColor.Cyan);
            CleanPath(Path.Combine(WindowsFolder, "Minidump"));
        }

        private void EmptyRecycleBin()
        {
            try
            {
                WriteColored("[*] Emptying Recycle Bin...", ConsoleColor.Cyan);
                int result = SHEmptyRecycleBin(IntPtr.Zero, null,
                    RecycleFlag.SHERB_NOCONFIRMATION | RecycleFlag.SHERB_NOSOUND);

                if (result == 0)
                {
                    WriteColored("[+] Recycle Bin emptied successfully", ConsoleColor.Green);
                }
                else
                {
                    WriteColored($"[!] Recycle Bin operation returned code: {result}", ConsoleColor.Yellow);
                }
            }
            catch (Exception ex)
            {
                WriteColored($"[-] Failed to empty Recycle Bin: {ex.Message}", ConsoleColor.Red);
            }
        }

        private void CleanPath(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    CleanSingleFile(path);
                }
                else if (Directory.Exists(path))
                {
                    CleanDirectoryContents(path);
                }
                else if (path.Contains("*")) // Handle wildcard patterns
                {
                    CleanWildcardPath(path);
                }
            }
            catch (Exception ex)
            {
                WriteColored($"[-] ERROR cleaning {path}: {ex.Message}", ConsoleColor.Red);
            }
        }

        private void CleanWildcardPath(string wildcardPath)
        {
            try
            {
                string directory = Path.GetDirectoryName(wildcardPath);
                string pattern = Path.GetFileName(wildcardPath);

                if (Directory.Exists(directory))
                {
                    var matchingFiles = Directory.GetFiles(directory, pattern, SearchOption.TopDirectoryOnly);
                    foreach (var file in matchingFiles)
                    {
                        CleanSingleFile(file);
                    }

                    var matchingDirs = Directory.GetDirectories(directory, pattern, SearchOption.TopDirectoryOnly);
                    foreach (var dir in matchingDirs)
                    {
                        CleanDirectoryContents(dir);
                    }
                }
            }
            catch (Exception ex)
            {
                WriteColored($"[-] Error processing wildcard path {wildcardPath}: {ex.Message}", ConsoleColor.Red);
            }
        }

        private void CleanSingleFile(string filePath)
        {
            try
            {
                var fileInfo = new FileInfo(filePath);
                if (fileInfo.Exists)
                {
                    long size = fileInfo.Length;

                    // Remove read-only attribute if present
                    if ((fileInfo.Attributes & FileAttributes.ReadOnly) == FileAttributes.ReadOnly)
                    {
                        fileInfo.Attributes &= ~FileAttributes.ReadOnly;
                    }

                    File.Delete(filePath);
                    totalFreedBytes += size;
                    deletedFiles++;
                    WriteColored($"[+] FILE: {filePath}", ConsoleColor.Green);
                }
            }
            catch (UnauthorizedAccessException)
            {
                skippedFiles++;
                WriteColored($"[!] SKIP - NO PERMISSION: {filePath}", ConsoleColor.Yellow);
            }
            catch (IOException)
            {
                skippedFiles++;
                WriteColored($"[!] SKIP - IN USE: {filePath}", ConsoleColor.Yellow);
            }
            catch (Exception ex)
            {
                skippedFiles++;
                WriteColored($"[-] SKIP - ERROR: {filePath}: {ex.Message}", ConsoleColor.Red);
            }
        }

        private void CleanDirectoryContents(string path)
        {
            try
            {
                if (!Directory.Exists(path))
                    return;

                // Delete all files first
                foreach (var file in Directory.GetFiles(path, "*", SearchOption.AllDirectories))
                {
                    CleanSingleFile(file);
                }

                // Delete directories in reverse order (deepest first) but keep the root directory
                var directories = Directory.GetDirectories(path, "*", SearchOption.AllDirectories)
                    .OrderByDescending(d => d.Length)
                    .ToArray();

                foreach (var dir in directories)
                {
                    try
                    {
                        if (Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any())
                        {
                            Directory.Delete(dir);
                            deletedDirs++;
                            WriteColored($"[+] DIR: {dir}", ConsoleColor.Green);
                        }
                    }
                    catch (UnauthorizedAccessException)
                    {
                        WriteColored($"[!] DIR-SKIP - NO PERMISSION: {dir}", ConsoleColor.Yellow);
                    }
                    catch (IOException)
                    {
                        WriteColored($"[!] DIR-SKIP - IN USE: {dir}", ConsoleColor.Yellow);
                    }
                    catch (Exception ex)
                    {
                        WriteColored($"[-] DIR-SKIP - ERROR: {dir}: {ex.Message}", ConsoleColor.Red);
                    }
                }
            }
            catch (Exception ex)
            {
                WriteColored($"[-] Failed to clean directory contents of {path}: {ex.Message}", ConsoleColor.Red);
            }
        }

        private void PrintSummary()
        {
            Console.WriteLine($"\n" + new string('=', 50));
            WriteColored($"CLEANUP SUMMARY", ConsoleColor.Cyan);
            Console.WriteLine(new string('=', 50));
            WriteColored($"Files deleted: {deletedFiles:N0}", ConsoleColor.Green);
            WriteColored($"Folders deleted: {deletedDirs:N0}", ConsoleColor.Green);
            WriteColored($"Skipped/locked items: {skippedFiles:N0}", ConsoleColor.Yellow);
            WriteColored($"Total space freed: {FormatSize(totalFreedBytes)}", ConsoleColor.Cyan);
            Console.WriteLine(new string('=', 50));
        }

        private void WriteColored(string message, ConsoleColor color)
        {
            var previousColor = Console.ForegroundColor;
            Console.ForegroundColor = color;
            Console.WriteLine(message);
            Console.ForegroundColor = previousColor;
        }

        private string FormatSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len /= 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }

        // Get cleaning statistics
        public CleaningStats GetStats()
        {
            return new CleaningStats
            {
                FilesDeleted = deletedFiles,
                DirectoriesDeleted = deletedDirs,
                FilesSkipped = skippedFiles,
                BytesFreed = totalFreedBytes
            };
        }
    }

    // Stats class
    public class CleaningStats
    {
        public int FilesDeleted { get; set; }
        public int DirectoriesDeleted { get; set; }
        public int FilesSkipped { get; set; }
        public long BytesFreed { get; set; }
    }
}