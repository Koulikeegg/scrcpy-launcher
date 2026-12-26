using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace ScrcpyLauncher
{
    static class Program
    {
        static Mutex singleInstanceMutex;

        [DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")]
        static extern bool SetForegroundWindow(IntPtr hWnd);

        static void ActivateExisting()
        {
            try
            {
                int me = Process.GetCurrentProcess().Id;
                foreach (Process p in Process.GetProcessesByName("ScrcpyLauncher"))
                {
                    if (p.Id == me) continue;
                    IntPtr h = p.MainWindowHandle;
                    if (h != IntPtr.Zero)
                    {
                        ShowWindow(h, 9); // SW_RESTORE
                        SetForegroundWindow(h);
                        break;
                    }
                }
            }
            catch { }
        }

        [STAThread]
        static void Main()
        {
            bool createdNew;
            singleInstanceMutex = new Mutex(true, "Local\\ScrcpyLauncher-SingleInstance-20261221", out createdNew);
            if (!createdNew)
            {
                ActivateExisting();
                return;
            }
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
            {
                Ui.Dpi = g.DpiX;
                if (Ui.Dpi < 96f) Ui.Dpi = 96f;
                Ui.Scale = Ui.Dpi / 96f;
            }
            Fonts.Init();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new LauncherForm());
            GC.KeepAlive(singleInstanceMutex);
        }
    }
}
