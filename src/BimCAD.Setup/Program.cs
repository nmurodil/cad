using System;
using System.IO;
using System.Windows.Forms;

namespace BimCAD.Setup
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            bool silent = HasFlag(args, "/silent") || HasFlag(args, "-s");

            if (silent)
            {
                try
                {
                    Installer.Trace("Main: silent rejim");
                    Installer.Install(delegate { });
                    Installer.Trace("Main: tayyor");
                    Environment.Exit(0);
                }
                catch (Exception ex)
                {
                    try
                    {
                        File.AppendAllText(
                            Path.Combine(Path.GetTempPath(), "bimcad_setup_error.txt"),
                            DateTime.Now + ": " + ex + Environment.NewLine);
                    }
                    catch
                    {
                        // e'tiborsiz
                    }

                    Installer.Trace("Main: xato");
                    Environment.Exit(1);
                }

                return;
            }

            System.Windows.Forms.Application.EnableVisualStyles();
            System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);
            System.Windows.Forms.Application.Run(new SetupForm());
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
