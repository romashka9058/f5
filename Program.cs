using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HotkeyListener
{
    class HotkeyForm : Form
    {
        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        private const int WM_HOTKEY = 0x0312;
        private const uint WM_KEYDOWN = 0x0100;
        private const uint WM_KEYUP = 0x0101;

        private const int ID_F5 = 1;
        private const uint VK_F5 = 0x74;
        private const uint MOD_NONE = 0;

        private IntPtr lastWindow;
        private bool pendingF5;
        private Timer f5ConfirmTimer;
        private const int F5_CONFIRM_TIMEOUT = 5000;

        public HotkeyForm()
        {
            ShowInTaskbar = false;
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Minimized;

            RegisterHotKey(Handle, ID_F5, MOD_NONE, VK_F5);

            Load += (_, _) =>
            {
                Hide();
                f5ConfirmTimer = new Timer { Interval = F5_CONFIRM_TIMEOUT };
                f5ConfirmTimer.Tick += (s, e) =>
                {
                    pendingF5 = false;
                    f5ConfirmTimer.Stop();
                };
            };
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg != WM_HOTKEY)
            {
                base.WndProc(ref m);
                return;
            }

            int id = m.WParam.ToInt32();

            if (id == ID_F5)
            {
                if (pendingF5)
                {
                    f5ConfirmTimer.Stop();
                    pendingF5 = false;
                    ExecuteF5();
                }
                else
                {
                    lastWindow = GetForegroundWindow();
                    pendingF5 = true;
                    f5ConfirmTimer.Start();
                }

                return;
            }

            base.WndProc(ref m);
        }

        private void ExecuteF5()
        {
            if (lastWindow == IntPtr.Zero)
                return;

            PostMessage(lastWindow, WM_KEYDOWN, (IntPtr)VK_F5, IntPtr.Zero);
            PostMessage(lastWindow, WM_KEYUP, (IntPtr)VK_F5, IntPtr.Zero);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            UnregisterHotKey(Handle, ID_F5);
            base.OnFormClosing(e);
        }
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new HotkeyForm());
        }
    }
}
