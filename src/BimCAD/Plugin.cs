using System;
using System.IO;
using Autodesk.AutoCAD.Runtime;
using Exception = System.Exception;

[assembly: ExtensionApplication(typeof(BimCAD.BimCadPlugin))]
[assembly: CommandClass(typeof(BimCAD.Commands))]
[assembly: CommandClass(typeof(BimCAD.Rooms))]
[assembly: CommandClass(typeof(BimCAD.PdfExport))]
[assembly: CommandClass(typeof(BimCAD.Walls))]
[assembly: CommandClass(typeof(BimCAD.Openings))]
[assembly: CommandClass(typeof(BimCAD.Finish))]

namespace BimCAD
{
    /// <summary>AutoCAD plaginining kirish nuqtasi.</summary>
    public sealed class BimCadPlugin : IExtensionApplication
    {
        public void Initialize()
        {
            Log.Info("BimCAD ishga tushdi.");
            try
            {
                RibbonBuilder.Attach();
            }
            catch (Exception ex)
            {
                Log.Error("Ribbon", ex);
            }
        }

        public void Terminate()
        {
            try
            {
                RibbonBuilder.Detach();
            }
            catch (Exception ex)
            {
                Log.Error("Terminate", ex);
            }
        }
    }

    /// <summary>Oddiy fayl jurnali: %LOCALAPPDATA%\BimCAD\BimCAD.log</summary>
    internal static class Log
    {
        private static readonly object Sync = new object();

        private static string FilePath
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "BimCAD");
                Directory.CreateDirectory(dir);
                return Path.Combine(dir, "BimCAD.log");
            }
        }

        public static void Info(string message)
        {
            Write("INFO", message);
        }

        public static void Error(string where, Exception ex)
        {
            Write("ERROR", where + ": " + ex);
        }

        private static void Write(string level, string message)
        {
            try
            {
                lock (Sync)
                {
                    File.AppendAllText(
                        FilePath,
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " [" + level + "] " + message + Environment.NewLine);
                }
            }
            catch
            {
                // jurnal yozilmasa ham plaginni ishlashdan to'xtatmaymiz
            }
        }
    }
}
