using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace BimCAD.Uninstall
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            bool silent = HasFlag(args, "/silent") || HasFlag(args, "-s");

            try
            {
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                string bundle = Path.Combine(appData, "Autodesk", "ApplicationPlugins", "BimCAD.bundle");
                string local = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "BimCAD");

                if (Directory.Exists(bundle))
                    Directory.Delete(bundle, true);

                Registry.CurrentUser.DeleteSubKeyTree(
                    @"Software\Microsoft\Windows\CurrentVersion\Uninstall\BimCAD", false);
                Registry.CurrentUser.DeleteSubKeyTree(@"Software\BimCAD", false);

                ScheduleSelfCleanup(local);

                if (!silent)
                {
                    MessageBox.Show(
                        "BimCAD o'chirildi." + Environment.NewLine +
                        Environment.NewLine +
                        "AutoCAD ochiq bo'lsa, uni qayta ishga tushiring.",
                        "BimCAD",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                if (silent)
                {
                    Environment.Exit(1);
                }

                MessageBox.Show("O'chirishda xatolik:\n" + ex.Message, "BimCAD",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>O'chirish dasturi o'z papkasini keyin tozalashi uchun vaqtinchalik skript yozadi.</summary>
        private static void ScheduleSelfCleanup(string localDir)
        {
            string script = Path.Combine(Path.GetTempPath(), "bimcad_uninstall_" + Guid.NewGuid().ToString("N") + ".cmd");

            string content =
                "@echo off\r\n" +
                "for /l %%i in (1,1,10) do (\r\n" +
                "  rmdir /s /q \"" + localDir + "\" 2>nul\r\n" +
                "  if not exist \"" + localDir + "\" goto done\r\n" +
                "  timeout /t 1 /nobreak >nul\r\n" +
                ")\r\n" +
                ":done\r\n" +
                "del /f /q \"%~f0\" >nul 2>&1\r\n";

            File.WriteAllText(script, content);

            try
            {
                Process.Start(new ProcessStartInfo("cmd.exe", "/c \"" + script + "\"")
                {
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    WindowStyle = ProcessWindowStyle.Hidden
                });
            }
            catch
            {
                // tozalash bajarilmasa ham o'chirish natijasi saqlanadi
            }
        }

        private static bool HasFlag(string[] args, string flag)
        {
            if (args == null)
                return false;

            foreach (string arg in args)
            {
                if (string.Equals(arg, flag, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }
    }
}
