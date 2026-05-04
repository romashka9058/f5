using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Drawing;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Core;
using System.Threading.Tasks;

namespace HotkeyListener
{
    class NotificationForm : Form
    {
        private WebView2 webView;
        private bool result = false;

        public NotificationForm(string title, string message)
        {
            FormBorderStyle = FormBorderStyle.None;
            Size = new Size(500, 250);
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            ControlBox = false;
            MaximizeBox = false;
            MinimizeBox = false;

            var screen = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(screen.Left + 0, screen.Bottom - Height - 0);

            webView = new WebView2
            {Dock = DockStyle.Fill};

            Controls.Add(webView);

            Load += async (s, e) =>
            {
                this.Activate();
                await webView.EnsureCoreWebView2Async();
                webView.CoreWebView2.WebMessageReceived += (sender, args) =>
                {
                    string jsonMessage = args.WebMessageAsJson;
                    string message_text = jsonMessage?.Trim('"') ?? "";
                    result = message_text == "yes";
                    Close();
                };

                string htmlPath = System.IO.Path.Combine(
                    System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location),
                    "index.html"
                );

                string htmlContent = System.IO.File.ReadAllText(htmlPath);
                webView.NavigateToString(htmlContent);
                await Task.Delay(500);
                await webView.CoreWebView2.ExecuteScriptAsync(
                    $"setNotification('{System.Security.SecurityElement.Escape(title)}', '{System.Security.SecurityElement.Escape(message)}')"
                );
            };
        }

        public static bool Show(string title, string message)
        {
            using (var form = new NotificationForm(title, message))
            {
                form.ShowDialog();
                return form.result;
            }
        }
    }

    class HotkeyForm : Form
    {
        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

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
        private const int ID_CTRL_Q = 2;
        private const int ID_ALT_F7 = 3;

        private const uint VK_F5 = 0x74;
        private const uint VK_F7 = 0x76;
        private const uint VK_Q = 0x51;

        private const uint MOD_NONE = 0;
        private const uint MOD_CTRL = 2;
        private const uint MOD_ALT = 1;

        private IntPtr lastWindow;
        private bool suppressHotkey = false;

        public HotkeyForm()
        {
            ShowInTaskbar = false;
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Minimized;

            RegisterHotKey(Handle, ID_F5, MOD_NONE, VK_F5);
            RegisterHotKey(Handle, ID_CTRL_Q, MOD_CTRL, VK_Q);
            RegisterHotKey(Handle, ID_ALT_F7, MOD_ALT, VK_F7);

            Load += (_, _) => Hide();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg != WM_HOTKEY || suppressHotkey)
            {
                base.WndProc(ref m);
                return;
            }

            int id = m.WParam.ToInt32();
            lastWindow = GetForegroundWindow();

            if (id == ID_CTRL_Q)
            {
                Application.Exit();
                return;
            }

            string name = id switch
            {
                ID_F5 => "F5",
                ID_ALT_F7 => "Alt+F7",
                _ => "Unknown"
            };

            if (Confirm(name))
                Execute(id);

            base.WndProc(ref m);
        }

        private bool Confirm(string key)
        {
            return NotificationForm.Show("Подтверждение", $"Точно отправить {key}?");
        }

private void Execute(int id)
{
    suppressHotkey = true;

    try
    {
        if (lastWindow == IntPtr.Zero)
            return;

        uint key = id switch
        {
            ID_F5 => VK_F5,
            ID_ALT_F7 => VK_F7,
            _ => 0
        };

        if (key == 0)
            return;

        // Отправка напрямую в окно
        PostMessage(lastWindow, WM_KEYDOWN, (IntPtr)key, IntPtr.Zero);
        PostMessage(lastWindow, WM_KEYUP, (IntPtr)key, IntPtr.Zero);
    }
    finally
    {
        suppressHotkey = false;
    }
}

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            UnregisterHotKey(Handle, ID_F5);
            UnregisterHotKey(Handle, ID_CTRL_Q);
            UnregisterHotKey(Handle, ID_ALT_F7);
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