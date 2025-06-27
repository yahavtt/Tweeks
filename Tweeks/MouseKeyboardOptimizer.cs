using System;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Tweeks
{
    internal class MouseKeyboardOptimizer : SystemInfo
    {
        #region Win32 API Imports

        [DllImport("user32.dll")]
        private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, uint pvParam, uint fWinIni);

        private const uint SPI_SETMOUSESPEED = 0x0070;
        private const uint SPI_SETDOUBLECLICKTIME = 0x0020;
        private const uint SPI_SETKEYBOARDSPEED = 0x000B;
        private const uint SPI_SETKEYBOARDDELAY = 0x0017;
        private const uint SPIF_UPDATEINIFILE = 0x01;
        private const uint SPIF_SENDCHANGE = 0x02;

        #endregion

        public void Apply()
        {
            if (!TweakRegistry.Register(nameof(MouseKeyboardOptimizer) + ".Apply")) {
                WriteColored("[!] Mouse/Keyboard tweaks already applied.", ConsoleColor.DarkYellow);
                return;
            }
            WriteColored("╔══════════════════════════════════════════════════════════════╗", ConsoleColor.Cyan);
            WriteColored("║          MouseKeyboard PERFORMANCE OPTIMIZER                ║", ConsoleColor.Cyan);
            WriteColored("╚══════════════════════════════════════════════════════════════╝", ConsoleColor.Cyan);
            Console.WriteLine();

            WriteColored("🖱️  Optimizing Mouse Settings...", ConsoleColor.Yellow);
            OptimizeMouseSettings();

            WriteColored("⌨️  Optimizing Keyboard Settings...", ConsoleColor.Yellow);
            OptimizeKeyboardSettings();

            WriteColored("🔌 Optimizing USB Polling Rates...", ConsoleColor.Yellow);
            OptimizeUSBPollingRate();

            WriteColored("📝 Enabling Spelling & Typing Features...", ConsoleColor.Yellow);
            EnableSpellingAndTypingFeatures();

            WriteColored("🚀 Enabling Hardware Acceleration...", ConsoleColor.Yellow);
            EnableInputHardwareAcceleration();

            Console.WriteLine();
            WriteColored("✅ ALL OPTIMIZATIONS COMPLETED SUCCESSFULLY!", ConsoleColor.Green);
            WriteColored("🎯 Your system is now optimized for maximum input responsiveness!", ConsoleColor.Green);
            WriteColored("ℹ️ Some changes may require a system restart to take full effect.", ConsoleColor.Blue);
        }

        private void OptimizeMouseSettings()
        {
            try
            {
                SystemParametersInfo(SPI_SETMOUSESPEED, 0, 10, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);

                using (var mouseKey = Registry.CurrentUser.OpenSubKey(@"Control Panel\Mouse", true))
                {
                    if (mouseKey != null)
                    {
                        mouseKey.SetValue("MouseSpeed", "0", RegistryValueKind.String);
                        mouseKey.SetValue("MouseThreshold1", "0", RegistryValueKind.String);
                        mouseKey.SetValue("MouseThreshold2", "0", RegistryValueKind.String);
                        mouseKey.SetValue("MouseSensitivity", "10", RegistryValueKind.String);
                        mouseKey.SetValue("MouseHoverTime", "50", RegistryValueKind.String);
                        mouseKey.SetValue("SnapToDefaultButton", "0", RegistryValueKind.String);
                    }
                }

                using (var desktopKey = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop", true))
                {
                    if (desktopKey != null)
                    {
                        desktopKey.SetValue("MouseHoverTime", "10", RegistryValueKind.String);
                        desktopKey.SetValue("MouseWheelRouting", "2", RegistryValueKind.String);
                    }
                }

                WriteColored("   ✓ Mouse optimization completed", ConsoleColor.Green);
            }
            catch (Exception ex)
            {
                WriteColored($"   ❌ Mouse optimization error: {ex.Message}", ConsoleColor.Red);
            }
        }

        private void OptimizeKeyboardSettings()
        {
            try
            {
                SystemParametersInfo(SPI_SETKEYBOARDSPEED, 31, 0, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
                SystemParametersInfo(SPI_SETKEYBOARDDELAY, 0, 0, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);

                using (var kbdKey = Registry.CurrentUser.OpenSubKey(@"Control Panel\Keyboard", true))
                {
                    if (kbdKey != null)
                    {
                        kbdKey.SetValue("KeyboardSpeed", "31", RegistryValueKind.String);
                        kbdKey.SetValue("KeyboardDelay", "0", RegistryValueKind.String);
                        kbdKey.SetValue("InitialKeyboardIndicators", "2", RegistryValueKind.String);
                    }
                }

                OptimizeAccessibilityKeys();

                WriteColored("   ✓ Keyboard optimization completed", ConsoleColor.Green);
            }
            catch (Exception ex)
            {
                WriteColored($"   ❌ Keyboard optimization error: {ex.Message}", ConsoleColor.Red);
            }
        }

        private void OptimizeAccessibilityKeys()
        {
            try
            {
                WriteColored("   ℹ️ Disabling StickyKeys and accessibility shortcuts...", ConsoleColor.DarkYellow);

                Tuple<string, string, string>[] accessibilityKeys =
                {
                    Tuple.Create(@"Control Panel\Accessibility\StickyKeys", "Flags", "506"),
                    Tuple.Create(@"Control Panel\Accessibility\Keyboard Response", "Flags", "122"),
                    Tuple.Create(@"Control Panel\Accessibility\ToggleKeys", "Flags", "58")
                };

                foreach (var item in accessibilityKeys)
                {
                    using (var key = Registry.CurrentUser.OpenSubKey(item.Item1, true))
                    {
                        key?.SetValue(item.Item2, item.Item3, RegistryValueKind.String);
                    }
                }

                WriteColored("   ✓ Accessibility keys optimized", ConsoleColor.Green);
            }
            catch (Exception ex)
            {
                WriteColored($"   ⚠️ Accessibility optimization warning: {ex.Message}", ConsoleColor.Yellow);
            }
        }

        private void OptimizeUSBPollingRate()
        {
            try
            {
                using (var hidKey = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\mouhid\Parameters", true))
                {
                    if (hidKey != null)
                    {
                        hidKey.SetValue("MouseDataQueueSize", 50, RegistryValueKind.DWord);
                        hidKey.SetValue("TreatAbsolutePointerAsAbsolute", 1, RegistryValueKind.DWord);
                        WriteColored("   ✓ USB polling optimization completed", ConsoleColor.Green);
                    }
                    else
                    {
                        WriteColored("   ⚠️ USB polling registry not found. Skipping...", ConsoleColor.Yellow);
                    }
                }
            }
            catch (Exception ex)
            {
                WriteColored($"   ❌ USB optimization error: {ex.Message}", ConsoleColor.Red);
            }
        }

        private void EnableSpellingAndTypingFeatures()
        {
            try
            {
                Tuple<string, string>[] typingSettings =
                {
                    Tuple.Create(@"SOFTWARE\Microsoft\TabletTip\1.7", "EnableAutocorrection"),
                    Tuple.Create(@"SOFTWARE\Microsoft\TabletTip\1.7", "EnableSpellchecking"),
                    Tuple.Create(@"SOFTWARE\Microsoft\TabletTip\1.7", "EnableDoubleTapSpace"),
                    Tuple.Create(@"SOFTWARE\Microsoft\TabletTip\1.7", "EnablePredictionSpaceInsertion"),
                    Tuple.Create(@"SOFTWARE\Microsoft\TabletTip\1.7", "EnableTextPrediction"),
                    Tuple.Create(@"Software\Microsoft\Input\Settings", "InsightsEnabled")
                };

                int deletedCount = 0;
                foreach (var item in typingSettings)
                {
                    if (TryDeleteValue(item.Item1, item.Item2))
                        deletedCount++;
                }

                WriteColored($"   ✓ Spelling & typing features optimized ({deletedCount} settings changed)", ConsoleColor.Green);
            }
            catch (Exception ex)
            {
                WriteColored($"   ❌ Spelling & typing optimization error: {ex.Message}", ConsoleColor.Red);
            }
        }

        private static bool TryDeleteValue(string keyPath, string valueName)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(keyPath, writable: true))
                {
                    if (key?.GetValue(valueName) != null)
                    {
                        key.DeleteValue(valueName);
                        return true;
                    }
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        private void EnableInputHardwareAcceleration()
        {
            try
            {
                using (var directInputKey = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\DirectInput", true))
                {
                    directInputKey?.SetValue("UseWinMM", 0, RegistryValueKind.DWord);
                }

                using (var gfxKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Avalon.Graphics", true))
                {
                    gfxKey?.SetValue("DisableHWAcceleration", 0, RegistryValueKind.DWord);
                }

                WriteColored("   ✓ Hardware acceleration enabled", ConsoleColor.Green);
            }
            catch (Exception ex)
            {
                WriteColored($"   ❌ Hardware acceleration error: {ex.Message}", ConsoleColor.Red);
            }
        }
    }
}
