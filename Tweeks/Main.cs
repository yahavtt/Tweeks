using System;
using Tweeks;
using System.Threading;
using System.Threading.Tasks;

namespace Tweeks
{
    internal class Main : SystemInfo
    {
        private static readonly Lazy<Nvidia> _nvidia = new Lazy<Nvidia>(() => new Nvidia());
        private static readonly Lazy<AMD> _amd = new Lazy<AMD>(() => new AMD());
        private static readonly Lazy<PerformanceOptimizer> _performance = new Lazy<PerformanceOptimizer>(() => new PerformanceOptimizer());
        private static readonly Lazy<Windows> _windows = new Lazy<Windows>(() => new Windows());
        private static readonly Lazy<MemoryOptimizer> _memory = new Lazy<MemoryOptimizer>(() => new MemoryOptimizer());
        private static readonly Lazy<NetworkOptimizer> _network = new Lazy<NetworkOptimizer>(() => new NetworkOptimizer());
        private static readonly Lazy<StorageOptimizer> _storage = new Lazy<StorageOptimizer>(() => new StorageOptimizer());
        private static readonly Lazy<CleanTempFiles> _cleaner = new Lazy<CleanTempFiles>(() => new CleanTempFiles());

        public void Start()
        {
            ShowTweeksMenu();
        }

        private void ShowTweeksMenu()
        {
            while (true)
            {
                Console.Clear();
                base.PrintSystemSpecs();

                Console.WriteLine("\nTweeks Menu");
                Console.WriteLine("1. All Optimizations");
                Console.WriteLine("2. Turbo Power Profile");
                Console.WriteLine("3. Memory Boost Only");
                Console.WriteLine("4. Network Optimizer");
                Console.WriteLine("5. Clean Temp Files");
                Console.WriteLine("6. Exit");
                Console.Write("Select option (1-6): ");

                var input = Console.ReadLine();
                if (!int.TryParse(input, out int choice) || choice < 1 || choice > 6)
                {
                    base.WriteError("Invalid input. Please enter 1-6");
                    continue;
                }

                switch (choice)
                {
                    case 1:
                        ApplyAllTweaks();
                        break;
                    case 2:
                        TurboPowerProfile();
                        break;
                    case 3:
                        ApplyMemoryBoost();
                        break;
                    case 4:
                        NetworkOptimizerMenu();
                        break;
                    case 5:
                        ApplyCleanTempFiles();
                        break;
                    case 6:
                        return;
                }
            }
        }

        private void ApplyAllTweaks()
        {
            Console.WriteLine("\nApplying All Optimizations...\n");
            try
            {
                ApplyGraphicsOptimizations();
                _performance.Value.Apply();
                _windows.Value.Apply();
                _memory.Value.Apply();
                _network.Value.Apply().GetAwaiter().GetResult();
                _storage.Value.Apply();
                _cleaner.Value.Apply();
                base.WriteSuccess("All optimizations completed successfully");
            }
            catch (Exception ex)
            {
                base.WriteError("Optimization failed: " + ex.Message);
            }
            base.RestartComputer();
            WaitForKey();
        }

        private void ApplyGraphicsOptimizations()
        {
            try
            {
                if (base.HasNvidiaGpu()) _nvidia.Value.ApplyNvidiaOptimizations();
                else if (base.HasAmdHardware()) _amd.Value.ApplyAmdOptimizations();
                else base.WriteWarning("No dedicated GPU detected - skipping graphics optimizations");
            }
            catch (Exception ex)
            {
                base.WriteError("Graphics optimization failed: " + ex.Message);
            }
        }

        private void NetworkOptimizerMenu()
        {
            while (true)
            {
                Console.Clear();
                Console.WriteLine("Network Optimizer Menu");
                Console.WriteLine("1. Run Optimization Now");
                Console.WriteLine("2. Live Ping Monitor");
                Console.WriteLine("3. Return to Main Menu");
                Console.Write("Select option (1-3): ");

                var input = Console.ReadLine();
                if (!int.TryParse(input, out int choice) || choice < 1 || choice > 3)
                {
                    base.WriteError("Invalid input. Please enter 1-3");
                    continue;
                }

                switch (choice)
                {
                    case 1:
                        RunGeneralOptimization();
                        break;
                    case 2:
                        RunLiveMonitor();
                        break;
                    case 3:
                        return;
                }
            }
        }

        private void RunGeneralOptimization()
        {
            try
            {
                _network.Value.Apply().GetAwaiter().GetResult();
                base.WriteSuccess("General network optimization completed!");
            }
            catch (Exception ex)
            {
                base.WriteError("General network optimization failed: " + ex.Message);
            }
            WaitForKey();
        }

        private void RunLiveMonitor()
        {
            Console.WriteLine("\nStarting Live Ping Monitor...");
            Console.WriteLine("Press Q to return to menu\n");

            Task monitorTask = Task.Run(() => _network.Value.StartAutoOptimize(60));

            while (true)
            {
                if (Console.KeyAvailable)
                {
                    var key = Console.ReadKey(true).KeyChar;
                    if (char.ToUpperInvariant(key) == 'Q' || key == '/' || key == 'ק')
                    {
                        _network.Value.StopAutoOptimize();
                        break;
                    }
                }
                Thread.Sleep(100);
            }
            _network.Value.StopAutoOptimize();
            monitorTask.Wait();
            Console.Clear();
            Console.WriteLine("Stopping monitor... Returning to Network Optimizer Menu...");
            Thread.Sleep(500);
        }

        private void ApplyMemoryBoost()
        {
            try
            {
                _memory.Value.BoostRam();
                base.WriteSuccess("Memory optimization (BoostRam) completed!");
            }
            catch (Exception ex)
            {
                base.WriteError("Memory optimization failed: " + ex.Message);
            }
            WaitForKey();
        }

        private void TurboPowerProfile()
        {
            while (true)
            {
                Console.Clear();
                Console.WriteLine("1. ApplyTurboPowerProfile");
                Console.WriteLine("2. DeleteTurboPowerProfile  (reset)");
                Console.WriteLine("3. Return to Main Menu");
                Console.Write("Select option (1-3): ");

                var input = Console.ReadLine();
                if (!int.TryParse(input, out int choice) || choice < 1 || choice > 3)
                {
                    base.WriteError("Invalid input. Please enter 1-3");
                    WaitForKey();
                    continue;
                }

                switch (choice)
                {
                    case 1:
                        _performance.Value.ApplyTurboPowerProfile();
                        WaitForKey();
                        break;
                    case 2:
                        _performance.Value.DeleteTurboPowerProfile();
                        WaitForKey();
                        break;
                    case 3:
                        return;
                }
            }
        }

        private void ApplyCleanTempFiles()
        {
            _cleaner.Value.Apply();
            WaitForKey();
        }

        private void WaitForKey()
        {
            Console.WriteLine("\nPress any key to continue...");
            Console.ReadKey(true);
        }
    }
}
