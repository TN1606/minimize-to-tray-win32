using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MinimizeToTrayApp
{
    internal static class Program
    {
        private static System.Threading.Mutex _singleInstanceMutex;

        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool createdNew;
            _singleInstanceMutex = new System.Threading.Mutex(true, "MinimizeToTray_SingleInstance_AppGuid", out createdNew);
            if (!createdNew)
            {
                MessageBox.Show(
                    "MinimizeToTray đang chạy ở khay hệ thống (System Tray) rồi!\nHãy kiểm tra góc dưới bên phải thanh tác vụ.",
                    "MinimizeToTray",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            Application.Run(new TrayApplicationContext());
            GC.KeepAlive(_singleInstanceMutex);
        }
    }

    public class HiddenWindowInfo
    {
        public IntPtr Hwnd { get; set; }
        public string Title { get; set; }
        public string ProcessName { get; set; }
        public Icon Icon { get; set; }
        public DateTime HideTime { get; set; }
    }

    public class TrayApplicationContext : ApplicationContext
    {
        // Win32 Constants
        private const int WM_HOTKEY = 0x0312;
        private const int SW_HIDE = 0;
        private const int SW_SHOW = 5;
        private const int SW_RESTORE = 9;

        private const uint MOD_ALT = 0x0001;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_SHIFT = 0x0004;
        private const uint MOD_WIN = 0x0008;
        private const uint MOD_NOREPEAT = 0x4000;

        private const uint WM_GETICON = 0x007F;
        private const int ICON_SMALL = 0;
        private const int ICON_BIG = 1;
        private const int ICON_SMALL2 = 2;
        private const int GCLP_HICON = -14;
        private const int GCLP_HICONSM = -34;

        // Hotkey IDs
        private const int HOTKEY_ID_HIDE1 = 9001;
        private const int HOTKEY_ID_HIDE2 = 9002;
        private const int HOTKEY_ID_RESTORE_LAST1 = 9003;
        private const int HOTKEY_ID_RESTORE_LAST2 = 9004;
        private const int HOTKEY_ID_RESTORE_ALL = 9005;

        // Win32 APIs
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern IntPtr GetDesktopWindow();

        [DllImport("user32.dll")]
        private static extern IntPtr GetShellWindow();

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool BringWindowToTop(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", EntryPoint = "GetClassLongPtr", SetLastError = true)]
        private static extern IntPtr GetClassLongPtr64(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "GetClassLong", SetLastError = true)]
        private static extern uint GetClassLong32(IntPtr hWnd, int nIndex);

        private static IntPtr GetClassLongPtrSafe(IntPtr hWnd, int nIndex)
        {
            if (IntPtr.Size == 8)
                return GetClassLongPtr64(hWnd, nIndex);
            return new IntPtr(GetClassLong32(hWnd, nIndex));
        }

        // Fields
        private readonly NotifyIcon _notifyIcon;
        private readonly ContextMenuStrip _contextMenu;
        private readonly MessageWindow _msgWindow;
        private readonly List<HiddenWindowInfo> _hiddenWindows = new List<HiddenWindowInfo>();
        private readonly System.Windows.Forms.Timer _cleanTimer;
        private Icon _defaultAppIcon;

        // Config settings
        private string _iniFilePath;
        private string _hotkeyHideStr = "Ctrl+Alt+Down";
        private string _hotkeyHideAltStr = "Win+Alt+Z";
        private string _hotkeyRestoreLastStr = "Ctrl+Alt+Up";
        private string _hotkeyRestoreLastAltStr = "Win+Alt+X";
        private string _hotkeyRestoreAllStr = "Ctrl+Alt+A";
        private bool _showNotification = true;

        public TrayApplicationContext()
        {
            _iniFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.ini");
            LoadConfig();

            _defaultAppIcon = CreateAppIcon();

            _contextMenu = new ContextMenuStrip();
            _contextMenu.ShowImageMargin = true;
            _contextMenu.Opening += ContextMenu_Opening;

            _notifyIcon = new NotifyIcon
            {
                Icon = _defaultAppIcon,
                ContextMenuStrip = _contextMenu,
                Text = "MinimizeToTray - Đang chạy",
                Visible = true
            };

            _notifyIcon.MouseClick += NotifyIcon_MouseClick;
            _notifyIcon.DoubleClick += NotifyIcon_DoubleClick;

            _msgWindow = new MessageWindow(this);

            RegisterAllHotkeys();

            // Periodic cleanup timer for windows closed externally
            _cleanTimer = new System.Windows.Forms.Timer();
            _cleanTimer.Interval = 2500;
            _cleanTimer.Tick += CleanTimer_Tick;
            _cleanTimer.Start();

            // Handle app exit to safely restore all windows
            Application.ApplicationExit += OnApplicationExit;
            SystemEvents.SessionEnding += OnSessionEnding;

            UpdateTrayState();

            if (_showNotification)
            {
                _notifyIcon.ShowBalloonTip(
                    3000,
                    "MinimizeToTray đã sẵn sàng!",
                    string.Format("Nhấn [{0}] để ẩn cửa sổ đang chọn xuống khay.\nNhấn [{1}] để hiện lại.", _hotkeyHideStr, _hotkeyRestoreLastStr),
                    ToolTipIcon.Info);
            }
        }

        private void CleanTimer_Tick(object sender, EventArgs e)
        {
            bool removed = false;
            for (int i = _hiddenWindows.Count - 1; i >= 0; i--)
            {
                if (!IsWindow(_hiddenWindows[i].Hwnd))
                {
                    _hiddenWindows.RemoveAt(i);
                    removed = true;
                }
            }
            if (removed)
            {
                UpdateTrayState();
            }
        }

        private void NotifyIcon_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                RestoreLastWindow();
            }
        }

        private void NotifyIcon_DoubleClick(object sender, EventArgs e)
        {
            RestoreAll();
        }

        private void ContextMenu_Opening(object sender, System.ComponentModel.CancelEventArgs e)
        {
            BuildContextMenu();
        }

        private void BuildContextMenu()
        {
            _contextMenu.Items.Clear();

            // Title Header
            ToolStripMenuItem headerItem = new ToolStripMenuItem("MinimizeToTray v1.0");
            headerItem.Font = new Font(_contextMenu.Font, FontStyle.Bold);
            headerItem.Enabled = false;
            _contextMenu.Items.Add(headerItem);

            _contextMenu.Items.Add(new ToolStripSeparator());

            // Section: Hidden Windows List
            if (_hiddenWindows.Count == 0)
            {
                ToolStripMenuItem emptyItem = new ToolStripMenuItem("(Không có cửa sổ nào đang ẩn)");
                emptyItem.Enabled = false;
                _contextMenu.Items.Add(emptyItem);
            }
            else
            {
                ToolStripMenuItem countItem = new ToolStripMenuItem(string.Format("Cửa sổ đang ẩn ({0}):", _hiddenWindows.Count));
                countItem.Font = new Font(_contextMenu.Font, FontStyle.Italic);
                countItem.Enabled = false;
                _contextMenu.Items.Add(countItem);

                for (int i = _hiddenWindows.Count - 1; i >= 0; i--)
                {
                    HiddenWindowInfo item = _hiddenWindows[i];
                    string displayTitle = item.Title;
                    if (displayTitle.Length > 35)
                    {
                        displayTitle = displayTitle.Substring(0, 32) + "...";
                    }

                    ToolStripMenuItem winItem = new ToolStripMenuItem(displayTitle);
                    winItem.Tag = item;
                    winItem.ToolTipText = string.Format("Nhấp để khôi phục: {0}\nTiến trình: {1}\nẨn lúc: {2:HH:mm:ss}",
                        item.Title, item.ProcessName, item.HideTime);

                    if (item.Icon != null)
                    {
                        winItem.Image = item.Icon.ToBitmap();
                    }

                    winItem.Click += (s, ev) =>
                    {
                        ToolStripMenuItem clicked = s as ToolStripMenuItem;
                        if (clicked != null && clicked.Tag is HiddenWindowInfo)
                        {
                            RestoreSpecificWindow((HiddenWindowInfo)clicked.Tag);
                        }
                    };

                    _contextMenu.Items.Add(winItem);
                }
            }

            _contextMenu.Items.Add(new ToolStripSeparator());

            // Actions
            ToolStripMenuItem restoreLastItem = new ToolStripMenuItem(string.Format("Hiện cửa sổ gần nhất [{0}]", _hotkeyRestoreLastStr));
            restoreLastItem.Enabled = (_hiddenWindows.Count > 0);
            restoreLastItem.Click += (s, ev) => RestoreLastWindow();
            _contextMenu.Items.Add(restoreLastItem);

            ToolStripMenuItem restoreAllItem = new ToolStripMenuItem(string.Format("Hiện tất cả cửa sổ [{0}]", _hotkeyRestoreAllStr));
            restoreAllItem.Enabled = (_hiddenWindows.Count > 0);
            restoreAllItem.Click += (s, ev) => RestoreAll();
            _contextMenu.Items.Add(restoreAllItem);

            _contextMenu.Items.Add(new ToolStripSeparator());

            // Options
            ToolStripMenuItem notifyToggle = new ToolStripMenuItem("Hiển thị thông báo khi ẩn");
            notifyToggle.Checked = _showNotification;
            notifyToggle.Click += (s, ev) =>
            {
                _showNotification = !_showNotification;
                SaveConfig();
            };
            _contextMenu.Items.Add(notifyToggle);

            ToolStripMenuItem autostartItem = new ToolStripMenuItem("Khởi động cùng Windows");
            autostartItem.Checked = IsAutoStartEnabled();
            autostartItem.Click += (s, ev) =>
            {
                SetAutoStart(!autostartItem.Checked);
            };
            _contextMenu.Items.Add(autostartItem);

            ToolStripMenuItem helpItem = new ToolStripMenuItem("Hướng dẫn & Phím tắt...");
            helpItem.Click += (s, ev) => ShowHelpDialog();
            _contextMenu.Items.Add(helpItem);

            _contextMenu.Items.Add(new ToolStripSeparator());

            // Exit
            ToolStripMenuItem exitItem = new ToolStripMenuItem("Thoát (Khôi phục hết cửa sổ)");
            exitItem.Click += (s, ev) => ExitApp();
            _contextMenu.Items.Add(exitItem);
        }

        public void HandleHotkey(int hotkeyId)
        {
            switch (hotkeyId)
            {
                case HOTKEY_ID_HIDE1:
                case HOTKEY_ID_HIDE2:
                    HideActiveWindow();
                    break;
                case HOTKEY_ID_RESTORE_LAST1:
                case HOTKEY_ID_RESTORE_LAST2:
                    RestoreLastWindow();
                    break;
                case HOTKEY_ID_RESTORE_ALL:
                    RestoreAll();
                    break;
            }
        }

        private void HideActiveWindow()
        {
            IntPtr hWnd = GetForegroundWindow();
            if (hWnd == IntPtr.Zero)
                return;

            // Don't hide desktop, taskbar or our own message window
            if (hWnd == GetDesktopWindow() || hWnd == GetShellWindow() || hWnd == _msgWindow.Handle)
                return;

            StringBuilder className = new StringBuilder(256);
            GetClassName(hWnd, className, className.Capacity);
            string cls = className.ToString();
            if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd")
                return;

            // Check if already in hidden list
            for (int i = 0; i < _hiddenWindows.Count; i++)
            {
                if (_hiddenWindows[i].Hwnd == hWnd)
                    return;
            }

            // Get Title
            int len = GetWindowTextLength(hWnd);
            StringBuilder sb = new StringBuilder(len + 2);
            GetWindowText(hWnd, sb, sb.Capacity);
            string title = sb.ToString().Trim();

            // Get Process Name
            uint pid;
            GetWindowThreadProcessId(hWnd, out pid);
            string procName = "Ứng dụng";
            string exePath = null;
            try
            {
                Process proc = Process.GetProcessById((int)pid);
                procName = proc.ProcessName;
                try
                {
                    exePath = proc.MainModule.FileName;
                }
                catch { }
            }
            catch { }

            if (string.IsNullOrEmpty(title))
            {
                title = procName;
            }

            // Extract Icon
            Icon winIcon = ExtractWindowIcon(hWnd, exePath);

            // Hide the window
            ShowWindow(hWnd, SW_HIDE);

            HiddenWindowInfo info = new HiddenWindowInfo
            {
                Hwnd = hWnd,
                Title = title,
                ProcessName = procName,
                Icon = winIcon,
                HideTime = DateTime.Now
            };

            _hiddenWindows.Add(info);
            UpdateTrayState();

            if (_showNotification)
            {
                string shortTitle = title.Length > 40 ? title.Substring(0, 37) + "..." : title;
                _notifyIcon.ShowBalloonTip(
                    2000,
                    "Đã thu nhỏ xuống khay",
                    string.Format("\"{0}\"\nBấm [{1}] hoặc click vào icon khay để hiện lại.", shortTitle, _hotkeyRestoreLastStr),
                    ToolTipIcon.Info);
            }
        }

        public void RestoreLastWindow()
        {
            if (_hiddenWindows.Count == 0)
                return;

            HiddenWindowInfo last = _hiddenWindows[_hiddenWindows.Count - 1];
            _hiddenWindows.RemoveAt(_hiddenWindows.Count - 1);
            RestoreWindowInternal(last);
            UpdateTrayState();
        }

        public void RestoreSpecificWindow(HiddenWindowInfo info)
        {
            _hiddenWindows.Remove(info);
            RestoreWindowInternal(info);
            UpdateTrayState();
        }

        public void RestoreAll()
        {
            if (_hiddenWindows.Count == 0)
                return;

            for (int i = _hiddenWindows.Count - 1; i >= 0; i--)
            {
                RestoreWindowInternal(_hiddenWindows[i]);
            }
            _hiddenWindows.Clear();
            UpdateTrayState();
        }

        private void RestoreWindowInternal(HiddenWindowInfo info)
        {
            if (IsWindow(info.Hwnd))
            {
                ShowWindow(info.Hwnd, SW_SHOW);
                ShowWindow(info.Hwnd, SW_RESTORE);
                BringWindowToTop(info.Hwnd);
                SetForegroundWindow(info.Hwnd);
            }
        }

        private void UpdateTrayState()
        {
            if (_hiddenWindows.Count == 0)
            {
                _notifyIcon.Text = string.Format("MinimizeToTray: Không có cửa sổ ẩn\n({0}: Ẩn)", _hotkeyHideStr);
            }
            else
            {
                string text = string.Format("MinimizeToTray: {0} cửa sổ đang ẩn\n(Click: Hiện lại | {1})",
                    _hiddenWindows.Count, _hotkeyRestoreLastStr);
                if (text.Length > 63)
                    text = text.Substring(0, 60) + "...";
                _notifyIcon.Text = text;
            }
        }

        private Icon ExtractWindowIcon(IntPtr hWnd, string exePath)
        {
            try
            {
                IntPtr hIcon = SendMessage(hWnd, WM_GETICON, (IntPtr)ICON_SMALL, IntPtr.Zero);
                if (hIcon == IntPtr.Zero)
                    hIcon = SendMessage(hWnd, WM_GETICON, (IntPtr)ICON_BIG, IntPtr.Zero);
                if (hIcon == IntPtr.Zero)
                    hIcon = SendMessage(hWnd, WM_GETICON, (IntPtr)ICON_SMALL2, IntPtr.Zero);
                if (hIcon == IntPtr.Zero)
                    hIcon = GetClassLongPtrSafe(hWnd, GCLP_HICONSM);
                if (hIcon == IntPtr.Zero)
                    hIcon = GetClassLongPtrSafe(hWnd, GCLP_HICON);

                if (hIcon != IntPtr.Zero)
                {
                    return (Icon)Icon.FromHandle(hIcon).Clone();
                }

                if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
                {
                    Icon fileIcon = Icon.ExtractAssociatedIcon(exePath);
                    if (fileIcon != null)
                        return fileIcon;
                }
            }
            catch { }

            return _defaultAppIcon;
        }

        private void ShowHelpDialog()
        {
            string msg = string.Format(
                "=== MINIMIZETOTRAY v1.0 ===\n" +
                "Công cụ thu nhỏ cửa sổ xuống khay hệ thống (System Tray)\n\n" +
                "PHÍM TẮT MẶC ĐỊNH:\n" +
                " • Ẩn cửa sổ đang mở: [{0}] hoặc [{1}]\n" +
                " • Hiện lại cửa sổ vừa ẩn: [{2}] hoặc [{3}]\n" +
                " • Hiện tất cả cửa sổ đã ẩn: [{4}]\n\n" +
                "THAO TÁC CHUỘT TRÊN ICON KHAY:\n" +
                " • Click chuột trái: Hiện ngay cửa sổ gần nhất vừa ẩn.\n" +
                " • Double click: Hiện lại toàn bộ tất cả cửa sổ.\n" +
                " • Click chuột phải: Mở danh sách cửa sổ để chọn khôi phục riêng từng cửa sổ.\n\n" +
                "TÙY CHỈNH:\n" +
                " • Bạn có thể chỉnh lại phím tắt trong file 'config.ini' cùng thư mục.\n" +
                " • Bật/tắt thông báo hoặc Khởi động cùng Windows trực tiếp từ menu chuột phải.\n\n" +
                "LƯU Ý AN TOÀN:\n" +
                " • Khi thoát ứng dụng, tất cả cửa sổ đang ẩn sẽ tự động được khôi phục nguyên vẹn.",
                _hotkeyHideStr, _hotkeyHideAltStr,
                _hotkeyRestoreLastStr, _hotkeyRestoreLastAltStr,
                _hotkeyRestoreAllStr);

            MessageBox.Show(msg, "Hướng dẫn & Phím tắt - MinimizeToTray", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void RegisterAllHotkeys()
        {
            RegisterSingleHotkey(_hotkeyHideStr, HOTKEY_ID_HIDE1);
            RegisterSingleHotkey(_hotkeyHideAltStr, HOTKEY_ID_HIDE2);
            RegisterSingleHotkey(_hotkeyRestoreLastStr, HOTKEY_ID_RESTORE_LAST1);
            RegisterSingleHotkey(_hotkeyRestoreLastAltStr, HOTKEY_ID_RESTORE_LAST2);
            RegisterSingleHotkey(_hotkeyRestoreAllStr, HOTKEY_ID_RESTORE_ALL);
        }

        private void UnregisterAllHotkeys()
        {
            UnregisterHotKey(_msgWindow.Handle, HOTKEY_ID_HIDE1);
            UnregisterHotKey(_msgWindow.Handle, HOTKEY_ID_HIDE2);
            UnregisterHotKey(_msgWindow.Handle, HOTKEY_ID_RESTORE_LAST1);
            UnregisterHotKey(_msgWindow.Handle, HOTKEY_ID_RESTORE_LAST2);
            UnregisterHotKey(_msgWindow.Handle, HOTKEY_ID_RESTORE_ALL);
        }

        private bool RegisterSingleHotkey(string hotkeyStr, int id)
        {
            if (string.IsNullOrEmpty(hotkeyStr))
                return false;

            uint modifiers;
            Keys key;
            if (ParseHotkeyString(hotkeyStr, out modifiers, out key))
            {
                return RegisterHotKey(_msgWindow.Handle, id, modifiers | MOD_NOREPEAT, (uint)key);
            }
            return false;
        }

        private bool ParseHotkeyString(string str, out uint modifiers, out Keys key)
        {
            modifiers = 0;
            key = Keys.None;

            string[] parts = str.Split(new char[] { '+', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
                return false;

            for (int i = 0; i < parts.Length; i++)
            {
                string p = parts[i].Trim().ToUpperInvariant();
                if (p == "CTRL" || p == "CONTROL")
                    modifiers |= MOD_CONTROL;
                else if (p == "ALT")
                    modifiers |= MOD_ALT;
                else if (p == "SHIFT")
                    modifiers |= MOD_SHIFT;
                else if (p == "WIN" || p == "WINDOWS")
                    modifiers |= MOD_WIN;
                else
                {
                    try
                    {
                        key = (Keys)Enum.Parse(typeof(Keys), p, true);
                    }
                    catch
                    {
                        if (p == "DOWN") key = Keys.Down;
                        else if (p == "UP") key = Keys.Up;
                        else if (p == "LEFT") key = Keys.Left;
                        else if (p == "RIGHT") key = Keys.Right;
                        else if (p == "ESC") key = Keys.Escape;
                    }
                }
            }

            return (key != Keys.None);
        }

        private void LoadConfig()
        {
            try
            {
                if (File.Exists(_iniFilePath))
                {
                    string[] lines = File.ReadAllLines(_iniFilePath);
                    foreach (string line in lines)
                    {
                        string trimmed = line.Trim();
                        if (trimmed.StartsWith("#") || trimmed.StartsWith(";") || !trimmed.Contains("="))
                            continue;

                        int eqIdx = trimmed.IndexOf('=');
                        string k = trimmed.Substring(0, eqIdx).Trim().ToLowerInvariant();
                        string v = trimmed.Substring(eqIdx + 1).Trim();

                        if (k == "hidehotkey" && !string.IsNullOrEmpty(v)) _hotkeyHideStr = v;
                        else if (k == "hidehotkeyalt") _hotkeyHideAltStr = v;
                        else if (k == "restorelasthotkey" && !string.IsNullOrEmpty(v)) _hotkeyRestoreLastStr = v;
                        else if (k == "restorelasthotkeyalt") _hotkeyRestoreLastAltStr = v;
                        else if (k == "restoreallhotkey" && !string.IsNullOrEmpty(v)) _hotkeyRestoreAllStr = v;
                        else if (k == "shownotification") _showNotification = (v.ToLowerInvariant() == "true");
                    }
                }
                else
                {
                    SaveConfig();
                }
            }
            catch { }
        }

        private void SaveConfig()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("; MinimizeToTray Configuration");
                sb.AppendLine("[Hotkeys]");
                sb.AppendLine("; Phím bổ trợ: Ctrl, Alt, Shift, Win");
                sb.AppendLine("; Phím ký tự: Down, Up, Left, Right, Z, X, A, H, F11, F12, Escape...");
                sb.AppendLine(string.Format("HideHotkey={0}", _hotkeyHideStr));
                sb.AppendLine(string.Format("HideHotkeyAlt={0}", _hotkeyHideAltStr));
                sb.AppendLine(string.Format("RestoreLastHotkey={0}", _hotkeyRestoreLastStr));
                sb.AppendLine(string.Format("RestoreLastHotkeyAlt={0}", _hotkeyRestoreLastAltStr));
                sb.AppendLine(string.Format("RestoreAllHotkey={0}", _hotkeyRestoreAllStr));
                sb.AppendLine();
                sb.AppendLine("[Settings]");
                sb.AppendLine(string.Format("ShowNotification={0}", _showNotification.ToString().ToLowerInvariant()));

                File.WriteAllText(_iniFilePath, sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }

        private bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey rk = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    if (rk != null)
                    {
                        object val = rk.GetValue("MinimizeToTray");
                        return val != null;
                    }
                }
            }
            catch { }
            return false;
        }

        private void SetAutoStart(bool enable)
        {
            try
            {
                using (RegistryKey rk = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (rk != null)
                    {
                        if (enable)
                        {
                            rk.SetValue("MinimizeToTray", "\"" + Application.ExecutablePath + "\"");
                        }
                        else
                        {
                            rk.DeleteValue("MinimizeToTray", false);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không thể đổi thiết lập tự khởi động: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExitApp()
        {
            RestoreAll();
            UnregisterAllHotkeys();
            _cleanTimer.Stop();
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            ExitThread();
        }

        private void OnApplicationExit(object sender, EventArgs e)
        {
            RestoreAll();
            UnregisterAllHotkeys();
        }

        private void OnSessionEnding(object sender, SessionEndingEventArgs e)
        {
            RestoreAll();
        }

        private Icon CreateAppIcon()
        {
            int size = 32;
            using (Bitmap bmp = new Bitmap(size, size))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);

                    using (GraphicsPath path = new GraphicsPath())
                    {
                        int r = 6;
                        Rectangle rect = new Rectangle(1, 1, size - 2, size - 2);
                        path.AddArc(rect.X, rect.Y, r, r, 180, 90);
                        path.AddArc(rect.Right - r, rect.Y, r, r, 270, 90);
                        path.AddArc(rect.Right - r, rect.Bottom - r, r, r, 0, 90);
                        path.AddArc(rect.X, rect.Bottom - r, r, r, 90, 90);
                        path.CloseFigure();

                        using (LinearGradientBrush brush = new LinearGradientBrush(rect, Color.FromArgb(30, 144, 255), Color.FromArgb(0, 80, 180), 45f))
                        {
                            g.FillPath(brush, path);
                        }
                        using (Pen pen = new Pen(Color.FromArgb(180, 220, 255), 1.5f))
                        {
                            g.DrawPath(pen, path);
                        }
                    }

                    // Window title bar
                    using (Brush barBrush = new SolidBrush(Color.FromArgb(120, 255, 255, 255)))
                    {
                        g.FillRectangle(barBrush, 5, 5, size - 10, 4);
                    }

                    // Arrow pointing down to tray
                    using (Pen arrowPen = new Pen(Color.White, 2.5f))
                    {
                        arrowPen.StartCap = LineCap.Round;
                        arrowPen.EndCap = LineCap.Round;
                        g.DrawLine(arrowPen, size / 2, 11, size / 2, 20);
                        g.DrawLine(arrowPen, size / 2 - 4, 16, size / 2, 20);
                        g.DrawLine(arrowPen, size / 2 + 4, 16, size / 2, 20);
                    }

                    // Tray base line
                    using (Pen trayPen = new Pen(Color.FromArgb(240, 240, 240), 2.5f))
                    {
                        trayPen.StartCap = LineCap.Round;
                        trayPen.EndCap = LineCap.Round;
                        g.DrawLine(trayPen, 7, 25, size - 7, 25);
                    }
                }

                IntPtr hIcon = bmp.GetHicon();
                return (Icon)Icon.FromHandle(hIcon).Clone();
            }
        }

        // Hidden Native Message Window to receive WM_HOTKEY
        private class MessageWindow : Form
        {
            private readonly TrayApplicationContext _context;

            public MessageWindow(TrayApplicationContext context)
            {
                _context = context;
                // Make completely invisible and never show in alt-tab or taskbar
                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                WindowState = FormWindowState.Minimized;
                Size = new Size(0, 0);
                IntPtr h = Handle; // Force window creation
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == WM_HOTKEY)
                {
                    _context.HandleHotkey(m.WParam.ToInt32());
                }
                base.WndProc(ref m);
            }
        }
    }
}
