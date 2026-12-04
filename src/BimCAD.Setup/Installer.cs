using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using Microsoft.Win32;

namespace BimCAD.Setup
{
    /// <summary>BimCAD plaginini per-user o'rnatadi.</summary>
    internal static class Installer
    {
        public const string ProductName = "BimCAD";
        public const string Version = "0.5.0";

        private const string BundleName = "BimCAD.bundle";

        public static string AppPluginsDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Autodesk",
                    "ApplicationPlugins");
            }
        }

        public static string BundleDir
        {
            get { return Path.Combine(AppPluginsDir, BundleName); }
        }

        public static string LocalDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "BimCAD");
            }
        }

        public static string UninstallerPath
        {
            get { return Path.Combine(LocalDir, "BimCAD_Uninstall.exe"); }
        }

        internal static void Trace(string message)
        {
            try
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "BimCAD");
                Directory.CreateDirectory(dir);
                File.AppendAllText(
                    Path.Combine(dir, "setup.log"),
                    DateTime.Now.ToString("HH:mm:ss.fff") + " " + message + Environment.NewLine);
            }
            catch
            {
                // e'tiborsiz
            }
        }

        public static void Install(Action<string> log)
        {
            Trace("Install: boshlandi");

            if (IsAutoCadRunning())
                log("Diqqat: AutoCAD ochiq. O'rnatishdan keyin uni qayta ishga tushiring.");

            log("Plagin papkasi: " + BundleDir);
            Directory.CreateDirectory(LocalDir);

            if (Directory.Exists(BundleDir))
            {
                log("Avvalgi versiya o'chirilmoqda...");
                Directory.Delete(BundleDir, true);
            }

            Trace("Install: eski versiya o'chirildi");

            string tempRoot = Path.Combine(Path.GetTempPath(), "bimcad_" + Guid.NewGuid().ToString("N"));
            string zipPath = tempRoot + ".zip";
            string extractDir = tempRoot + "_x";

            try
            {
                log("Paket chiqarilmoqda...");
                ExtractResource("payload.zip", zipPath);
                ZipFile.ExtractToDirectory(zipPath, extractDir);

                Trace("Install: paket chiqarildi");

                string source = Path.Combine(extractDir, BundleName);
                if (!Directory.Exists(source))
                    throw new InvalidOperationException("Paket ichida " + BundleName + " topilmadi.");

                CopyDirectory(source, BundleDir);
                Trace("Install: fayllar ko'chirildi");
                log("Plagin o'rnatildi: " + BundleDir);

                ExtractResource("uninstall.exe", UninstallerPath);
                log("O'chirish dasturi qo'shildi: " + UninstallerPath);

                WriteUninstallCmd();
                WriteRegistry();
                Trace("Install: ro'yxatga olindi");
                log("Tizimga ro'yxatga olindi (HKCU).");
                log("Tayyor. AutoCAD'ni ishga tushiring va lentada \"BimCAD\" tabini ko'ring.");
            }
            finally
            {
                TryDeleteFile(zipPath);
                TryDeleteDirectory(extractDir);
                TryDeleteDirectory(tempRoot);
            }
        }

        private static void ExtractResource(string name, string targetPath)
        {
            Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
            if (stream == null)
                throw new InvalidOperationException("O'rnatuvchi ichida " + name + " resursi topilmadi.");

            using (stream)
            using (FileStream file = File.Create(targetPath))
            {
                stream.CopyTo(file);
            }
        }

        private static void WriteUninstallCmd()
        {
            string content =
                "@echo off\r\n" +
                "start \"\" \"" + UninstallerPath + "\"\r\n";

            File.WriteAllText(Path.Combine(BundleDir, "uninstall.cmd"), content);
        }

        private static void WriteRegistry()
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Uninstall\BimCAD"))
            {
                key.SetValue("DisplayName", "BimCAD " + Version + " (AutoCAD plagini)");
                key.SetValue("DisplayVersion", Version);
                key.SetValue("Publisher", "BimCAD");
                key.SetValue("InstallLocation", BundleDir);
                key.SetValue("DisplayIcon", UninstallerPath);
                key.SetValue("UninstallString", "\"" + UninstallerPath + "\"");
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }

            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\BimCAD\Setup"))
            {
                key.SetValue("InstallPath", BundleDir);
                key.SetValue("Version", Version);
            }
        }

        private static bool IsAutoCadRunning()
        {
            try
            {
                return Process.GetProcessesByName("acad").Length > 0;
            }
            catch
            {
                return false;
            }
        }

        private static void CopyDirectory(string source, string destination)
        {
            Directory.CreateDirectory(destination);

            foreach (string file in Directory.GetFiles(source))
                File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), true);

            foreach (string directory in Directory.GetDirectories(source))
                CopyDirectory(directory, Path.Combine(destination, Path.GetFileName(directory)));
        }

        private static void TryDeleteFile(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch
            {
                // e'tiborsiz
            }
        }

        private static void TryDeleteDirectory(string path)
        {
            try
            {
                if (Directory.Exists(path))
                    Directory.Delete(path, true);
            }
            catch
            {
                // e'tiborsiz
            }
        }
    }
}
