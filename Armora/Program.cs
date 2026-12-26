using System;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;
using AotForms;
using BluestacksRpmWpm;

namespace Armora
{
    internal static class Program
    {
        internal static IntPtr FindEmulatorMainWindow()
        {
            var proc = Process.GetProcessesByName("HD-Player")
                .FirstOrDefault(p => !p.HasExited && p.MainWindowHandle != IntPtr.Zero);
            return proc?.MainWindowHandle ?? IntPtr.Zero;
        }

        [STAThread]
        public static void Main()
        {
            try
            {
                AdbHelper.Initilize();

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred: {ex.Message}\nStack Trace: {ex.StackTrace}", "Armora Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                BluestacksMemory.Shutdown();
            }
        }
    }
}
