using System;
using System.Threading.Tasks;
using AuthLib;
using Tweeks;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Security.Principal;

namespace KeyAuth
{
    class Program
    {

        private static readonly string LICENSE_FILE_PATH = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "YourApp", "license.dat");
        private static readonly string API_KEY = "2638d1b74dcb26adaaa2d822785e454b";

        [STAThread]
        static void Main(string[] args)
        {
            MainAsync(args).GetAwaiter().GetResult();
        }

        static async Task MainAsync(string[] args)
        {
            // בדיקה מהירה ויעילה
            if (!IsAdmin())
            {
                StartAsAdmin();
                return;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(LICENSE_FILE_PATH));

            if (!Auth.Initialize(API_KEY))
            {
                WriteColored("Failed to initialize Auth library.", ConsoleColor.Red);
                return;
            }
            WriteColored("Auth Library Initialized", ConsoleColor.Green);

            string licenseKey = LoadLicenseKey();
            bool isValid = false;

            if (!string.IsNullOrEmpty(licenseKey))
            {
                WriteColored("Validating license...", ConsoleColor.Green);
                isValid = await ValidateLicense(licenseKey);

                if (!isValid)
                {
                    WriteColored("License invalid", ConsoleColor.Red);
                    DeleteLicenseKey();
                    licenseKey = null;
                }
            }

            while (!isValid)
            {
                Console.Write("License Key: ");
                licenseKey = Console.ReadLine();

                if (string.IsNullOrWhiteSpace(licenseKey))
                {
                    WriteColored("License required", ConsoleColor.Red);
                    continue;
                }

                try
                {
                    string response = await Auth.AuthenticateAsync(licenseKey);

                    if (response.Contains("Authentication Successful"))
                    {
                        WriteColored("License accepted", ConsoleColor.Green);
                        isValid = true;
                        SaveLicenseKey(licenseKey);
                    }
                    else
                    {
                        WriteColored($"License rejected: {response}", ConsoleColor.Red);
                        Console.Write("Try again? (y/n): ");
                        if (Console.ReadLine()?.ToLower() != "y") return;
                    }
                }
                catch (Exception ex)
                {
                    WriteColored($"Connection error: {ex.Message}", ConsoleColor.DarkYellow);
                    Console.Write("Try again? (y/n): ");
                    if (Console.ReadLine()?.ToLower() != "y") return;
                }
            }

            Console.Clear();



            WriteColored("Starting application...", ConsoleColor.Green);
            new Main().Start();
        }

        private static async Task<bool> ValidateLicense(string licenseKey)
        {
            try
            {
                string message = await Auth.AuthenticateAsync(licenseKey);

                if (message.ToLower().Contains("authentication successful"))
                    return true;

                if (message.ToLower().Contains("hwid") ||
                    message.ToLower().Contains("reset") ||
                    message.ToLower().Contains("device"))
                {
                    DeleteLicenseKey();
                }

                return false;
            }
            catch
            {
                return false;
            }
        }

        private static void WriteColored(string text, ConsoleColor color)
        {
            var original = Console.ForegroundColor;
            Console.ForegroundColor = color;
            Console.WriteLine(text);
            Console.ForegroundColor = original;
        }

        private static bool SaveLicenseKey(string licenseKey)
        {
            try
            {
                string encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(licenseKey + "_license"));
                File.WriteAllText(LICENSE_FILE_PATH, encoded);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static string LoadLicenseKey()
        {
            try
            {
                if (!File.Exists(LICENSE_FILE_PATH)) return null;

                string encoded = File.ReadAllText(LICENSE_FILE_PATH);
                string decoded = Encoding.UTF8.GetString(Convert.FromBase64String(encoded));

                return decoded.EndsWith("_license") ? decoded.Substring(0, decoded.Length - 8) : null;
            }
            catch
            {
                return null;
            }
        }

        private static void DeleteLicenseKey()
        {
            try
            {
                if (File.Exists(LICENSE_FILE_PATH))
                    File.Delete(LICENSE_FILE_PATH);
            }
            catch { }
        }
        // בדיקה מהירה בלי יצירת אובייקטים מיותרים
        static bool IsAdmin()
        {
            using (var identity = WindowsIdentity.GetCurrent())
            {
                var principal = new WindowsPrincipal(identity);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
        }

        // הפעלה מחדש יעילה
        static void StartAsAdmin()
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = Process.GetCurrentProcess().MainModule.FileName,
                    UseShellExecute = true,
                    Verb = "runas"
                });
            }
            catch
            {
                // אם נכשל - תן למשתמש לדעת
                Console.WriteLine("Admin privileges required. Please run as administrator.");
                Console.ReadKey();
            }
        }
    }
}