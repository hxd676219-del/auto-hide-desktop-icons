using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AutoHideDesktopIcons
{
    internal static class Program
    {
        public const string MutexName = "Local\\AutoHideDesktopIcons_SingleInstance_6E1B";
        public const string WindowTitle = "AutoHideDesktopIcons.HiddenMainWindow";
        public const int WM_APP_SHOW = 0x8000 + 1;
        public const int WM_APP_HIDE = 0x8000 + 2;
        public const int WM_APP_TOGGLE = 0x8000 + 3;

        [STAThread]
        private static void Main(string[] args)
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    // 已有实例在运行：转发 show / hide / toggle 命令后退出
                    ForwardCommandToRunningInstance(args);
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                DesktopContextMenu.EnsureInstalled();
                Application.Run(new TrayForm(ParseCommand(args)));
            }
        }

        private static int ParseCommand(string[] args)
        {
            if (args == null || args.Length == 0) return 0;
            string command = args[0].Trim().TrimStart('-', '/').ToLowerInvariant();
            switch (command)
            {
                case "show":
                case "显示":
                    return WM_APP_SHOW;
                case "hide":
                case "隐藏":
                    return WM_APP_HIDE;
                case "toggle":
                case "切换":
                    return WM_APP_TOGGLE;
                default:
                    return 0;
            }
        }

        private static void ForwardCommandToRunningInstance(string[] args)
        {
            int message = ParseCommand(args);
            if (message == 0) return;

            IntPtr hwnd = Native.FindWindow(null, WindowTitle);
            if (hwnd != IntPtr.Zero)
            {
                Native.PostMessage(hwnd, (uint)message, IntPtr.Zero, IntPtr.Zero);
            }
        }
    }

    /// <summary>
    /// 在桌面空白处右键菜单里加入 “桌面图标自动隐藏” 子菜单（写入 HKCU，无需管理员权限）。
    /// </summary>
    internal static class DesktopContextMenu
    {
        private const string ShellKeyPath = @"Software\Classes\DesktopBackground\Shell\AutoHideDesktopIcons";
        private const string MenuText = "桌面图标自动隐藏";

        public static void EnsureInstalled()
        {
            try
            {
                string exePath = Application.ExecutablePath;
                using (RegistryKey root = Registry.CurrentUser.CreateSubKey(ShellKeyPath))
                {
                    if (root == null) return;

                    root.SetValue("MUIVerb", MenuText, RegistryValueKind.String);
                    root.SetValue("SubCommands", "", RegistryValueKind.String);
                    root.SetValue("Icon", "\"" + exePath + "\",0", RegistryValueKind.String);

                    using (RegistryKey showKey = root.CreateSubKey(@"shell\show"))
                    {
                        showKey.SetValue("MUIVerb", "显示桌面图标（取消隐藏）", RegistryValueKind.String);
                        using (RegistryKey commandKey = showKey.CreateSubKey("command"))
                        {
                            commandKey.SetValue(null, "\"" + exePath + "\" show", RegistryValueKind.String);
                        }
                    }

                    using (RegistryKey hideKey = root.CreateSubKey(@"shell\hide"))
                    {
                        hideKey.SetValue("MUIVerb", "隐藏桌面图标（恢复自动隐藏）", RegistryValueKind.String);
                        using (RegistryKey commandKey = hideKey.CreateSubKey("command"))
                        {
                            commandKey.SetValue(null, "\"" + exePath + "\" hide", RegistryValueKind.String);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }
        }
    }

    internal static class Native
    {
        public const uint WM_COMMAND = 0x0111;
        public const uint SMTO_BLOCK = 0x0001;
        public const uint SMTO_ABORTIFHUNG = 0x0002;
        public const int SW_HIDE = 0;
        public const int SW_SHOW = 5;
        public const int SW_SHOWNA = 8;
        public const int GW_CHILD = 5;

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string lpszClass, string lpszWindow);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam,
            uint fuFlags, uint uTimeout, out IntPtr lpdwResult);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern uint RegisterWindowMessage(string lpString);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DestroyIcon(IntPtr hIcon);
    }

    /// <summary>
    /// Windows 原生桌面图标：SHELLDLL_DefView 收到 WM_COMMAND 0x7402 会在显示/隐藏之间切换，
    /// SysListView32 的可见性及 Advanced\HideIcons 注册表值随之变化。
    /// </summary>
    internal static class DesktopIcons
    {
        public static IntPtr FindDefView()
        {
            IntPtr progman = Native.FindWindow("Progman", null);
            if (progman != IntPtr.Zero)
            {
                IntPtr defView = Native.FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (defView != IntPtr.Zero) return defView;
            }

            // 壁纸类软件或部分系统版本会把 SHELLDLL_DefView 放到 WorkerW 下
            IntPtr found = IntPtr.Zero;
            Native.EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                IntPtr defView = Native.FindWindowEx(hWnd, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (defView != IntPtr.Zero)
                {
                    found = defView;
                    return false;
                }
                return true;
            }, IntPtr.Zero);
            return found;
        }

        public static IntPtr FindListView(IntPtr defView)
        {
            if (defView == IntPtr.Zero) return IntPtr.Zero;
            return Native.FindWindowEx(defView, IntPtr.Zero, "SysListView32", "FolderView");
        }

        public static bool SetVisible(bool visible)
        {
            for (int attempt = 0; attempt < 3; attempt++)
            {
                IntPtr defView = FindDefView();
                if (defView == IntPtr.Zero) return false;

                IntPtr listView = FindListView(defView);
                if (listView != IntPtr.Zero && Native.IsWindowVisible(listView) == visible)
                {
                    return true;
                }

                IntPtr result;
                Native.SendMessageTimeout(defView, Native.WM_COMMAND, new IntPtr(0x7402), IntPtr.Zero,
                    Native.SMTO_BLOCK | Native.SMTO_ABORTIFHUNG, 1500, out result);
                Thread.Sleep(45);

                defView = FindDefView();
                listView = FindListView(defView);
                if (listView != IntPtr.Zero && Native.IsWindowVisible(listView) == visible)
                {
                    return true;
                }
            }
            return false;
        }

        public static void EnsureHidden()
        {
            IntPtr defView = FindDefView();
            if (defView == IntPtr.Zero) return;
            IntPtr listView = FindListView(defView);
            if (listView != IntPtr.Zero && Native.IsWindowVisible(listView))
            {
                SetVisible(false);
            }
        }
    }

    internal static class StartupManager
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "AutoHideDesktopIcons";
        private const string TaskName = "AutoHideDesktopIcons";

        public static bool IsEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null) return false;
                    string value = key.GetValue(ValueName) as string;
                    return !string.IsNullOrEmpty(value);
                }
            }
            catch
            {
                return false;
            }
        }

        public static void SetEnabled(bool enabled)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key != null)
                    {
                        if (enabled)
                        {
                            key.SetValue(ValueName, "\"" + Application.ExecutablePath + "\"", RegistryValueKind.String);
                        }
                        else
                        {
                            key.DeleteValue(ValueName, false);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }

            // 登录时触发的计划任务（比 Run 项更早启动）；任务不存在时忽略，Run 项仍可保证开机自启
            RunSchtasks("/Change /TN \"" + TaskName + "\" " + (enabled ? "/ENABLE" : "/DISABLE"));
        }

        private static void RunSchtasks(string arguments)
        {
            try
            {
                ProcessStartInfo info = new ProcessStartInfo("schtasks.exe", arguments);
                info.UseShellExecute = false;
                info.CreateNoWindow = true;
                info.WindowStyle = ProcessWindowStyle.Hidden;
                using (Process process = Process.Start(info))
                {
                    if (process != null) process.WaitForExit(3000);
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }
        }
    }

    internal static class Log
    {
        private static readonly object Sync = new object();

        public static void Error(Exception ex)
        {
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "AutoHideDesktopIcons");
                Directory.CreateDirectory(dir);
                string message = "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + ex + "\r\n";
                lock (Sync)
                {
                    File.AppendAllText(Path.Combine(dir, "error.log"), message, Encoding.UTF8);
                }
            }
            catch
            {
            }
        }
    }

    internal static class IconFactory
    {
        public static Icon CreateEyeIcon(bool visible)
        {
            using (Bitmap bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);

                    using (GraphicsPath eye = new GraphicsPath())
                    {
                        eye.AddBezier(2.5f, 16f, 8.5f, 6f, 23.5f, 6f, 29.5f, 16f);
                        eye.AddBezier(29.5f, 16f, 23.5f, 26f, 8.5f, 26f, 2.5f, 16f);
                        eye.CloseFigure();

                        using (Pen halo = new Pen(Color.FromArgb(140, 0, 0, 0), 4.8f))
                        {
                            g.DrawPath(halo, eye);
                        }

                        Color outline = visible
                            ? Color.FromArgb(255, 245, 250, 255)
                            : Color.FromArgb(255, 190, 198, 210);
                        using (Pen pen = new Pen(outline, 2.4f))
                        {
                            g.DrawPath(pen, eye);
                        }

                        if (visible)
                        {
                            using (SolidBrush iris = new SolidBrush(Color.FromArgb(255, 96, 170, 255)))
                            {
                                g.FillEllipse(iris, 10.5f, 10.5f, 11f, 11f);
                            }
                            using (SolidBrush pupil = new SolidBrush(Color.FromArgb(255, 24, 46, 84)))
                            {
                                g.FillEllipse(pupil, 13.5f, 13.5f, 5f, 5f);
                            }
                            using (SolidBrush glint = new SolidBrush(Color.FromArgb(230, 255, 255, 255)))
                            {
                                g.FillEllipse(glint, 15f, 12.2f, 2.4f, 2.4f);
                            }
                        }
                        else
                        {
                            using (SolidBrush iris = new SolidBrush(Color.FromArgb(255, 110, 120, 136)))
                            {
                                g.FillEllipse(iris, 11.5f, 11.5f, 9f, 9f);
                            }
                            using (Pen slashHalo = new Pen(Color.FromArgb(170, 0, 0, 0), 5.6f))
                            {
                                slashHalo.StartCap = LineCap.Round;
                                slashHalo.EndCap = LineCap.Round;
                                g.DrawLine(slashHalo, 5f, 27f, 27f, 5f);
                            }
                            using (Pen slash = new Pen(Color.FromArgb(255, 255, 84, 84), 3.2f))
                            {
                                slash.StartCap = LineCap.Round;
                                slash.EndCap = LineCap.Round;
                                g.DrawLine(slash, 5f, 27f, 27f, 5f);
                            }
                        }
                    }
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (Icon temp = Icon.FromHandle(hIcon))
                    {
                        return (Icon)temp.Clone();
                    }
                }
                finally
                {
                    Native.DestroyIcon(hIcon);
                }
            }
        }
    }

    internal sealed class TrayForm : Form
    {
        private readonly NotifyIcon _tray;
        private readonly ContextMenuStrip _menu;
        private readonly ToolStripMenuItem _statusItem;
        private readonly ToolStripMenuItem _showItem;
        private readonly ToolStripMenuItem _hideItem;
        private readonly ToolStripMenuItem _startupItem;
        private readonly ToolStripMenuItem _exitItem;
        private readonly System.Windows.Forms.Timer _timer;
        private readonly System.Windows.Forms.Timer _startupTimer;
        private readonly System.Windows.Forms.Timer _taskbarRestoreTimer;
        private readonly uint _taskbarCreatedMessage;
        private readonly Icon _iconVisible;
        private readonly Icon _iconHidden;
        private bool _userPaused;
        private bool _exiting;

        public TrayForm(int initialCommand)
        {
            _taskbarCreatedMessage = Native.RegisterWindowMessage("TaskbarCreated");

            ShowInTaskbar = false;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(-30000, -30000);
            Size = new Size(1, 1);
            Text = Program.WindowTitle;

            _iconVisible = IconFactory.CreateEyeIcon(true);
            _iconHidden = IconFactory.CreateEyeIcon(false);

            _menu = new ContextMenuStrip();
            _statusItem = new ToolStripMenuItem("状态：自动隐藏中");
            _statusItem.Enabled = false;
            _showItem = new ToolStripMenuItem("显示桌面图标（取消隐藏）");
            _hideItem = new ToolStripMenuItem("隐藏桌面图标（恢复自动隐藏）");
            _startupItem = new ToolStripMenuItem("开机自动启动（登录时）");
            _startupItem.CheckOnClick = true;
            _exitItem = new ToolStripMenuItem("退出（恢复显示桌面图标）");

            _showItem.Click += delegate { UserShow(); };
            _hideItem.Click += delegate { UserHide(); };
            _startupItem.Click += StartupItemClick;
            _exitItem.Click += ExitItemClick;
            _menu.Opening += delegate { RefreshMenuState(); };

            _menu.Items.Add(_statusItem);
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(_showItem);
            _menu.Items.Add(_hideItem);
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(_startupItem);
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(_exitItem);

            _tray = new NotifyIcon();
            _tray.Icon = _iconHidden;
            _tray.Text = "桌面图标：自动隐藏已开启";
            _tray.ContextMenuStrip = _menu;
            _tray.DoubleClick += delegate
            {
                if (_userPaused) UserHide(); else UserShow();
            };

            if (Native.FindWindow("Shell_TrayWnd", null) != IntPtr.Zero)
            {
                _tray.Visible = true;
            }

            _startupTimer = new System.Windows.Forms.Timer();
            _startupTimer.Interval = 1500;
            _startupTimer.Tick += StartupTimerTick;
            _startupTimer.Start();

            _taskbarRestoreTimer = new System.Windows.Forms.Timer();
            _taskbarRestoreTimer.Interval = 800;
            _taskbarRestoreTimer.Tick += delegate
            {
                _taskbarRestoreTimer.Stop();
                ReAddTrayIcon();
            };

            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = 120;
            _timer.Tick += delegate { GuardTick(); };
            _timer.Start();

            UpdateTrayVisual();

            if (initialCommand == Program.WM_APP_SHOW || initialCommand == Program.WM_APP_TOGGLE)
            {
                UserShow();
            }
            else if (initialCommand == Program.WM_APP_HIDE)
            {
                UserHide();
            }
            else
            {
                GuardTick();
            }
        }

        protected override void SetVisibleCore(bool value)
        {
            if (!IsHandleCreated)
            {
                CreateHandle();
            }
            // 永不显示窗体，只保留消息循环来接收 TaskbarCreated 等广播消息
            base.SetVisibleCore(false);
        }

        protected override void WndProc(ref Message m)
        {
            if (_taskbarCreatedMessage != 0 && m.Msg == (int)_taskbarCreatedMessage)
            {
                // explorer 重启完成后需要重新添加托盘图标
                ReAddTrayIcon();
                _taskbarRestoreTimer.Stop();
                _taskbarRestoreTimer.Start();
            }
            else if (m.Msg == Program.WM_APP_SHOW)
            {
                UserShow();
            }
            else if (m.Msg == Program.WM_APP_HIDE)
            {
                UserHide();
            }
            else if (m.Msg == Program.WM_APP_TOGGLE)
            {
                if (_userPaused) UserHide(); else UserShow();
            }

            base.WndProc(ref m);
        }

        private void StartupTimerTick(object sender, EventArgs e)
        {
            if (!_tray.Visible && Native.FindWindow("Shell_TrayWnd", null) != IntPtr.Zero)
            {
                _tray.Visible = true;
                UpdateTrayVisual();
            }
            if (_tray.Visible)
            {
                _startupTimer.Stop();
                ShowFirstRunBalloon();
            }
        }

        private void ReAddTrayIcon()
        {
            try
            {
                _tray.Visible = false;
                _tray.Visible = true;
                UpdateTrayVisual();
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }
        }

        private void GuardTick()
        {
            if (_userPaused || _exiting) return;
            try
            {
                // 只守护 Windows 原生桌面图标；DeskBox 的图标/格子完全不碰
                DesktopIcons.EnsureHidden();
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }
        }

        private void UserShow()
        {
            _userPaused = true;
            try
            {
                DesktopIcons.SetVisible(true);
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }
            UpdateTrayVisual();
        }

        private void UserHide()
        {
            _userPaused = false;
            try
            {
                DesktopIcons.SetVisible(false);
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }
            UpdateTrayVisual();
        }

        private void UpdateTrayVisual()
        {
            if (_userPaused)
            {
                _tray.Icon = _iconVisible;
                _tray.Text = "桌面图标：已取消隐藏（自动隐藏已暂停）";
                _statusItem.Text = "状态：已取消隐藏（自动隐藏已暂停）";
                _showItem.Enabled = false;
                _hideItem.Enabled = true;
            }
            else
            {
                _tray.Icon = _iconHidden;
                _tray.Text = "桌面图标：自动隐藏已开启";
                _statusItem.Text = "状态：自动隐藏中";
                _showItem.Enabled = true;
                _hideItem.Enabled = false;
            }
        }

        private void RefreshMenuState()
        {
            try
            {
                _startupItem.Checked = StartupManager.IsEnabled();
            }
            catch
            {
            }
            UpdateTrayVisual();
        }

        private void StartupItemClick(object sender, EventArgs e)
        {
            try
            {
                StartupManager.SetEnabled(_startupItem.Checked);
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }
        }

        private void ExitItemClick(object sender, EventArgs e)
        {
            _exiting = true;
            _userPaused = true;
            _timer.Stop();
            _startupTimer.Stop();
            _taskbarRestoreTimer.Stop();

            try
            {
                DesktopIcons.SetVisible(true);
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }

            try
            {
                _tray.Visible = false;
                _tray.Dispose();
            }
            catch
            {
            }
            Close();
        }

        private void ShowFirstRunBalloon()
        {
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "AutoHideDesktopIcons");
                Directory.CreateDirectory(dir);
                string flagPath = Path.Combine(dir, "balloon.flag");
                if (File.Exists(flagPath)) return;
                File.WriteAllText(flagPath, DateTime.Now.ToString("s"));
                _tray.ShowBalloonTip(5000, "桌面图标已自动隐藏",
                    "需要显示时，请在任务栏托盘中右键本图标（新图标可能在 ^ 里）取消隐藏。", ToolTipIcon.Info);
            }
            catch
            {
            }
        }
    }
}
