using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.ServiceProcess;
using System.Text;
using System.Windows.Forms;

namespace HZHouse
{
    // IMsRdpExtendedSettings (mstscax.dll typelib): used for the documented
    // "ConnectToChildSession" property (Windows 8+ child session feature).
    [ComImport, Guid("302D8188-0052-4807-806A-362B628F9AC5"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMsRdpExtendedSettings
    {
        void put_Property([MarshalAs(UnmanagedType.BStr)] string name, ref object value);
        void get_Property([MarshalAs(UnmanagedType.BStr)] string name, out object value);
    }

    // IMsRdpClientNonScriptable5: only AllowPromptingForCredentials is used; placeholders keep
    // the mstscax typelib vtable positions (slots after IUnknown's three entries).
    [ComImport, Guid("4F6996D5-D7B1-412C-B0FF-063718566907"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMsRdpClientNonScriptable5
    {
        void _00(); void _01(); void _02(); void _03(); void _04(); void _05(); void _06(); void _07(); void _08(); void _09();
        void _10(); void _11(); void _12(); void _13(); void _14(); void _15(); void _16(); void _17(); void _18(); void _19();
        void _20(); void _21(); void _22(); void _23(); void _24(); void _25(); void _26(); void _27(); void _28(); void _29();
        void _30(); void _31(); void _32(); void _33(); void _34(); void _35(); void _36(); void _37(); void _38(); void _39();
        void _40(); void _41(); void _42(); void _43(); void _44(); void _45(); void _46(); void _47(); void _48(); void _49();
        void _50(); void _51(); void _52(); void _53(); void _54(); void _55(); void _56(); void _57(); void _58(); void _59();
        void put_AllowPromptingForCredentials([MarshalAs(UnmanagedType.VariantBool)] bool value);
        void get_AllowPromptingForCredentials([MarshalAs(UnmanagedType.VariantBool)] out bool value);
    }

    // IMsTscAxEvents: OnDisconnected gives the RDP reason when a sign-in is refused.
    [ComImport, Guid("336D5562-EFA8-482E-8CB3-C5C0FC7A7DB6"), InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
    public interface IRdpClientEvents
    {
        [DispId(4)] void OnDisconnected(int reason);
    }

    [ComVisible(true), ClassInterface(ClassInterfaceType.None)]
    public sealed class RdpDisconnectSink : IRdpClientEvents
    {
        private readonly Action<int> _handler;
        public RdpDisconnectSink(Action<int> handler) { _handler = handler; }
        public void OnDisconnected(int reason) { if (_handler != null) _handler(reason); }
    }

    // Microsoft RDP Client Control (MsRdpClient9NotSafeForScripting)
    public class RdpBox : AxHost
    {
        public RdpBox() : base("8B918B82-7985-4C24-89DF-C33AD2BBFBCD") { }
        public object Ocx { get { return GetOcx(); } }
    }

    internal static class Native
    {
        [DllImport("user32.dll")] public static extern void DisableProcessWindowsGhosting();
        [DllImport("wtsapi32.dll", SetLastError = true, CallingConvention = CallingConvention.Cdecl)]
        public static extern bool WTSEnableChildSessions(bool enable);
        [DllImport("wtsapi32.dll", SetLastError = true, CallingConvention = CallingConvention.Cdecl)]
        public static extern bool WTSIsChildSessionsEnabled(out bool enabled);
        [DllImport("wtsapi32.dll", SetLastError = true, CallingConvention = CallingConvention.Cdecl)]
        public static extern bool WTSGetChildSessionId(out uint sessionId);
        [DllImport("wtsapi32.dll", SetLastError = true)]
        public static extern bool WTSLogoffSession(IntPtr server, uint sessionId, bool wait);
        [StructLayout(LayoutKind.Sequential)]
        public struct WTS_SESSION_INFO
        {
            public int SessionId;
            [MarshalAs(UnmanagedType.LPWStr)] public string pWinStationName;
            public int State;
        }
        [DllImport("wtsapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern bool WTSEnumerateSessionsW(IntPtr server, int reserved, int version, out IntPtr ppSessionInfo, out int count);
        [DllImport("wtsapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern bool WTSQuerySessionInformationW(IntPtr server, uint sessionId, int infoClass, out IntPtr ppBuffer, out uint bytes);
        [DllImport("wtsapi32.dll")]
        public static extern void WTSFreeMemory(IntPtr p);
        [DllImport("user32.dll")]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll")]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll")]
        public static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);
        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]
        public static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left; public int Top; public int Right; public int Bottom; }
        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int X; public int Y; }
        [DllImport("user32.dll")]
        public static extern bool GetCursorPos(out POINT pt);
        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool ClipCursor(ref RECT rect);
        [DllImport("user32.dll", SetLastError = true, EntryPoint = "ClipCursor")]
        public static extern bool ClipCursorNull(IntPtr rect);
        [DllImport("user32.dll")]
        public static extern bool GetClipCursor(out RECT rect);
        [DllImport("user32.dll")]
        public static extern IntPtr GetCapture();
        [DllImport("user32.dll")]
        public static extern IntPtr GetFocus();
        [DllImport("user32.dll")]
        public static extern IntPtr SetFocus(IntPtr hWnd);
        [DllImport("user32.dll")]
        public static extern bool EnableWindow(IntPtr hWnd, bool enable);
        [DllImport("user32.dll")]
        public static extern bool IsWindowEnabled(IntPtr hWnd);
        [DllImport("user32.dll")]
        public static extern bool IsWindow(IntPtr hWnd);
        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")]
        public static extern bool IsChild(IntPtr hWndParent, IntPtr hWnd);
        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")]
        public static extern bool SwitchToThisWindow(IntPtr hWnd, bool altTab);
        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
        [DllImport("user32.dll")]
        public static extern bool EnumChildWindows(IntPtr parent, EnumWindowsProc callback, IntPtr lParam);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder sb, int maxCount);
        // 低层键盘钩子：RDP ActiveX 拿到焦点后会装自己的低层键盘钩子并吞掉全局热键；
        // 本程序在它之后安装自己的钩子（低层钩子后安装的先被调用）来保证 Alt+Shift+V 等热键在子会话聚焦时仍可用。
        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);
        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);
        public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
        public const int WH_KEYBOARD_LL = 13;
        public const int WH_MOUSE_LL = 14;
        [DllImport("user32.dll")]
        public static extern bool SetCursorPos(int X, int Y);
        [DllImport("user32.dll")]
        public static extern int GetSystemMetrics(int nIndex);
        [StructLayout(LayoutKind.Sequential)]
        public struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }
        [StructLayout(LayoutKind.Sequential)]
        public struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }
        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);
        [DllImport("user32.dll")]
        public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
        public static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
        public static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);
        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);
        public const int GWL_EXSTYLE = -20;
        public const long WS_EX_NOACTIVATE = 0x08000000L;
    }

    internal sealed class ChildForm : Form
    {
        private const string Account = "";
        private readonly Color _bg = Color.FromArgb(11, 19, 35);
        private readonly Color _bar = Color.FromArgb(18, 29, 52);
        private readonly Color _text = Color.FromArgb(232, 241, 255);
        private readonly Color _muted = Color.FromArgb(145, 165, 200);
        private readonly Color _accent = Color.FromArgb(43, 123, 255);

        private Panel _viewer;
        private Label _placeholder;
        private Label _status;
        private ControlCenterButton _ccBtn;
        private HomeForm _home;
        private bool _appClosing;
        private string _pendingPassword = "";
        private bool _rememberPassword = true;
        private TopHint _fsHint;
        private bool _viewerPositioned;
        private bool _menuOpen;
        private int _ccShowUntil;
        internal HomeForm Home { get { return _home; } set { _home = value; } }
        private RdpBox _rdp;
        private dynamic _ocx;
        private AxHost.ConnectionPointCookie _events;
        private readonly Timer _poll = new Timer();
        private readonly string _selftestDir;
        private readonly string _autoConnectDir;
        private readonly Timer _selftestTimer = new Timer();
        private readonly Timer _autoTimer = new Timer();
        private int _disconnectReason;
        private bool _connecting;
        private bool _connected;
        private bool _ownsChild;
        private bool _loggedOn;
        private int _connectStart;
        private bool _loginTimeoutLogged;
        private bool _fullscreenOn;
        private FormBorderStyle _oldBorder;
        private FormWindowState _oldState;
        private bool _closing;
        private string _logPath;
        private string _credPath;
        private ChildSettings _settings;
        private MouseBridgeHost _mouseBridge;
        private SettingsForm _settingsForm;
        private readonly Timer _reconnectTimer = new Timer();
        private bool _pendingReconnect;
        private int _reconnectAttempts;
        private bool _hotkeysRegistered;
        private static ChildForm _kbOwner;
        private static Native.LowLevelKeyboardProc _kbProc;
        private static IntPtr _kbHook = IntPtr.Zero;
        private int _kbHookTick;
        private int _lastDisconnectTick;
        private int _lastClipLogTick;
        private readonly bool[] _swallowVks = new bool[256];
        private bool _hotkeyCapture;                 // 快捷键录入/对话框打开期间：全局热键与低层钩子都让路
        private Hotkey _hkMode, _hkShow, _hkFull, _hkDisc;
        private readonly string[] _hkConflict = new string[4]; // 0=模式 1=显示/隐藏 2=全屏 3=断开
        private const int HotkeyIdShow = 0x4211;
        private const int HotkeyIdFull = 0x4212;
        private const int HotkeyIdDisconnect = 0x4213;
        private const int HotkeyIdMode = 0x4214;
        private const int WmMouseActivate = 0x0021;
        private const int MaNoActivate = 3;
        // 输入归属：true=操纵模式（焦点/键盘/鼠标都在子会话）；false=观看模式（输入交还主会话，子会话继续显示）
        private bool _controlMode = true;
        private IntPtr _rdpInputHwnd = IntPtr.Zero;   // RDP ActiveX 的 IHWindowClass（真正接收键盘/鼠标的窗口）
        private IntPtr _lastHostHwnd = IntPtr.Zero;   // 进入本窗口前主会话最近的前台窗口
        private bool _clipActive;
        private Native.RECT _clipRect;
        private bool _rdpRelativeSeen;               // 本次连接期间是否见过 RDP 把鼠标切成相对捕获（子会话里游戏抓住鼠标）
        private string _clipStatePath;
        private uint _activeChildSessionId;
        private readonly int[] _resolutions = new int[] { 0, 0, 1920, 1080, 1600, 900, 1280, 720, 1366, 768 };

        public ChildForm(string selftestDir, string autoConnectDir)
        {
            _selftestDir = selftestDir;
            _autoConnectDir = autoConnectDir;
            _logPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HZHouse", "HZHouse.log");
            _credPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HZHouse", "cred.bin");
            _clipStatePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HZHouse", "cursor-clip.txt");
            _settings = ChildSettings.Load();
            _mouseBridge = new MouseBridgeHost();
            _mouseBridge.ShouldForward = new Func<bool>(ShouldForwardRawMouse);
            _mouseBridge.OnStatus = delegate(string s) { Log(s); };
            _hkMode = HotkeyUtil.ParseOr(_settings.HotkeyMode, HotkeyUtil.DefaultMode);
            _hkShow = HotkeyUtil.ParseOr(_settings.HotkeyShow, HotkeyUtil.DefaultShow);
            _hkFull = HotkeyUtil.ParseOr(_settings.HotkeyFull, HotkeyUtil.DefaultFull);
            _hkDisc = HotkeyUtil.ParseOr(_settings.HotkeyDisconnect, HotkeyUtil.DefaultDisconnect);
            Text = "洪宰妙妙屋 " + AppVersionText;
            ClientSize = new Size(1440, 900);
            MinimumSize = new Size(1100, 700);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = _bg;
            ForeColor = _text;
            Font = new Font("Microsoft YaHei UI", 9.5f);
            KeyPreview = true;
            AutoScaleMode = AutoScaleMode.None;

            _status = new Label();
            _status.AutoEllipsis = true;
            _status.TextAlign = ContentAlignment.MiddleLeft;
            _status.ForeColor = Color.FromArgb(78, 89, 105);
            _status.BackColor = Color.White;
            _status.Visible = false;
            _viewer = new Panel();
            _viewer.Dock = DockStyle.None;
            _viewer.BackColor = Color.FromArgb(6, 11, 22);
            Controls.Add(_viewer);
            Resize += delegate { LayoutViewer(); RefreshClip(); };
            VisibleChanged += delegate { LayoutViewer(); };
            Move += delegate { if (_connected && _loggedOn) RefreshClip(); };
            LayoutViewer();

            _placeholder = new Label();
            _placeholder.Dock = DockStyle.Fill;
            _placeholder.TextAlign = ContentAlignment.MiddleCenter;
            _placeholder.ForeColor = Color.FromArgb(160, 180, 215);
            _placeholder.Font = new Font("Microsoft YaHei UI", 11f);
            _placeholder.BackColor = Color.FromArgb(6, 11, 22);
            _placeholder.Text = "正在准备虚拟桌面…";
            _viewer.Controls.Add(_placeholder);
            _placeholder.BringToFront();

            _ccBtn = new ControlCenterButton();
            _ccBtn.Location = new Point(Math.Max(0, ClientSize.Width - _ccBtn.Width - 6), Math.Max(0, (int)(ClientSize.Height * 0.42)));
            _ccBtn.Visible = false;
            _ccBtn.Click += delegate { ShowControlCenter(); };
            Controls.Add(_ccBtn);
            _ccBtn.BringToFront();

            _fsHint = new TopHint("退出全屏  " + HotkeyUtil.Format(_hkFull));
            _fsHint.Visible = false;
            _fsHint.Click += delegate { if (_fullscreenOn) ToggleFullscreen(); };
            Controls.Add(_fsHint);
            _fsHint.BringToFront();

            _poll.Interval = 250;
            _poll.Tick += Poll_Tick;
            Shown += ChildForm_Shown;
            FormClosing += ChildForm_FormClosing;
            _selftestTimer.Interval = 800;
            _selftestTimer.Tick += SelfTestTimer_Tick;
            _autoTimer.Interval = 30000;
            _autoTimer.Tick += AutoTimer_Tick;
            _reconnectTimer.Interval = 1200;
            _reconnectTimer.Tick += ReconnectTimer_Tick;
            Activated += delegate { MaintainInputState(); };
            Deactivate += delegate { ReleaseRdpClip(); };
            Move += delegate { RefreshClip(); };

            try { Native.DisableProcessWindowsGhosting(); } catch { }
            _kbOwner = this;
            Log("form created, account=" + AccountName());
            LoadSavedPassword();
            RecoverStaleClip();
        }

        private string LoadSavedPasswordText;

        private void LayoutViewer()
        {
            if (_viewer == null) return;
            _viewer.Bounds = new Rectangle(0, 0, Math.Max(1, ClientSize.Width), Math.Max(1, ClientSize.Height));
            if (_ccBtn != null) _ccBtn.Location = new Point(Math.Max(0, ClientSize.Width - _ccBtn.Width - 6), Math.Max(0, (int)(ClientSize.Height * 0.42)));
            UpdateControlCenterButton();
        }

        private static string AccountName()
        {
            return Environment.MachineName + "\\" + Environment.UserName;
        }

        private static Button MakeButton(string text, int x, int y, int w, int h, Color back, Color fore)
        {
            Button b = new Button();
            b.Text = text;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = back;
            b.ForeColor = fore;
            b.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
            b.Location = new Point(x, y);
            b.Size = new Size(w, h);
            b.UseVisualStyleBackColor = false;
            return b;
        }

        private void Log(string msg)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_logPath));
                File.AppendAllText(_logPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + msg + "\r\n");
            }
            catch { }
        }

        private void SetStatus(string text, bool error)
        {
            _status.Text = text;
            _status.ForeColor = error ? Color.FromArgb(214, 69, 69) : Color.FromArgb(78, 89, 105);
        }

        private void LoadSavedPassword()
        {
            LoadSavedPasswordText = null;
            try
            {
                if (!File.Exists(_credPath)) return;
                byte[] raw = ProtectedData.Unprotect(File.ReadAllBytes(_credPath), null, DataProtectionScope.CurrentUser);
                LoadSavedPasswordText = Encoding.UTF8.GetString(raw);
            }
            catch (Exception ex) { Log("load saved password failed: " + ex.Message); }
        }

        private void SavePassword(string password)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_credPath));
                byte[] raw = ProtectedData.Protect(Encoding.UTF8.GetBytes(password ?? string.Empty), null, DataProtectionScope.CurrentUser);
                File.WriteAllBytes(_credPath, raw);
            }
            catch (Exception ex) { Log("save password failed: " + ex.Message); }
        }

        private void ClearPassword()
        {
            try { if (File.Exists(_credPath)) File.Delete(_credPath); }
            catch (Exception ex) { Log("clear password failed: " + ex.Message); }
        }

        private bool EnableChildSessions()
        {
            try
            {
                bool enabledBefore;
                bool q1 = Native.WTSIsChildSessionsEnabled(out enabledBefore);
                bool ok = Native.WTSEnableChildSessions(true);
                int err = Marshal.GetLastWin32Error();
                bool enabledAfter = false;
                bool q2 = Native.WTSIsChildSessionsEnabled(out enabledAfter);
                Log("enable child sessions: before=" + enabledBefore + " q1=" + q1 + " call=" + ok + " err=" + err + " after=" + enabledAfter + " q2=" + q2);
                return ok && q2 && enabledAfter;
            }
            catch (Exception ex)
            {
                Log("EnableChildSessions exception: " + ex);
                return false;
            }
        }

        private void UpdateEnvironmentInfo()
        {
            bool enabled = false;
            try { Native.WTSIsChildSessionsEnabled(out enabled); } catch { }
            uint child = 0;
            try { Native.WTSGetChildSessionId(out child); } catch { }
            string childText = IsChildSessionActive(child) ? ("正在运行（ID " + child + "）") : "无";
            SetStatus("子会话功能：" + (enabled ? "已启用" : "未启用") + " · 子会话 ID：" + childText +
                " · 账号 " + AccountName() + " · 输入 Windows 登录密码（不是 PIN）后点“连接”", false);
            _placeholder.Text = "输入这个 Windows 账户的登录密码（不是 PIN），再点击“连接”。\r\n" +
                "连接后会创建一个独立的 Windows 子会话（真实 Explorer、任务栏、开始菜单和窗口），并显示在本窗口。\r\n" +
                "Windows 不允许空密码用于子会话/RDP 登录；账户必须有密码，且不能只启用 Windows Hello。\r\n\r\n" +
                "子会话功能：" + (enabled ? "已启用" : "未启用") + " · 上次/当前子会话 ID：" + childText + "\r\n" +
                "如果豆包虚拟桌面正在使用子会话，请先关闭它，再点“连接”。";
        }

        internal bool InitializeSession()
        {
            Log("app version " + AppVersionText);
            bool ok = EnableChildSessions();
            if (_selftestDir != null || _autoConnectDir != null) UpdateEnvironmentInfo();
            if (!ok && _selftestDir == null)
            {
                SetStatus("无法启用虚拟桌面功能（系统版本不支持或被策略禁用）。", true);
            }
            if (_selftestDir == null)
            {
                try
                {
                    if (_settings.ChromeCompat)
                    {
                        string msg = ShortcutCompat.Apply();
                        Log("browser compat: " + msg);
                    }
                    else if (File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HZHouse", "browser-shortcuts-backup.tsv")))
                    {
                        string msg = ShortcutCompat.Restore();
                        Log("browser compat disabled: " + msg);
                    }
                }
                catch (Exception ex) { Log("browser compat startup failed: " + ex.Message); }
                try
                {
                    if (_settings.GameElevate)
                    {
                        string msg = GameLauncherCompat.Apply();
                        Log("game launcher compat: " + msg);
                    }
                    else if (GameLauncherCompat.BackupExists)
                    {
                        string msg = GameLauncherCompat.Restore();
                        Log("game launcher compat disabled: " + msg);
                    }
                }
                catch (Exception ex) { Log("game launcher compat startup failed: " + ex.Message); }
            }
            RegisterHotkeys();
            return ok;
        }

        private void ChildForm_Shown(object sender, EventArgs e)
        {
            if (_selftestDir == null && _autoConnectDir == null) return; // 正常模式由主窗口 HomeForm 调 InitializeSession()
            InitializeSession();
            if (_selftestDir != null) _selftestTimer.Start();
            if (_autoConnectDir != null)
            {
                BeginInvoke(new MethodInvoker(delegate
                {
                    try
                    {
                        string pf = Path.Combine(_autoConnectDir, "autopass.txt");
                        if (File.Exists(pf) && string.IsNullOrEmpty(_pendingPassword)) _pendingPassword = File.ReadAllText(pf).Trim();
                    }
                    catch { }
                    if (string.IsNullOrEmpty(_pendingPassword) && !string.IsNullOrEmpty(LoadSavedPasswordText)) _pendingPassword = LoadSavedPasswordText;
                    _rememberPassword = false;
                    ConnectChild();
                    _autoTimer.Start();
                }));
            }
        }

        private void AttachEvents()
        {
            try
            {
                _events = new AxHost.ConnectionPointCookie(_rdp.Ocx,
                    new RdpDisconnectSink(delegate(int reason) { _disconnectReason = reason; Log("RDP disconnect reason=" + reason); }),
                    typeof(IRdpClientEvents));
            }
            catch (Exception ex) { Log("attach events failed: " + ex.Message); }
        }

        private void DetachEvents()
        {
            try { if (_events != null) { _events.Disconnect(); _events = null; } } catch { }
        }

        private bool IsChildSessionActive(uint sid)
        {
            if (sid == 0 || sid == 0xFFFFFFFFu) return false;
            IntPtr buf = IntPtr.Zero;
            int count = 0;
            try
            {
                if (!Native.WTSEnumerateSessionsW(IntPtr.Zero, 0, 1, out buf, out count)) return false;
                int size = Marshal.SizeOf(typeof(Native.WTS_SESSION_INFO));
                for (int i = 0; i < count; i++)
                {
                    Native.WTS_SESSION_INFO info = (Native.WTS_SESSION_INFO)Marshal.PtrToStructure(new IntPtr(buf.ToInt64() + (long)i * size), typeof(Native.WTS_SESSION_INFO));
                    if (info.SessionId == (int)sid) return info.State == 0 || info.State == 1;
                }
            }
            catch { }
            finally { try { if (buf != IntPtr.Zero) Native.WTSFreeMemory(buf); } catch { } }
            return false;
        }

        private bool IsChildLoggedOn(uint sid)
        {
            if (!IsChildSessionActive(sid)) return false;
            IntPtr buf = IntPtr.Zero;
            uint bytes = 0;
            try
            {
                if (!Native.WTSQuerySessionInformationW(IntPtr.Zero, sid, 5 /* WTSUserName */, out buf, out bytes)) return false;
                if (buf == IntPtr.Zero || bytes == 0) return false;
                string name = Marshal.PtrToStringUni(buf);
                return string.Equals(name, Environment.UserName, StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
            finally { try { if (buf != IntPtr.Zero) Native.WTSFreeMemory(buf); } catch { } }
        }

        private void EnsureRdpControl()
        {
            if (_rdp != null) return;
            _rdp = new RdpBox();
            _rdp.Dock = DockStyle.Fill;
            _rdp.BackColor = Color.Black;
            _viewer.Controls.Add(_rdp);
            _viewer.Controls.SetChildIndex(_rdp, 0);
            _placeholder.BringToFront();
            _rdp.CreateControl();
            Log("RDP ActiveX created, ocx=" + (_rdp.Ocx != null));
            try
            {
                ((IMsRdpClientNonScriptable5)_rdp.Ocx).put_AllowPromptingForCredentials(false);
            }
            catch (Exception ex) { Log("AllowPromptingForCredentials: " + ex.Message); }
            AttachEvents();
        }

        private void ConnectChild()
        {
            if (_closing || _selftestDir != null) return;
            if (_rdp != null && _ocx != null)
            {
                int state = 0;
                try { state = (int)_ocx.Connected; } catch { }
                if (state == 1) { _viewer.Focus(); return; }
            }
            if (_connecting) return;
            EnsureMouseBridge();
            if (!EnableChildSessions())
            {
                FailConnect("当前系统不支持虚拟桌面功能，无法连接。");
                return;
            }
            string password = _pendingPassword ?? string.Empty;
            if (password.Length == 0)
            {
                FailConnect("请输入 Windows 登录密码（不是 PIN）。");
                return;
            }
            // 刚断开后立刻点“连接”：子会话注销是异步的，先等旧子会话退出（最多约 3 秒），
            // 否则可能连到正在注销的旧子会话上、随即又被断开。
            int sinceDisc = unchecked(Environment.TickCount - _lastDisconnectTick);
            if (sinceDisc >= 0 && sinceDisc < 4000)
            {
                int waitUntil = Environment.TickCount + 3500;
                while (Environment.TickCount < waitUntil)
                {
                    uint chk = 0;
                    try { Native.WTSGetChildSessionId(out chk); } catch { }
                    if (!IsChildSessionActive(chk)) break;
                    Application.DoEvents();
                    System.Threading.Thread.Sleep(80);
                }
            }
            uint existing = 0;
            try { Native.WTSGetChildSessionId(out existing); } catch { }
            if (IsChildSessionActive(existing))
            {
                Log("active child session " + existing + " exists, refuse to create another");
                FailConnect("检测到已有虚拟桌面正在运行。Windows 同时只允许一个虚拟桌面；如果豆包虚拟桌面已打开，请先关闭它，再点“连接”。");
                return;
            }
            try
            {
                EnsureRdpControl();
                _disconnectReason = 0;
                _connecting = true;
                _connected = false;
                _loggedOn = false;
                _controlMode = true;
                UpdateModeUi();
                SetNoActivate(false);
                _rdpInputHwnd = IntPtr.Zero;
                _rdpRelativeSeen = false;
                _activeChildSessionId = 0;
                _ownsChild = false;
                _connectStart = Environment.TickCount;
                _loginTimeoutLogged = false;
                _placeholder.Visible = true;
                _placeholder.Text = "正在打开虚拟桌面…\r\n首次连接需要几秒钟，请稍候。";
                _placeholder.BringToFront();
                SetStatus("正在连接…", false);
                dynamic ocx = _rdp.Ocx;
                _ocx = ocx;
                ocx.Server = "localhost";
                ocx.UserName = AccountName();
                ocx.AdvancedSettings2.ClearTextPassword = password;
                int dw = _settings.Width, dh = _settings.Height;
                try { ocx.DesktopWidth = dw; ocx.DesktopHeight = dh; } catch { try { ocx.DesktopWidth = 1920; ocx.DesktopHeight = 1080; } catch { } }
                try { ocx.AdvancedSettings2.SmartSizing = _settings.Fit; } catch { }
                Log("configured desktop " + dw + "x" + dh + " fit=" + _settings.Fit);
                try { ocx.ColorDepth = 32; } catch { }
                try { ocx.AdvancedSettings7.EnableCredSspSupport = true; } catch { }
                try { ocx.AdvancedSettings2.EnableWindowsKey = 1; } catch (Exception ex) { Log("EnableWindowsKey: " + ex.Message); }
                try { ocx.SecuredSettings2.KeyboardHookMode = 1; Log("keyboard hook mode = 1 (remote; Win 键/Alt+Tab 进子会话)"); } catch (Exception ex) { Log("KeyboardHookMode: " + ex.Message); }
                // 相对鼠标模式（IMsRdpClientAdvancedSettings6.RelativeMouseMode）：鼠标坐标按“相对上一次位置”发给子会话，
                // 3D 游戏里视角可以一直转，不会因为主机光标碰到画面边缘就停住。
                // v1.1.5 实验：改用绝对鼠标模式（坐标按子会话桌面计算）。相对模式下子会话光标会累积位移、到虚拟桌面边缘就停；
                // 绝对模式下子会话光标跟主机光标一一映射，配合游戏自身的“光标回中”有可能让视角持续转动。
                try
                {
                    ocx.AdvancedSettings6.RelativeMouseMode = false;
                    bool rel = true;
                    try { rel = (bool)ocx.AdvancedSettings6.RelativeMouseMode; } catch { }
                    Log("relative mouse mode = " + rel + " (experiment: absolute mouse mode)");
                }
                catch (Exception ex)
                {
                    Log("RelativeMouseMode set: " + ex.Message);
                }
                object childValue = true;
                ((IMsRdpExtendedSettings)_rdp.Ocx).put_Property("ConnectToChildSession", ref childValue);
                LogRdpPreflight();
                Log("connecting to child session, server=localhost, user=" + AccountName());
                ocx.Connect();
                _poll.Start();
            }
            catch (Exception ex)
            {
                Log("ConnectChild exception: " + ex);
                _connecting = false;
                _placeholder.Visible = true;
                _placeholder.BringToFront();
                _placeholder.Text = "连接失败：\r\n" + ex.Message + "\r\n\r\n请确认密码正确、没有其他虚拟桌面占用，并查看日志。";
                FailConnect("连接失败：" + ex.Message + "（详情见 HZHouse.log）");
            }
        }

        // 连接前把判断 516 需要的环境信息写进日志：系统版本、TermService 状态、远程桌面开关/端口、3389 是否能连上
        private static bool TcpProbe(string host, int port, int timeoutMs)
        {
            try
            {
                using (System.Net.Sockets.TcpClient c = new System.Net.Sockets.TcpClient())
                {
                    IAsyncResult ar = c.BeginConnect(host, port, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(timeoutMs)) return false;
                    c.EndConnect(ar);
                    return c.Connected;
                }
            }
            catch { return false; }
        }

        private void LogRdpPreflight()
        {
            try
            {
                string os = "?", build = "?", deny = "?", port = "?";
                try
                {
                    os = Convert.ToString(Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "ProductName", "?"));
                    build = Convert.ToString(Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuild", "?"));
                    deny = Convert.ToString(Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Terminal Server", "fDenyTSConnections", "?"));
                    port = Convert.ToString(Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Terminal Server\WinStations\RDP-Tcp", "PortNumber", "?"));
                }
                catch { }
                string svc = "?";
                try
                {
                    using (ServiceController sc = new ServiceController("TermService"))
                        svc = sc.Status.ToString() + "/" + sc.StartType.ToString();
                }
                catch (Exception ex) { svc = "err:" + ex.Message; }
                bool p4 = TcpProbe("127.0.0.1", 3389, 700);
                bool p6 = TcpProbe("::1", 3389, 700);
                Log("rdp preflight: os=" + os + " build=" + build + " TermService=" + svc + " fDenyTSConnections=" + deny + " RDP-Tcp PortNumber=" + port + " tcp127=" + p4 + " tcp6=" + p6);
            }
            catch { }
        }

        internal void FailConnect(string msg)
        {
            SetStatus(msg, true);
            if (_selftestDir != null || _autoConnectDir != null) return;
            if (Home != null && !_appClosing)
            {
                if (Visible) Hide();
                Home.NotifyConnectFailed(msg);
            }
        }

        private static string DisconnectHelp(int reason, string account)
        {
            switch (reason)
            {
                case 2055: return "Windows 拒绝了密码（错误或使用了 PIN）。请输入这个 Windows 账户的登录密码，不是 Windows Hello PIN。";
                case 2567: return "Windows 不认识这个用户名。当前账号格式为 " + account + "。";
                case 2823: return "这个 Windows 账户已被禁用。";
                case 3079: return "Windows 拒绝了该账户的登录。若账户没有密码，请先在 Windows 设置里设置密码；若开启了“仅允许 Windows Hello 登录”，请关闭该选项。";
                case 3335: return "Windows 账户已被锁定（密码错误次数过多），请等待锁定解除后再试。";
                case 3591: return "Windows 账户已过期。";
                case 3847: return "Windows 密码已过期，需要先在主机上修改密码。";
                case 4615: return "Windows 要求修改密码后才能登录。";
                case 516: return "连不上本机的远程桌面服务（错误 516：本机 3389 端口没有在监听）。\r\n\r\n请按顺序检查：\r\n1. 设置 → 系统 → 远程桌面：确认“启用远程桌面”已打开；\r\n2. 打开“服务”(services.msc)：找到 Remote Desktop Services (TermService)，应为“正在运行”，没有就启动它或重启电脑；\r\n3. 仍不行：检查 360/火绒等安全软件是否拦截了 3389，或远程桌面端口是否被改过。\r\n\r\n详情见 HZHouse.log。";
                case 264:
                case 1796: return "连接本机远程桌面服务超时（错误 " + reason + "）。请确认 设置 → 系统 → 远程桌面 已打开、Remote Desktop Services (TermService) 正在运行，然后重试。";
                case 520: return "找不到本机地址 localhost（错误 520）。请检查 C:\\Windows\\System32\\drivers\\etc\\hosts 是否屏蔽了 localhost。";
                case 772:
                case 1028:
                case 2308: return "和本机远程桌面服务的连接被中断（错误 " + reason + "）。请重试；多次出现请检查防火墙/安全软件是否拦截了远程桌面。";
                default: return "连接失败（原因代码 " + reason + "）。请确认密码正确；详细错误见 HZHouse.log。";
            }
        }

        private void Poll_Tick(object sender, EventArgs e)
        {
            if (_ocx == null) return;
            int state = 0;
            try { state = (int)_ocx.Connected; } catch { }
            if (state == 1)
            {
                uint sid = 0;
                try { Native.WTSGetChildSessionId(out sid); } catch { }
                bool active = IsChildSessionActive(sid);
                bool logged = active && IsChildLoggedOn(sid);
                if (!_connected)
                {
                    _connected = true;
                    _connecting = false;
                    SetStatus("已连接，正在等待 Windows 登录完成…", false);
                    Log("RDP connected, child id=" + sid + " active=" + active + " loggedOn=" + logged);
                }
                if (active) _ownsChild = true;
                if (logged)
                {
                    if (!_loggedOn)
                    {
                        _loggedOn = true;
                        _activeChildSessionId = sid;
                        _controlMode = true;
                        UpdateModeUi();
                        _placeholder.Visible = false;
                        _rdp.Visible = true;
                        _rdpInputHwnd = IntPtr.Zero;
                        _rdpRelativeSeen = false;
                        Text = "洪宰妙妙屋 " + AppVersionText;
                        FocusChildSession();
                        if (_rememberPassword && !string.IsNullOrEmpty(_pendingPassword)) SavePassword(_pendingPassword);
                        else if (!_rememberPassword) ClearPassword();
                        Log("child session logged on, id=" + sid);
                        _ccShowUntil = unchecked(Environment.TickCount + 3000);
                        UpdateControlCenterButton();
                        if (Home != null) Home.NotifyConnected(sid);
                    }
                    string text = ModeStatusText();
                    if (_status.Text != text) SetStatus(text, false);
                }
                else if (!_loginTimeoutLogged && _connectStart != 0 && Environment.TickCount - _connectStart > 20000)
                {
                    _loginTimeoutLogged = true;
                    SetStatus("RDP 已连接，但 20 秒内未完成 Windows 登录：请确认密码是这个账户的 Windows 登录密码（不是 PIN）。若画面停在登录界面，请点“断开”后重新输入密码。", true);
                    Log("login timeout, child id=" + sid);
                }
            }
            else if (state == 2)
            {
                SetStatus("正在建立连接…", false);
            }
            else
            {
                if (_connecting || _connected)
                {
                    bool wasConnecting = _connecting;
                    _connecting = false;
                    _connected = false;
                    _loggedOn = false;
                    _connectStart = 0;
                    string msg = DisconnectHelp(_disconnectReason, AccountName());
                    if (_ownsChild) DisconnectChild(true);
                    ResetInputStateAfterDisconnect();
                    _placeholder.Visible = true;
                    _placeholder.BringToFront();
                    _placeholder.Text = (wasConnecting ? "未能连接到虚拟桌面。\r\n\r\n" : "虚拟桌面连接已断开。\r\n\r\n") + msg;
                    SetStatus((wasConnecting ? "连接失败（原因 " : "连接已断开（原因 ") + _disconnectReason + "）", true);
                    Log((wasConnecting ? "connect failed, reason=" : "disconnected, reason=") + _disconnectReason);
                    if (Home != null && !_appClosing)
                    {
                        if (Visible) Hide();
                        Home.NotifyDisconnected(msg, wasConnecting);
                    }
                    if (wasConnecting && _selftestDir == null && _autoConnectDir == null)
                    {
                        int rr = _disconnectReason;
                        if (rr == 516 || rr == 264 || rr == 1796 || rr == 520 || rr == 772 || rr == 1028 || rr == 2308)
                        {
                            try
                            {
                                MessageBox.Show(Home != null ? (IWin32Window)Home : (IWin32Window)this, "连不上虚拟桌面。\r\n\r\n" + msg, "洪宰妙妙屋 — 连接失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            }
                            catch { }
                        }
                    }
                }
            }
            UpdateFullscreenHint();
            UpdateControlCenterButton();
            MaintainInputState();
        }

        private void DisconnectChild(bool logoff)
        {
            _lastDisconnectTick = Environment.TickCount;
            if (_ocx != null)
            {
                try { if ((int)_ocx.Connected != 0) _ocx.Disconnect(); } catch (Exception ex) { Log("disconnect: " + ex.Message); }
            }
            if (logoff && _ownsChild)
            {
                try
                {
                    uint sid = 0;
                    if (Native.WTSGetChildSessionId(out sid) && sid != 0 && sid != 0xFFFFFFFFu)
                    {
                        Native.WTSLogoffSession(IntPtr.Zero, sid, false);
                        Log("logoff child session " + sid);
                    }
                }
                catch (Exception ex) { Log("logoff: " + ex.Message); }
                _ownsChild = false;
            }
            _connecting = false;
            _connected = false;
            _loggedOn = false;
            _connectStart = 0;
            _loginTimeoutLogged = false;
            ResetInputStateAfterDisconnect();
            _placeholder.Visible = true;
            _placeholder.BringToFront();
            _placeholder.Text = "已断开。";
            SetStatus("已断开。", false);
            if (_pendingReconnect && !_closing)
            {
                _reconnectAttempts = 0;
                _reconnectTimer.Stop();
                _reconnectTimer.Start();
                SetStatus("正在按新设置重新连接…", false);
            }
        }

        private void ReconnectTimer_Tick(object sender, EventArgs e)
        {
            _reconnectTimer.Stop();
            if (_closing || !_pendingReconnect) return;
            if (_connecting) { _reconnectTimer.Start(); return; }
            uint existing = 0;
            try { Native.WTSGetChildSessionId(out existing); } catch { }
            if (IsChildSessionActive(existing))
            {
                _reconnectAttempts++;
                if (_reconnectAttempts < 15) { _reconnectTimer.Start(); return; }
                _pendingReconnect = false;
                SetStatus("重新连接超时：请关闭远程桌面窗口后在主窗口重新连接。", true);
                return;
            }
            _pendingReconnect = false;
            Log("reconnecting after settings change");
            ConnectChild();
        }

        private void ApplyResolution(int w, int h, IWin32Window owner = null)
        {
            if (_settings.Width == w && _settings.Height == h) return;
            _settings.Width = w;
            _settings.Height = h;
            _settings.Save();
            Log("resolution set " + w + "x" + h);
            if (_connected || _connecting)
            {
                DialogResult r = MessageBox.Show(owner != null ? owner : (IWin32Window)this, "分辨率 " + w + "×" + h + " 需要重新连接后生效。\r\n现在断开并重新连接吗？（保存的密码会自动使用）", "画面设置", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r == DialogResult.Yes) ReconnectChild();
                else SetStatus("分辨率已保存为 " + w + "×" + h + "，下次连接生效。", false);
            }
            else SetStatus("分辨率已保存为 " + w + "×" + h + "，下次连接生效。", false);
        }

        private void ReconnectChild()
        {
            if (_connecting) return;
            _pendingReconnect = true;
            _reconnectAttempts = 0;
            _reconnectTimer.Stop();
            if (_connected || _connecting)
            {
                DisconnectChild(true);
            }
            else
            {
                _reconnectTimer.Start();
            }
        }

        // ===== 现代设置窗口（SettingsForm）用到的接口 =====

        internal string AppVersionText
        {
            get
            {
                Version v = typeof(ChildForm).Assembly.GetName().Version;
                if (v == null) return "v1.1.9";
                return "v" + v.Major + "." + v.Minor + "." + v.Build;
            }
        }

        internal Hotkey[] GetHotkeys() { return CurrentHotkeys(); }

        // 校验新组合键：修饰键/系统热键/与本程序其它项重复/被其它程序占用（本程序自己的热键在设置窗口打开时已注销）
        internal string ValidateHotkeyForSettings(Hotkey hk, int row)
        {
            if (hk == null || hk.Mods == 0) return "需要至少一个 Ctrl/Alt/Shift 修饰键";
            string sys = HotkeyUtil.SystemConflictReason(hk);
            if (sys != null) return "系统热键：" + sys;
            Hotkey[] all = CurrentHotkeys();
            for (int i = 0; i < all.Length; i++)
            {
                if (i == row) continue;
                if (all[i] != null && all[i].Equals(hk)) return "与“" + HotkeyActionNames[i] + "”重复";
            }
            if (!HotkeyUtil.IsRegisterable(Handle, hk)) return "已被其它程序占用";
            return null;
        }

        internal void ApplyHotkeyFromSettings(int row, Hotkey hk)
        {
            switch (row)
            {
                case 0: _hkMode = hk.Clone(); break;
                case 1: _hkShow = hk.Clone(); break;
                case 2: _hkFull = hk.Clone(); break;
                default: _hkDisc = hk.Clone(); break;
            }
            SaveHotkeys();
            if (row == 2 && _fsHint != null) _fsHint.Text = "退出全屏  " + HotkeyUtil.Format(hk);
            Log("hotkey changed: " + HotkeyActionNames[row] + " = " + HotkeyUtil.Format(hk));
            SetStatus("快捷键已保存：" + HotkeyActionNames[row] + " = " + HotkeyUtil.Format(hk), false);
        }

        internal void RestoreDefaultHotkeysFromSettings()
        {
            _hkMode = HotkeyUtil.DefaultMode.Clone();
            _hkShow = HotkeyUtil.DefaultShow.Clone();
            _hkFull = HotkeyUtil.DefaultFull.Clone();
            _hkDisc = HotkeyUtil.DefaultDisconnect.Clone();
            SaveHotkeys();
            Log("hotkeys restored to defaults");
            SetStatus("已恢复默认快捷键。", false);
        }

        internal bool HotkeyEnabled
        {
            get { return _settings.HotkeyEnable; }
            set { _settings.HotkeyEnable = value; _settings.Save(); Log("hotkey enable = " + value); }
        }

        internal bool FitEnabled { get { return _settings.Fit; } }

        internal void SetFitFromSettings(bool fit)
        {
            if (_settings.Fit == fit) return;
            _settings.Fit = fit;
            _settings.Save();
            if (_connected && _ocx != null)
            {
                try { _ocx.AdvancedSettings2.SmartSizing = fit; } catch { }
            }
            Log("fit set " + fit);
            SetStatus("画面缩放已" + (fit ? "设为适应窗口" : "设为原始大小") + "（分辨率改动需要重连才会生效）。", false);
        }

        internal int ResWidth { get { return _settings.Width; } }
        internal int ResHeight { get { return _settings.Height; } }

        internal void SetResolutionFromSettings(int w, int h, IWin32Window owner) { ApplyResolution(w, h, owner); }

        internal bool FullscreenOn { get { return _fullscreenOn; } }
        internal void ToggleFullscreenFromSettings() { ToggleFullscreen(); }

        internal void CloseAndSendCad()
        {
            CloseSettingsForm();
            SendCtrlAltDel();
        }

        internal void OpenGuideFromSettings() { OpenGuide(); }

        internal string LogDirPath
        {
            get
            {
                try { return Path.GetDirectoryName(_logPath); }
                catch { return ""; }
            }
        }

        internal void OpenLogDir()
        {
            try
            {
                string d = LogDirPath;
                if (d.Length > 0 && Directory.Exists(d)) System.Diagnostics.Process.Start("explorer.exe", "\"" + d + "\"");
            }
            catch (Exception ex) { Log("open log dir failed: " + ex.Message); }
        }

        private void CloseSettingsForm()
        {
            if (_settingsForm != null && !_settingsForm.IsDisposed)
            {
                try { _settingsForm.Close(); } catch { }
            }
        }

        internal void ShowSettingsForm(IWin32Window owner, Rectangle centerOn)
        {
            if (_closing) return;
            if (_settingsForm != null && !_settingsForm.IsDisposed)
            {
                _settingsForm.Activate();
                _settingsForm.BringToFront();
                return;
            }
            IWin32Window own = owner ?? (IWin32Window)this;
            try
            {
                _hotkeyCapture = true;
                UnregisterHotkeys();
                SettingsForm f = new SettingsForm(this);
                _settingsForm = f;
                f.FormClosed += delegate
                {
                    _settingsForm = null;
                    _hotkeyCapture = false;
                    if (!_closing)
                    {
                        RegisterHotkeys();
                        BeginInvoke(new MethodInvoker(delegate { ReturnHostFocusIfWatch(); }));
                    }
                };
                Rectangle r = centerOn;
                int x = r.Left + (r.Width - f.Width) / 2;
                int y = r.Top + (r.Height - f.Height) / 2;
                Rectangle wa = Screen.FromControl(this).WorkingArea;
                if (own is Control) wa = Screen.FromControl((Control)own).WorkingArea;
                if (x < wa.Left) x = wa.Left;
                if (y < wa.Top) y = wa.Top;
                if (x + f.Width > wa.Right) x = wa.Right - f.Width;
                if (y + f.Height > wa.Bottom) y = wa.Bottom - f.Height;
                f.Location = new Point(x, y);
                f.Show(own);
                f.Activate();
                Log("settings form opened");
            }
            catch (Exception ex)
            {
                _settingsForm = null;
                _hotkeyCapture = false;
                Log("settings form failed: " + ex);
                RegisterHotkeys();
                SetStatus("打开设置失败：" + ex.Message, true);
            }
        }

        private void DisconnectFromUi()
        {
            if (!_connected && !_connecting) return;
            CloseSettingsForm();
            _pendingReconnect = false;
            _reconnectTimer.Stop();
            if (Home != null && Visible) Hide();
            DisconnectChild(true);
            if (Home != null)
            {
                Home.NotifyViewerClosed();
                Home.ShowLauncher(true);
            }
        }

        private void ToggleShowHide()
        {
            if (!_connected || !_loggedOn)
            {
                if (Home != null) Home.ToggleLauncherByHotkey();
                return;
            }
            if (!Visible || WindowState == FormWindowState.Minimized)
            {
                ShowViewerFromHome();
            }
            else
            {
                MinimizeViewerToTray(false);
            }
        }

        // 最小化到通知栏：不断开子会话，只隐藏桌面窗口（任务栏不再占按钮）；
        // 通过主窗口“显示远程桌面”（或热键 Ctrl+Alt+Shift+H）重新打开。
        private void MinimizeViewerToTray(bool bringLauncher)
        {
            ReleaseRdpClip();
            if (Visible) Hide();
            Log("viewer minimized to tray, still connected=" + (_connected && _loggedOn));
            if (Home != null)
            {
                Home.NotifyViewerMinimized();
                if (bringLauncher) Home.ShowLauncher(_controlMode);
            }
        }
        // ===== 主窗口（HomeForm）与远程桌面窗口（本窗口）之间的接口 =====

        internal bool IsConnected { get { return _connected && _loggedOn; } }
        internal bool IsChildSessionActivePublic(uint sid) { return IsChildSessionActive(sid); }
        internal string SavedPasswordText { get { return LoadSavedPasswordText; } }
        internal void PrepareAppExit() { _appClosing = true; }

        internal void ConnectWithPassword(string password, bool remember)
        {
            _pendingPassword = password ?? "";
            _rememberPassword = remember;
            if (_closing) return;
            ShowViewerForConnect();
            ConnectChild();
        }

        private void ShowViewerForConnect()
        {
            if (!_viewerPositioned)
            {
                _viewerPositioned = true;
                Rectangle wa = (Home != null) ? Screen.FromControl(Home).WorkingArea : Screen.PrimaryScreen.WorkingArea;
                int x = wa.Left + (wa.Width - Width) / 2;
                int y = wa.Top + (wa.Height - Height) / 2;
                if (x < wa.Left) x = wa.Left;
                if (y < wa.Top) y = wa.Top;
                Location = new Point(x, y);
            }
            if (!Visible) Show();
            if (WindowState == FormWindowState.Minimized) WindowState = _fullscreenOn ? FormWindowState.Maximized : FormWindowState.Normal;
            LayoutViewer();
            EnsureViewerOnScreen();
            Activate();
            BringToFront();
        }

        private void EnsureViewerOnScreen()
        {
            if (!Visible) return;
            Rectangle b = Bounds;
            Rectangle vis = Rectangle.Intersect(b, SystemInformation.VirtualScreen);
            if (vis.Width >= 240 && vis.Height >= 160) return;
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int x = wa.Left + (wa.Width - Width) / 2;
            int y = wa.Top + (wa.Height - Height) / 2;
            if (x < wa.Left) x = wa.Left;
            if (y < wa.Top) y = wa.Top;
            Location = new Point(x, y);
            Log("viewer moved back on screen");
        }

        internal void ShowViewerFromHome()
        {
            if (_closing) return;
            if (!_connected && !_connecting) return;
            if (!Visible) Show();
            if (WindowState == FormWindowState.Minimized) WindowState = _fullscreenOn ? FormWindowState.Maximized : FormWindowState.Normal;
            LayoutViewer();
            EnsureViewerOnScreen();
            if (_controlMode)
            {
                Activate();
                BringToFront();
                if (_connected && _loggedOn) FocusChildSession();
            }
            else
            {
                BringToFront();
            }
            if (_connected && _loggedOn && Home != null) Home.NotifyViewerShown();
            MaintainInputState();
            RefreshClip();
        }

        internal void DisconnectFromHome()
        {
            if (_connected || _connecting) { DisconnectFromUi(); return; }
            if (Visible) Hide();
            if (Home != null) Home.NotifyViewerClosed();
        }
        // ===== 输入归属：操纵模式 / 观看模式 =====

        private string ModeStatusText()
        {
            string sid = _activeChildSessionId != 0 ? _activeChildSessionId.ToString() : "?";
            string hk = HotkeyUtil.Format(_hkMode);
            if (_controlMode)
                return "已连接 · 操纵模式：键盘/鼠标在虚拟桌面内（Win 键也有效）· " + hk + " 切到观看模式";
            return "已连接 · 观看模式：鼠标键盘已交还主会话 · " + hk + " 回到操纵模式";
        }

        private void UpdateModeUi()
        {
            // 顶栏已移除；当前模式显示在“控制中心”菜单顶部
            UpdateControlCenterButton();
        }
        private void SetNoActivate(bool noActivate)
        {
            if (!IsHandleCreated) return;
            long ex = Native.GetWindowLongPtr(Handle, Native.GWL_EXSTYLE).ToInt64();
            long want = noActivate ? (ex | Native.WS_EX_NOACTIVATE) : (ex & ~Native.WS_EX_NOACTIVATE);
            if (want == ex) return;
            Native.SetWindowLongPtr(Handle, Native.GWL_EXSTYLE, new IntPtr(want));
            // 让扩展样式立即生效
            Native.SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, 0x0027); // NOMOVE|NOSIZE|NOZORDER|NOACTIVATE|FRAMECHANGED
            Log("window exstyle " + (noActivate ? "+" : "-") + "NOACTIVATE");
        }

        private void ToggleMode()
        {
            CloseSettingsForm();
            if (!_connected || !_loggedOn)
            {
                if (Home != null) Home.ActivateLauncher();
                return;
            }
            SetMode(!_controlMode, "hotkey-or-button");
        }

        private void SetMode(bool control, string source)
        {
            bool changed = _controlMode != control;
            _controlMode = control;
            UpdateModeUi();
            Log("mode=" + (control ? "control" : "watch") + " source=" + source +
                " connected=" + (_connected && _loggedOn));
            if (changed && _connected && _loggedOn) SetStatus(ModeStatusText(), false);
            if (!_connected || !_loggedOn || _rdp == null)
            {
                SetNoActivate(false);
                ReleaseClip();
                return;
            }
            if (control)
            {
                if (!Visible) Show();
                if (WindowState == FormWindowState.Minimized)
                    WindowState = _fullscreenOn ? FormWindowState.Maximized : FormWindowState.Normal;
                EnsureViewerOnScreen();
                SetNoActivate(false);
                Activate();
                Native.SetForegroundWindow(Handle);
                FocusChildSession();
                MaintainInputState();
            }
            else
            {
                ReleaseRdpClip();
                MoveFocusToForm();
                DisableRdpInput();
                SetNoActivate(true);
                ReturnFocusToHost();
                MaintainInputState();
            }
        }

        private IntPtr FindRdpInputWindow()
        {
            if (_rdp == null || !_rdp.IsHandleCreated) return IntPtr.Zero;
            IntPtr found = IntPtr.Zero;
            Native.EnumChildWindows(_rdp.Handle, delegate(IntPtr h, IntPtr l)
            {
                StringBuilder sb = new StringBuilder(64);
                Native.GetClassName(h, sb, sb.Capacity);
                if (string.Equals(sb.ToString(), "IHWindowClass", StringComparison.Ordinal))
                {
                    found = h;
                    return false;
                }
                return true;
            }, IntPtr.Zero);
            return found;
        }

        private void FocusChildSession()
        {
            if (_rdp == null) return;
            if (_rdpInputHwnd == IntPtr.Zero || !Native.IsWindow(_rdpInputHwnd))
                _rdpInputHwnd = FindRdpInputWindow();
            if (_rdpInputHwnd == IntPtr.Zero)
            {
                try { _rdp.Focus(); } catch { }
                return;
            }
            if (!Native.IsWindowEnabled(_rdpInputHwnd)) Native.EnableWindow(_rdpInputHwnd, true);
            try { _rdp.Focus(); } catch { }
            // AxHost.Focus 只把焦点放到 ActiveX 宿主窗口；真正收键盘的是内部的 IHWindowClass
            if (Native.GetFocus() != _rdpInputHwnd) Native.SetFocus(_rdpInputHwnd);
            EnsureKeyboardHook(); // RDP 在拿到焦点后可能会装它自己的低层钩子；这在它之后重装，保证我们的钩子先被调用
        }

        private void EnsureChildFocus()
        {
            if (_rdp == null) return;
            if (_rdpInputHwnd == IntPtr.Zero || !Native.IsWindow(_rdpInputHwnd))
                _rdpInputHwnd = FindRdpInputWindow();
            if (_rdpInputHwnd == IntPtr.Zero) return;
            if (!Native.IsWindowEnabled(_rdpInputHwnd)) return;
            IntPtr f = Native.GetFocus();
            if (f == _rdpInputHwnd || (f != IntPtr.Zero && Native.IsChild(_rdpInputHwnd, f))) return;
            // 只从本窗口自己的控件（工具栏按钮/文本框等）把焦点拉回子会话；菜单、对话框不抢
            if (f == IntPtr.Zero || f == Handle || Native.IsChild(Handle, f))
            {
                Native.SetFocus(_rdpInputHwnd);
                EnsureKeyboardHook();
            }
        }

        private void MoveFocusToForm()
        {
            if (_rdp == null) return;
            IntPtr f = Native.GetFocus();
            if (f == IntPtr.Zero) return;
            if (f == _rdpInputHwnd || f == _rdp.Handle || Native.IsChild(_rdp.Handle, f))
                Native.SetFocus(Handle);
        }

        private void DisableRdpInput()
        {
            if (_rdp == null) return;
            if (_rdpInputHwnd == IntPtr.Zero || !Native.IsWindow(_rdpInputHwnd))
                _rdpInputHwnd = FindRdpInputWindow();
            if (_rdpInputHwnd != IntPtr.Zero)
            {
                if (Native.IsWindowEnabled(_rdpInputHwnd)) Native.EnableWindow(_rdpInputHwnd, false);
            }
            else
            {
                try { if (_rdp.Enabled) _rdp.Enabled = false; } catch { }
            }
        }

        private void TrackHostForeground()
        {
            IntPtr fg = Native.GetForegroundWindow();
            if (fg == IntPtr.Zero || fg == Handle) return;
            uint pid;
            Native.GetWindowThreadProcessId(fg, out pid);
            if (pid == 0 || pid == (uint)Process.GetCurrentProcess().Id) return;
            if (!Native.IsWindow(fg) || !Native.IsWindowVisible(fg)) return;
            _lastHostHwnd = fg;
        }

        private void ReturnFocusToHost()
        {
            IntPtr target = _lastHostHwnd;
            if (target == IntPtr.Zero || target == Handle || !Native.IsWindow(target) ||
                !Native.IsWindowVisible(target) || Native.IsIconic(target))
                target = Native.GetShellWindow();
            if (target == IntPtr.Zero) return;
            if (Native.IsIconic(target)) Native.ShowWindow(target, 9); // SW_RESTORE
            Native.SetForegroundWindow(target);
            if (Native.GetForegroundWindow() != target) Native.SwitchToThisWindow(target, true);
            Log("return focus to host: target=" + target + " foreground=" + Native.GetForegroundWindow());
        }

        // 观看模式下：本程序自己的菜单/对话框关闭后，如果焦点落回了本窗口，就还给主会话（避免主会话键盘被本窗口吞掉）
        private void ReturnHostFocusIfWatch()
        {
            if (_controlMode || !_connected || !_loggedOn || _closing) return;
            if (Native.GetForegroundWindow() != Handle) return;
            ReturnFocusToHost();
            MaintainInputState();
        }

        private void ApplyClip(Native.RECT r)
        {
            if (r.Right <= r.Left || r.Bottom <= r.Top) { ReleaseClip(); return; }
            Native.RECT cur;
            bool haveCur = Native.GetClipCursor(out cur);
            bool sameActual = haveCur && cur.Left == r.Left && cur.Top == r.Top && cur.Right == r.Right && cur.Bottom == r.Bottom;
            bool sameWanted = _clipActive && _clipRect.Left == r.Left && _clipRect.Top == r.Top &&
                _clipRect.Right == r.Right && _clipRect.Bottom == r.Bottom;
            if (sameActual && sameWanted) return;
            if (Native.ClipCursor(ref r))
            {
                _clipActive = true;
                _clipRect = r;
                SaveClipState(r);
                if (!sameActual && Environment.TickCount - _lastClipLogTick > 700)
                {
                    _lastClipLogTick = Environment.TickCount;
                    Log("cursor clip = " + r.Left + "," + r.Top + "," + r.Right + "," + r.Bottom);
                }
            }
        }

        private void SaveClipState(Native.RECT r)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_clipStatePath));
                File.WriteAllText(_clipStatePath, r.Left + "," + r.Top + "," + r.Right + "," + r.Bottom);
            }
            catch { }
        }

        private void ClearClipState()
        {
            try { if (File.Exists(_clipStatePath)) File.Delete(_clipStatePath); } catch { }
        }

        // 上次程序被强杀/崩溃时可能留下它设置的鼠标锁；启动时如果当前裁剪正好是上次记录的那个矩形，就释放它。
        // 只认自己记录的矩形，不会误放其它远程软件（如其它远程控制软件）的鼠标锁定。
        private void RecoverStaleClip()
        {
            try
            {
                if (!File.Exists(_clipStatePath)) return;
                string text = File.ReadAllText(_clipStatePath).Trim();
                string[] p = text.Split(',');
                if (p.Length == 4)
                {
                    Native.RECT saved;
                    saved.Left = int.Parse(p[0]); saved.Top = int.Parse(p[1]);
                    saved.Right = int.Parse(p[2]); saved.Bottom = int.Parse(p[3]);
                    Native.RECT cur;
                    if (Native.GetClipCursor(out cur) && SameRect(cur, saved))
                    {
                        Native.ClipCursorNull(IntPtr.Zero);
                        Log("recovered stale cursor clip from previous run: " + text);
                    }
                }
                File.Delete(_clipStatePath);
            }
            catch (Exception ex) { Log("recover stale clip failed: " + ex.Message); }
        }

        private static bool SameRect(Native.RECT a, Native.RECT b)
        {
            return a.Left == b.Left && a.Top == b.Top && a.Right == b.Right && a.Bottom == b.Bottom;
        }

        // RDP 控件区域内是否有一个极小的光标裁剪（RDP 相对鼠标模式的典型表现）
        private bool HasTinyClipInsideWindow(Native.RECT cur)
        {
            int w = cur.Right - cur.Left, h = cur.Bottom - cur.Top;
            if (w <= 0 || h <= 0 || w > 16 || h > 16) return false;
            IntPtr refHwnd = (_rdp != null && _rdp.IsHandleCreated) ? _rdp.Handle : Handle;
            Native.RECT fr;
            if (!Native.GetWindowRect(refHwnd, out fr)) return false;
            int cx = (cur.Left + cur.Right) / 2, cy = (cur.Top + cur.Bottom) / 2;
            return cx >= fr.Left && cx < fr.Right && cy >= fr.Top && cy < fr.Bottom;
        }

        // RDP 控制自己处于“相对鼠标捕获”时（子会话里的游戏/程序抓住了鼠标）：
        // 它会隐藏主机光标并把裁剪设成 RDP 区域内的极小矩形。这时不要用我们的窗口裁剪去覆盖它，否则会破坏游戏鼠标视角。
        private bool RdpMouseCaptured()
        {
            if (_rdp == null) return false;
            IntPtr cap = Native.GetCapture();
            if (cap != IntPtr.Zero && (cap == _rdp.Handle || Native.IsChild(_rdp.Handle, cap)))
            {
                _rdpRelativeSeen = true;
                return true;
            }
            Native.RECT cur;
            if (Native.GetClipCursor(out cur) && HasTinyClipInsideWindow(cur))
            {
                _rdpRelativeSeen = true;
                return true;
            }
            return false;
        }

        // 只释放“自己记录的裁剪矩形”（光标锁定矩形存在 cursor-clip.txt 里），任何时刻调用都安全；
        // 如果当前裁剪不是自己的矩形（例如别的程序抢了鼠标捕获），不去动它。
        private void ReleaseClip()
        {
            if (_clipActive)
            {
                Native.RECT cur;
                if (Native.GetClipCursor(out cur) && SameRect(cur, _clipRect))
                {
                    Native.ClipCursorNull(IntPtr.Zero);
                    Log("cursor clip released");
                }
                _clipActive = false;
            }
            ClearClipState();
        }

        // 额外释放 RDP 相对鼠标模式留下的“RDP 区域内极小裁剪”：
        // - 本窗口是前台窗口时，只要裁剪在 RDP 区域内就认；
        // - 本窗口不在前台时，只有本次连接期间确实见过 RDP 相对捕获（_rdpRelativeSeen）才认，
        //   避免误放其它远程软件控制另一台电脑时的鼠标捕获。
        private void ReleaseRdpClip()
        {
            ReleaseClip();
            bool fg = Native.GetForegroundWindow() == Handle;
            if (!fg && !_rdpRelativeSeen) return;
            Native.RECT cur;
            if (Native.GetClipCursor(out cur) && HasTinyClipInsideWindow(cur))
            {
                Native.ClipCursorNull(IntPtr.Zero);
                ClearClipState();
                Log("RDP relative-mouse clip released");
            }
        }

        private void RefreshClip()
        {
            if (!_controlMode || !_connected || !_loggedOn || _rdp == null)
            {
                ReleaseClip();
                return;
            }
            if (!Visible || WindowState == FormWindowState.Minimized || Native.GetForegroundWindow() != Handle)
            {
                ReleaseClip();
                return;
            }
            if (RdpMouseCaptured()) return; // RDP 自己管光标（相对移动），不要覆盖
            // 操纵模式（在虚拟桌面里操作/游戏时）：鼠标只锁在远程画面（客户区）里——
            // 碰不到标题栏、缩放边框，也碰不到控制中心悬浮球（悬浮球在操纵模式下隐藏且不响应，切回观看模式可用）。
            // 全屏/无边框时客户区 = 整屏。
            Rectangle clip = RectangleToScreen(ClientRectangle);
            // 只裁剪到屏幕可见部分：窗口被拖到屏幕外时不要把光标困在屏幕外
            Rectangle vis = Rectangle.Intersect(clip, SystemInformation.VirtualScreen);
            if (vis.Width < 80 || vis.Height < 60) { ReleaseClip(); return; }
            Native.RECT r;
            r.Left = vis.Left; r.Top = vis.Top; r.Right = vis.Right; r.Bottom = vis.Bottom;
            ApplyClip(r);
        }

        // 每 250ms 由 _poll 调用：保证操纵模式下焦点/鼠标锁在子会话；观看模式下输入不落到子会话
        private void MaintainInputState()
        {
            TrackHostForeground();
            if (_rdp == null || !_connected || !_loggedOn)
            {
                ReleaseClip();
                return;
            }
            if (_rdpInputHwnd == IntPtr.Zero || !Native.IsWindow(_rdpInputHwnd))
                _rdpInputHwnd = FindRdpInputWindow();
            bool formActive = Visible && WindowState != FormWindowState.Minimized && Native.GetForegroundWindow() == Handle;
            if (_controlMode)
            {
                if (_rdpInputHwnd != IntPtr.Zero && !Native.IsWindowEnabled(_rdpInputHwnd))
                    Native.EnableWindow(_rdpInputHwnd, true);
                if (Environment.TickCount - _kbHookTick > 500) { EnsureKeyboardHook(); _kbHookTick = Environment.TickCount; }
                if (formActive)
                {
                    EnsureChildFocus();
                    RefreshClip();
                }
                else ReleaseRdpClip();
            }
            else
            {
                ReleaseRdpClip();
                if (_rdpInputHwnd != IntPtr.Zero && Native.IsWindow(_rdpInputHwnd) && Native.IsWindowEnabled(_rdpInputHwnd))
                {
                    if (Native.GetFocus() == _rdpInputHwnd) Native.SetFocus(Handle);
                    Native.EnableWindow(_rdpInputHwnd, false);
                }
            }
        }

        private void ResetInputStateAfterDisconnect()
        {
            RemoveKeyboardHook();
            ReleaseRdpClip();
            SetNoActivate(false);
            _controlMode = true;
            UpdateModeUi();
            _activeChildSessionId = 0;
            _rdpRelativeSeen = false;
            if (_rdp != null && _rdpInputHwnd != IntPtr.Zero && Native.IsWindow(_rdpInputHwnd) &&
                !Native.IsWindowEnabled(_rdpInputHwnd))
                Native.EnableWindow(_rdpInputHwnd, true);
            _rdpInputHwnd = IntPtr.Zero;
            Text = "洪宰妙妙屋 " + AppVersionText;
            _menuOpen = false;
            _ccShowUntil = 0;
            UpdateControlCenterButton();
        }

        internal static readonly string[] HotkeyActionNames = new string[] { "切换 操纵 / 观看模式", "显示 / 隐藏窗口", "全屏切换", "断开连接" };
        private static readonly int[] HotkeyActionIds = new int[] { HotkeyIdMode, HotkeyIdShow, HotkeyIdFull, HotkeyIdDisconnect };

        private Hotkey[] CurrentHotkeys()
        {
            return new Hotkey[] { _hkMode, _hkShow, _hkFull, _hkDisc };
        }

        private void SaveHotkeys()
        {
            _settings.HotkeyMode = HotkeyUtil.Format(_hkMode);
            _settings.HotkeyShow = HotkeyUtil.Format(_hkShow);
            _settings.HotkeyFull = HotkeyUtil.Format(_hkFull);
            _settings.HotkeyDisconnect = HotkeyUtil.Format(_hkDisc);
            _settings.Save();
        }

        private void RegisterHotkeys()
        {
            UnregisterHotkeys();
            if (!_settings.HotkeyEnable || _selftestDir != null || _hotkeyCapture) return;
            Hotkey[] hks = CurrentHotkeys();
            bool[] ok = new bool[4];
            for (int i = 0; i < 4; i++)
            {
                _hkConflict[i] = null;
                string sys = HotkeyUtil.SystemConflictReason(hks[i]);
                if (sys != null) { _hkConflict[i] = "系统热键：" + sys; ok[i] = false; continue; }
                bool r = Native.RegisterHotKey(Handle, HotkeyActionIds[i], hks[i].Mods | HotkeyUtil.MOD_NOREPEAT, (uint)hks[i].Vk);
                ok[i] = r;
                if (!r) _hkConflict[i] = "被其它程序占用";
            }
            _hotkeysRegistered = ok[0] || ok[1] || ok[2] || ok[3];
            Log("hotkeys registered: mode=" + ok[0] + "(" + HotkeyUtil.Format(hks[0]) + ") show=" + ok[1] + "(" + HotkeyUtil.Format(hks[1]) + ") full=" + ok[2] + "(" + HotkeyUtil.Format(hks[2]) + ") disconnect=" + ok[3] + "(" + HotkeyUtil.Format(hks[3]) + ")");
            string bad = "";
            for (int i = 0; i < 4; i++)
            {
                if (ok[i]) continue;
                if (bad.Length > 0) bad += "；";
                bad += HotkeyUtil.Format(hks[i]) + "（" + HotkeyActionNames[i] + "）：" + (_hkConflict[i] ?? "注册失败");
            }
            if (bad.Length > 0)
                SetStatus("快捷键冲突：" + bad + "。可在“设置 → 键盘”里更换。", true);
        }

        private void UnregisterHotkeys()
        {
            try
            {
                if (IsHandleCreated)
                {
                    Native.UnregisterHotKey(Handle, HotkeyIdShow);
                    Native.UnregisterHotKey(Handle, HotkeyIdFull);
                    Native.UnregisterHotKey(Handle, HotkeyIdDisconnect);
                    Native.UnregisterHotKey(Handle, HotkeyIdMode);
                }
            }
            catch { }
            _hotkeysRegistered = false;
        }

        // ===== 低层键盘钩子：子会话聚焦时 RDP ActiveX 会吞掉全局热键 =====
        // RDP 的 KeyboardHookMode=1 会在它拿到焦点时装低层键盘钩子并截走所有按键，
        // 导致 RegisterHotKey 注册的 Alt+Shift+V / Ctrl+Alt+Shift+H/F/Q 在操纵模式下收不到。
        // 低层钩子“后安装的先被调用”：本程序在焦点进入子会话之后再装自己的钩子，就能先拿到这些热键并吞掉字母键。
        // 观看模式 / 未连接时不拦截，交回给 RegisterHotKey 处理，不会误触子会话。

        private static IntPtr KeyboardHookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                if (nCode >= 0 && _kbOwner != null && _kbOwner.HookKey(wParam, lParam))
                    return (IntPtr)1;
            }
            catch { }
            return Native.CallNextHookEx(_kbHook, nCode, wParam, lParam);
        }

        private void EnsureKeyboardHook()
        {
            if (_selftestDir != null || !_settings.HotkeyEnable || _closing) return;
            if (_kbHook != IntPtr.Zero)
            {
                Native.UnhookWindowsHookEx(_kbHook);
                _kbHook = IntPtr.Zero;
            }
            if (_kbProc == null) _kbProc = KeyboardHookProc;
            IntPtr h = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, _kbProc, Native.GetModuleHandle(null), 0);
            if (h == IntPtr.Zero) Log("low-level keyboard hook failed: " + Marshal.GetLastWin32Error());
            else _kbHook = h;
        }
        private void RemoveKeyboardHook()
        {
            if (_kbHook != IntPtr.Zero)
            {
                try { Native.UnhookWindowsHookEx(_kbHook); } catch { }
                _kbHook = IntPtr.Zero;
            }
        }

        private static bool IsKeyDown(int vk)
        {
            return (Native.GetAsyncKeyState(vk) & 0x8000) != 0;
        }

        private bool HookKey(IntPtr wParam, IntPtr lParam)
        {
            if (!_controlMode || !_connected || !_loggedOn || _rdp == null || _closing) return false;
            if (!_settings.HotkeyEnable || _hotkeyCapture) return false;
            int msg = wParam.ToInt32();
            bool down = msg == 0x0100 || msg == 0x0104;   // WM_KEYDOWN / WM_SYSKEYDOWN
            bool up = msg == 0x0101 || msg == 0x0105;     // WM_KEYUP / WM_SYSKEYUP
            if (!down && !up) return false;
            Native.KBDLLHOOKSTRUCT k = (Native.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Native.KBDLLHOOKSTRUCT));
            int vk = (int)k.vkCode;
            bool inRange = vk >= 0 && vk < _swallowVks.Length;
            if (up)
            {
                if (inRange && _swallowVks[vk]) { _swallowVks[vk] = false; return true; }
                return false;
            }
            bool alt = IsKeyDown(0x12), shift = IsKeyDown(0x10), ctrl = IsKeyDown(0x11);
            uint mods = 0;
            if (ctrl) mods |= HotkeyUtil.MOD_CONTROL;
            if (alt) mods |= HotkeyUtil.MOD_ALT;
            if (shift) mods |= HotkeyUtil.MOD_SHIFT;
            Hotkey[] hks = CurrentHotkeys();
            for (int i = 0; i < 4; i++)
            {
                Hotkey hk = hks[i];
                if (hk == null) continue;
                if (hk.Vk != vk || hk.Mods != mods) continue;
                if (inRange)
                {
                    if (_swallowVks[vk]) return true; // 自动重复：吞掉，不重复触发
                    _swallowVks[vk] = true;
                }
                Native.PostMessage(Handle, 0x0312, (IntPtr)HotkeyActionIds[i], IntPtr.Zero);
                return true;
            }
            return false;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_mouseBridge != null) _mouseBridge.Attach(Handle);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _mouseBridge != null)
            {
                try { _mouseBridge.Dispose(); } catch { }
                _mouseBridge = null;
            }
            base.Dispose(disposing);
        }

        // 只有操纵模式 + 桌面窗口在前台 + 鼠标在画面里时才把相对位移转发给虚拟桌面里的助手
        private bool ShouldForwardRawMouse()
        {
            try
            {
                if (_closing || _mouseBridge == null || _settings == null || !_settings.MouseBridge) return false;
                if (_selftestDir != null) return false;
                if (!_controlMode || !_connected || !_loggedOn || _rdp == null) return false;
                if (!Visible || WindowState == FormWindowState.Minimized) return false;
                if (_menuOpen) return false;
                if (Native.GetForegroundWindow() != Handle) return false;
                Point c = PointToClient(Cursor.Position);
                if (c.X < 0 || c.Y < 0 || c.X >= ClientSize.Width || c.Y >= ClientSize.Height) return false;
                return true;
            }
            catch { return false; }
        }

        private void EnsureMouseBridge()
        {
            if (_selftestDir != null || _settings == null) return;
            string exe = Application.ExecutablePath;
            try
            {
                if (_settings.MouseBridge)
                {
                    MouseBridgeSetup.RemoveLegacyAutostart();
                    bool changed = MouseBridgeSetup.EnsureAutostart(exe);
                    if (changed) Log("mouse bridge: autostart enabled (HKCU Run -> " + exe + " --mouse-bridge)");
                }
                else
                {
                    if (MouseBridgeSetup.RemoveAutostart()) Log("mouse bridge: autostart removed");
                }
            }
            catch (Exception ex) { Log("mouse bridge autostart failed: " + ex.Message); }
        }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x00FF && _mouseBridge != null)
            {
                _mouseBridge.OnRawInput(m.LParam);
            }
            if (m.Msg == 0x0312)
            {
                int id = m.WParam.ToInt32();
                if (id == HotkeyIdShow) { ToggleShowHide(); return; }
                if (id == HotkeyIdFull) { ToggleFullscreen(); return; }
                if (id == HotkeyIdDisconnect) { DisconnectFromUi(); return; }
                if (id == HotkeyIdMode) { ToggleMode(); return; }
            }
            if (m.Msg == WmMouseActivate && _connected && _loggedOn && !_controlMode)
            {
                // 观看模式：点虚拟桌面窗口不激活它，主会话当前窗口的键盘焦点不被抢走
                m.Result = (IntPtr)MaNoActivate;
                return;
            }
            base.WndProc(ref m);
        }

        internal int ChildVolume
        {
            get { return _settings.ChildVolume; }
        }

        // 控制中心音量条：发 VK_VOLUME_DOWN/UP 按键到子会话（虚拟桌面的“远程音频”音量）。
        // 先把音量按到 0（52 次 × 2%），再按目标值 / 2% 次上调，得到准确的绝对音量。
        internal void SetChildVolume(int percent)
        {
            if (_closing || !_connected || !_loggedOn || _rdp == null) return;
            if (percent < 0) percent = 0;
            if (percent > 100) percent = 100;
            _settings.ChildVolume = percent;
            _settings.Save();
            try
            {
                bool wasWatch = !_controlMode;
                if (!Visible) Show();
                if (WindowState == FormWindowState.Minimized) WindowState = _fullscreenOn ? FormWindowState.Maximized : FormWindowState.Normal;
                LayoutViewer();
                if (wasWatch) SetNoActivate(false);
                Activate();
                FocusChildSession();
                Application.DoEvents();
                int down = 52;
                int up = (int)Math.Round(percent / 2.0);
                System.Threading.Thread t = new System.Threading.Thread(delegate()
                {
                    try
                    {
                        for (int i = 0; i < down; i++)
                        {
                            Native.keybd_event(0xAE, 0, 0, UIntPtr.Zero);
                            Native.keybd_event(0xAE, 0, 2, UIntPtr.Zero);
                            System.Threading.Thread.Sleep(12);
                        }
                        for (int i = 0; i < up; i++)
                        {
                            Native.keybd_event(0xAF, 0, 0, UIntPtr.Zero);
                            Native.keybd_event(0xAF, 0, 2, UIntPtr.Zero);
                            System.Threading.Thread.Sleep(12);
                        }
                    }
                    catch { }
                });
                t.IsBackground = true;
                t.Start();
                int until = Environment.TickCount + 4000;
                while (t.IsAlive && Environment.TickCount < until)
                {
                    Application.DoEvents();
                    System.Threading.Thread.Sleep(8);
                }
                if (wasWatch)
                {
                    DisableRdpInput();
                    SetNoActivate(true);
                    ReturnFocusToHost();
                }
                else FocusChildSession();
                Log("child volume set to " + percent + "% (down=" + down + " up=" + up + " watch=" + wasWatch + ")");
            }
            catch (Exception ex) { Log("set child volume failed: " + ex.Message); }
        }

        internal void ToggleChildMute()
        {
            if (_closing || !_connected || !_loggedOn || _rdp == null) return;
            try
            {
                bool wasWatch = !_controlMode;
                if (!Visible) Show();
                if (WindowState == FormWindowState.Minimized) WindowState = _fullscreenOn ? FormWindowState.Maximized : FormWindowState.Normal;
                LayoutViewer();
                if (wasWatch) SetNoActivate(false);
                Activate();
                FocusChildSession();
                Application.DoEvents();
                Native.keybd_event(0xAD, 0, 0, UIntPtr.Zero);
                System.Threading.Thread.Sleep(40);
                Native.keybd_event(0xAD, 0, 2, UIntPtr.Zero);
                System.Threading.Thread.Sleep(60);
                if (wasWatch)
                {
                    DisableRdpInput();
                    SetNoActivate(true);
                    ReturnFocusToHost();
                }
                else FocusChildSession();
                Log("child mute toggled (watch=" + wasWatch + ")");
            }
            catch (Exception ex) { Log("toggle child mute failed: " + ex.Message); }
        }

        private void SendCtrlAltDel()
        {
            if (!_connected || !_loggedOn || _rdp == null)
            {
                SetStatus("尚未连接，无法发送 Ctrl+Alt+Del。", true);
                return;
            }
            try
            {
                bool wasWatch = !_controlMode;
                if (!Visible) Show();
                if (WindowState == FormWindowState.Minimized) WindowState = _fullscreenOn ? FormWindowState.Maximized : FormWindowState.Normal;
                LayoutViewer();
                Activate();
                FocusChildSession();
                Application.DoEvents();
                Native.keybd_event(0x11, 0, 0, UIntPtr.Zero); // Ctrl
                Native.keybd_event(0x12, 0, 0, UIntPtr.Zero); // Alt
                Native.keybd_event(0x23, 0, 0, UIntPtr.Zero); // End
                System.Threading.Thread.Sleep(80);
                Native.keybd_event(0x23, 0, 2, UIntPtr.Zero);
                Native.keybd_event(0x12, 0, 2, UIntPtr.Zero);
                Native.keybd_event(0x11, 0, 2, UIntPtr.Zero);
                Log("sent Ctrl+Alt+End");
                if (wasWatch)
                {
                    DisableRdpInput();
                    ReturnFocusToHost();
                }
                else FocusChildSession();
                SetStatus("已发送 Ctrl+Alt+Del。", false);
            }
            catch (Exception ex)
            {
                Log("send Ctrl+Alt+Del failed: " + ex.Message);
                SetStatus("发送 Ctrl+Alt+Del 失败：" + ex.Message, true);
            }
        }

        private void ToggleChromeCompat()
        {
            bool enable = !_settings.ChromeCompat;
            _settings.ChromeCompat = enable;
            _settings.Save();
            if (!enable)
            {
                RestoreShortcutsUi();
                _settings.ChromeCompat = false;
                _settings.Save();
                return;
            }
            string msg = ShortcutCompat.Apply();
            Log("chrome compat True: " + msg);
            SetStatus(msg + " 重新连接子会话后生效。", false);
            MessageBox.Show(this, msg + "\r\n\r\n重新连接子会话后，子会话里点击 Chrome/Edge 图标就会以独立配置启动。", "浏览器兼容", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private int RunElevatedSelf(string arguments)
        {
            ProcessStartInfo psi = new ProcessStartInfo(Application.ExecutablePath, arguments);
            psi.UseShellExecute = true;
            psi.Verb = "runas";
            psi.WindowStyle = ProcessWindowStyle.Hidden;
            Process p = Process.Start(psi);
            if (p == null) return -1;
            p.WaitForExit();
            return p.ExitCode;
        }

        private void PromptElevatedShortcuts()
        {
            if (!ShortcutCompat.NeedsElevation())
            {
                SetStatus("Chrome/Edge 快捷方式已经全部兼容。", false);
                return;
            }
            if (MessageBox.Show(this, "Chrome/Edge 的公共桌面/开始菜单快捷方式位于 C:\\Users\\Public\\Desktop 或 ProgramData，普通权限无法改写。\r\n\r\n" +
                "点击“是”将弹出 UAC 请求管理员权限，只改写这些 Chrome/Edge 快捷方式；原值会备份，可在“设置 → 兼容与性能”中恢复。\r\n" +
                "不改写后，子会话里点击公共桌面的 Chrome/Edge 图标仍会没有反应。现在修复吗？", "修复 Chrome/Edge 快捷方式", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                Log("elevated shortcut fix declined by user");
                SetStatus("公共 Chrome/Edge 快捷方式尚未修复；可在“设置 → 兼容与性能”中再次修复。", true);
                return;
            }
            try
            {
                int code = RunElevatedSelf("--apply-shortcuts");
                string msg = ShortcutCompat.NeedsElevation() ? "仍有公共快捷方式未修复（UAC 被取消？）。" : "公共 Chrome/Edge 快捷方式已修复，子会话重新连接后生效。";
                Log("elevated apply shortcuts exit=" + code + " remaining=" + ShortcutCompat.NeedsElevation());
                SetStatus(msg, ShortcutCompat.NeedsElevation());
            }
            catch (Win32Exception ex)
            {
                Log("elevated shortcut fix canceled/failed: " + ex.Message);
                SetStatus("需要管理员批准才能修复公共 Chrome/Edge 快捷方式（UAC 已取消）。", true);
            }
            catch (Exception ex)
            {
                Log("elevated shortcut fix failed: " + ex);
                SetStatus("修复公共 Chrome/Edge 快捷方式失败：" + ex.Message, true);
            }
        }

        private void RestoreShortcutsUi()
        {
            _settings.ChromeCompat = false;
            _settings.Save();
            string m = ShortcutCompat.Restore();
            if (ShortcutCompat.BackupExists)
            {
                if (MessageBox.Show(this, m + "\r\n\r\n部分公共快捷方式需要管理员权限才能恢复，是否现在弹出 UAC 请求管理员权限？", "恢复浏览器快捷方式", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    try
                    {
                        int code = RunElevatedSelf("--restore-shortcuts");
                        m = ShortcutCompat.BackupExists ? "仍有公共快捷方式未恢复（UAC 被取消？）。" : "已恢复全部浏览器快捷方式。";
                        Log("elevated restore shortcuts exit=" + code + " backupExists=" + ShortcutCompat.BackupExists);
                    }
                    catch (Win32Exception ex) { m = "需要管理员批准才能恢复公共快捷方式（UAC 已取消）。"; Log("elevated restore canceled: " + ex.Message); }
                    catch (Exception ex) { m = "恢复公共快捷方式失败：" + ex.Message; Log("elevated restore failed: " + ex); }
                }
            }
            Log("chrome restore: " + m);
            SetStatus(m, false);
            MessageBox.Show(this, m, "兼容设置", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ToggleGameElevate()
        {
            _settings.GameElevate = !_settings.GameElevate;
            _settings.Save();
            string msg = _settings.GameElevate ? GameLauncherCompat.Apply() : GameLauncherCompat.Restore();
            Log("game elevate " + _settings.GameElevate + ": " + msg);
            SetStatus(msg + (_settings.GameElevate ? " 双击游戏启动器时会请求 UAC，请点“是”。" : ""), false);
            MessageBox.Show(this, msg + (_settings.GameElevate ? "\r\n\r\n以后在子会话（或主机）双击桌面上的游戏启动器快捷方式时，会先弹出 UAC 提权；点“是”后启动器以管理员身份运行，游戏才能正常联机。\r\n\r\n当前已运行的游戏不受影响，下次启动生效。" : ""), "游戏启动器兼容", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void RunPerformanceSetup()
        {
            string script = Path.Combine(Application.StartupPath, "scripts", "setup-performance.ps1");
            if (!File.Exists(script))
            {
                SetStatus("未找到性能设置脚本：" + script, true);
                return;
            }
            if (MessageBox.Show(this, "将请求管理员权限，并设置 Windows 10 子会话性能相关注册表项：\r\n" +
                "• bEnumerateHWBeforeSW = 1（远程会话优先使用硬件显卡）\r\n" +
                "• DWMFRAMEINTERVAL = 8（子会话帧间隔约 125fps）\r\n" +
                "• RemoteDesktop_SuppressWhenMinimized = 2\r\n\r\n" +
                "原值会备份，可再次运行脚本加 -Undo 恢复。继续吗？", "Windows 10 性能设置", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -File \"" + script + "\"");
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                Process p = Process.Start(psi);
                if (p != null) p.WaitForExit();
                if (p != null && p.ExitCode == 0)
                {
                    Log("performance setup script finished");
                    SetStatus("性能设置已执行；请断开并重新连接子会话（必要时重启 Windows）后生效。", false);
                    MessageBox.Show(this, "性能设置已执行。\r\n请断开并重新连接子会话；如果画面仍不够流畅，重启一次 Windows。", "性能设置", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else SetStatus("性能设置脚本未成功完成（退出码 " + (p == null ? "?" : p.ExitCode.ToString()) + "）。", true);
            }
            catch (Win32Exception ex)
            {
                Log("performance setup canceled/failed: " + ex.Message);
                SetStatus("性能设置需要管理员批准（已取消或失败）。", true);
            }
            catch (Exception ex)
            {
                Log("performance setup failed: " + ex);
                SetStatus("性能设置失败：" + ex.Message, true);
            }
        }

        private void OpenGuide()
        {
            try
            {
                using (GuideForm g = new GuideForm())
                {
                    if (_settingsForm != null && !_settingsForm.IsDisposed && _settingsForm.Visible) g.ShowDialog(_settingsForm);
                    else if (Home != null && Home.Visible) g.ShowDialog(Home);
                    else g.ShowDialog(this);
                }
                if (!_controlMode && _connected && _loggedOn)
                {
                    try { ReturnFocusToHost(); } catch { }
                }
            }
            catch (Exception ex) { SetStatus("打开说明失败：" + ex.Message, true); }
        }

        private void ToggleFullscreen()
        {
            if (_closing) return;
            if (!_fullscreenOn)
            {
                if (!_connected || !_loggedOn) return;
                _oldBorder = FormBorderStyle;
                _oldState = WindowState;
                _fullscreenOn = true;
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Maximized;
                LayoutViewer();
                _ccShowUntil = 0;
                UpdateControlCenterButton();
                if (_fsHint != null) _fsHint.Visible = false;
            }
            else
            {
                _fullscreenOn = false;
                if (_fsHint != null) _fsHint.Visible = false;
                FormBorderStyle = _oldBorder;
                WindowState = _oldState;
                LayoutViewer();
                _ccShowUntil = unchecked(Environment.TickCount + 2000);
                UpdateControlCenterButton();
            }
            if (_connected && _loggedOn && !_closing)
            {
                BeginInvoke(new MethodInvoker(delegate
                {
                    if (_closing) return;
                    if (_connected && _loggedOn && _controlMode)
                    {
                        Activate();
                        FocusChildSession();
                    }
                    MaintainInputState();
                    RefreshClip();
                }));
            }
        }

        // 全屏时鼠标移到屏幕最上沿才显示的“退出全屏”提示（平时隐藏、不遮挡画面）
        private void UpdateFullscreenHint()
        {
            if (_fsHint == null) return;
            if (!_fullscreenOn || !_connected || !_loggedOn)
            {
                if (_fsHint.Visible) _fsHint.Visible = false;
                return;
            }
            Native.POINT p;
            if (!Native.GetCursorPos(out p)) { if (_fsHint.Visible) _fsHint.Visible = false; return; }
            Rectangle scr = Screen.FromControl(this).Bounds;
            bool overHint = _fsHint.Visible && _fsHint.Bounds.Contains(PointToClient(new Point(p.X, p.Y)));
            bool atTop = p.Y <= scr.Top + 2 && p.X >= scr.Left && p.X < scr.Right;
            bool show = atTop || overHint;
            if (show)
            {
                Point loc = new Point((ClientSize.Width - _fsHint.Width) / 2, 8);
                if (_fsHint.Location != loc) _fsHint.Location = loc;
                if (!_fsHint.Visible) { _fsHint.Visible = true; _fsHint.BringToFront(); }
            }
            else if (_fsHint.Visible) _fsHint.Visible = false;
        }

        // “控制中心”按钮平时隐藏（不遮挡桌面）：鼠标移到桌面画面最上沿（顶部几像素）时显示 3.5 秒，
        // 悬浮球平时隐藏（不遮挡桌面）：鼠标移到窗口顶部（标题栏/画面上沿 8px 内）或右侧边缘时出现；
        // 鼠标停在球上保持显示；菜单打开期间保持显示；连接成功后短暂显示提示位置。全屏时同样可用。
        private void UpdateControlCenterButton()
        {
            if (_ccBtn == null) return;
            bool want = false;
            if (_connected && _loggedOn && Visible)
            {
                int now = Environment.TickCount;
                Native.POINT p;
                if (Native.GetCursorPos(out p))
                {
                    Point c = PointToClient(new Point(p.X, p.Y));
                    if (_ccBtn.Visible && _ccBtn.Bounds.Contains(c))
                    {
                        if (unchecked(_ccShowUntil - now) < 1200) _ccShowUntil = unchecked(now + 1200);
                    }
                    Rectangle vr = _viewer.Bounds;
                    bool topBand = c.Y >= -40 && c.Y <= vr.Top + 8 && c.X >= vr.Left && c.X < vr.Right;
                    bool rightStrip = c.X >= vr.Right - 24 && c.X <= ClientSize.Width + 8 && c.Y >= vr.Top && c.Y < vr.Bottom;
                    if (topBand || rightStrip) _ccShowUntil = unchecked(now + 3500);
                }
                want = _menuOpen || unchecked(_ccShowUntil - now) > 0;
                // 操纵模式（在虚拟桌面里操作/游戏时）：悬浮球隐藏、不响应，避免鼠标顶到球上导致视角/操作失效；切回观看模式即可用
                if (_controlMode) want = false;
            }
            if (_ccBtn.Visible != want)
            {
                _ccBtn.Visible = want;
                if (want) _ccBtn.BringToFront();
            }
        }
        // 点击悬浮球：弹出菜单（当前模式 + 切换模式 / 全屏 / 设置 / 使用说明 / 断开连接）
        private void ShowControlCenter()
        {
            if (_closing || !_connected || !_loggedOn || _ccBtn == null) return;
            try
            {
                ControlCenterMenu m = new ControlCenterMenu(this, _controlMode, _fullscreenOn);
                Point bp = _ccBtn.PointToScreen(new Point(0, 0));
                Rectangle wa = Screen.FromControl(this).WorkingArea;
                int x = bp.X + _ccBtn.Width - m.Width;
                if (x < wa.Left) x = wa.Left;
                if (x + m.Width > wa.Right) x = wa.Right - m.Width;
                int y = bp.Y + _ccBtn.Height + 6;
                if (y + m.Height > wa.Bottom) y = bp.Y - m.Height - 6;
                if (y < wa.Top) y = wa.Top;
                m.Location = new Point(x, y);
                m.FormClosed += delegate
                {
                    _menuOpen = false;
                    _ccShowUntil = unchecked(Environment.TickCount + 900);
                    UpdateControlCenterButton();
                    // 观看模式下菜单关闭后把焦点还给主会话（设置/使用说明等对话框会自己抢回前台）
                    if (!_controlMode && _connected && _loggedOn)
                    {
                        try { ReturnFocusToHost(); } catch { }
                    }
                };
                _menuOpen = true;
                _ccShowUntil = unchecked(Environment.TickCount + 1500);
                UpdateControlCenterButton();
                m.Show(this);
                m.Activate();
                Log("control center opened");
            }
            catch (Exception ex) { Log("control center failed: " + ex); }
        }

        internal Hotkey ModeHotkey { get { return _hkMode; } }
        internal Hotkey FullscreenHotkey { get { return _hkFull; } }
        internal Hotkey DisconnectHotkey { get { return _hkDisc; } }
        internal void MenuToggleMode() { ToggleMode(); }
        internal void MenuToggleFullscreen() { ToggleFullscreen(); }
        internal void MenuOpenSettings() { ShowSettingsForm(this, Bounds); }
        internal void MenuOpenGuide() { OpenGuide(); }
        internal void MenuDisconnect() { DisconnectFromUi(); }

        internal string CloseAction
        {
            get { return _settings.CloseAction; }
            set { _settings.CloseAction = value ?? "ask"; _settings.Save(); Log("close action = " + _settings.CloseAction); }
        }

        internal string CloseViewerAction
        {
            get { return _settings.CloseViewerAction; }
            set { _settings.CloseViewerAction = value ?? "ask"; _settings.Save(); Log("close viewer action = " + _settings.CloseViewerAction); }
        }

        private void ChildForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!_appClosing && Home != null)
            {
                // 用户关闭虚拟桌面窗口：询问“最小化到通知栏（不断开）”还是“断开连接”；也可在设置里记住（closeViewerAction）
                e.Cancel = true;
                string preset = _settings.CloseViewerAction;
                if (preset == "minimize")
                {
                    Log("viewer close: minimize to tray (remembered)");
                    MinimizeViewerToTray(true);
                    return;
                }
                if (preset == "disconnect")
                {
                    Log("viewer close: disconnect (remembered)");
                    DisconnectFromUi();
                    return;
                }
                bool oldCapture = _hotkeyCapture;
                _hotkeyCapture = true;
                UnregisterHotkeys();
                try
                {
                    using (ViewerCloseDialog dlg = new ViewerCloseDialog())
                    {
                        if (dlg.ShowDialog(this) == DialogResult.OK)
                        {
                            if (dlg.Remember)
                            {
                                _settings.CloseViewerAction = dlg.Minimize ? "minimize" : "disconnect";
                                _settings.Save();
                                Log("close viewer action = " + _settings.CloseViewerAction);
                            }
                            if (dlg.Minimize)
                            {
                                Log("viewer close: minimize to tray");
                                MinimizeViewerToTray(true);
                            }
                            else
                            {
                                Log("viewer close: disconnect");
                                DisconnectFromUi();
                            }
                        }
                    }
                }
                catch (Exception ex) { Log("viewer close dialog failed: " + ex); }
                finally
                {
                    _hotkeyCapture = oldCapture;
                    if (!_closing && !_appClosing)
                    {
                        RegisterHotkeys();
                        BeginInvoke(new MethodInvoker(delegate { ReturnHostFocusIfWatch(); }));
                    }
                }
                return;
            }            _closing = true;
            if (_settingsForm != null && !_settingsForm.IsDisposed)
            {
                try { _settingsForm.Close(); } catch { }
            }
            RemoveKeyboardHook();
            ReleaseRdpClip();
            _pendingReconnect = false;
            _reconnectTimer.Stop();
            _poll.Stop();
            UnregisterHotkeys();
            DetachEvents();
            DisconnectChild(true);
        }
        private void AutoTimer_Tick(object sender, EventArgs e)
        {
            _autoTimer.Stop();
            StringBuilder r = new StringBuilder();
            try
            {
                Directory.CreateDirectory(_autoConnectDir);
                int state = -1;
                try { if (_ocx != null) state = (int)_ocx.Connected; } catch { }
                uint child = 0;
                try { Native.WTSGetChildSessionId(out child); } catch { }
                string png = Path.Combine(_autoConnectDir, "ui.png");
                TopMost = true;
                Activate();
                Application.DoEvents();
                System.Threading.Thread.Sleep(700);
                Application.DoEvents();
                Rectangle b = Bounds;
                using (Bitmap bmp = new Bitmap(Math.Max(1, b.Width), Math.Max(1, b.Height)))
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.CopyFromScreen(b.Location, Point.Empty, b.Size);
                    bmp.Save(png, System.Drawing.Imaging.ImageFormat.Png);
                }
                r.AppendLine("connected=" + _connected);
                r.AppendLine("state=" + state);
                r.AppendLine("child_session=" + ((child != 0 && child != 0xFFFFFFFFu) ? child.ToString() : "0"));
                r.AppendLine("disconnect_reason=" + _disconnectReason);
                r.AppendLine("status=" + _status.Text);
                r.AppendLine("placeholder=" + _placeholder.Text.Replace("\r\n", " | ").Replace("\n", " | "));
                r.AppendLine("rdp_control=" + (_rdp != null));
                bool en = false;
                bool enQuery = Native.WTSIsChildSessionsEnabled(out en);
                r.AppendLine("child_sessions_enabled=" + (enQuery && en));
                r.AppendLine("log=" + _logPath);
                r.AppendLine("screenshot=" + File.Exists(png));
                File.WriteAllText(Path.Combine(_autoConnectDir, "result.txt"), r.ToString(), new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                try { File.WriteAllText(Path.Combine(_autoConnectDir, "result.txt"), "EX " + ex, new UTF8Encoding(false)); } catch { }
            }
            Close();
        }

        private void StartSelfTest()
        {
            // called from Shown timer
        }

        private void SelfTestTimer_Tick(object sender, EventArgs e)
        {
            _selftestTimer.Stop();
            StringBuilder r = new StringBuilder();
            try
            {
                Directory.CreateDirectory(_selftestDir);
                TopMost = true;
                Activate();
                Application.DoEvents();
                System.Threading.Thread.Sleep(350);
                Application.DoEvents();
                bool enabled = false;
                try { Native.WTSIsChildSessionsEnabled(out enabled); } catch { }
                uint child = 0;
                try { Native.WTSGetChildSessionId(out child); } catch { }
                string png = Path.Combine(_selftestDir, "ui.png");
                Rectangle b = Bounds;
                using (Bitmap bmp = new Bitmap(Math.Max(1, b.Width), Math.Max(1, b.Height)))
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.CopyFromScreen(b.Location, Point.Empty, b.Size);
                    bmp.Save(png, System.Drawing.Imaging.ImageFormat.Png);
                }
                r.AppendLine("form_shown=True");
                r.AppendLine("title=" + Text);
                r.AppendLine("screenshot=" + File.Exists(png));
                r.AppendLine("child_sessions_enabled=" + enabled);
                r.AppendLine("existing_child_session=" + (IsChildSessionActive(child) ? child.ToString() : "0"));
                r.AppendLine("account=" + AccountName());
                r.AppendLine("rdp_control_available=" + (Type.GetTypeFromCLSID(new Guid("8B918B82-7985-4C24-89DF-C33AD2BBFBCD")) != null));
                r.AppendLine("wts_enable_call=" + Native.WTSEnableChildSessions(true));
                r.AppendLine("log=" + _logPath);
                File.WriteAllText(Path.Combine(_selftestDir, "result.txt"), r.ToString(), new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                try { File.WriteAllText(Path.Combine(_selftestDir, "result.txt"), "EX " + ex, new UTF8Encoding(false)); } catch { }
            }
            Close();
        }
    }

    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            ChildSettings.MigrateLegacyData();
            if (args.Length > 0 && string.Equals(args[0], "--browser", StringComparison.OrdinalIgnoreCase))
            {
                return BrowserLauncher.Run(args);
            }
            if (args.Length > 0 && string.Equals(args[0], "--mouse-bridge", StringComparison.OrdinalIgnoreCase))
            {
                return MouseBridgeHelper.Run();
            }
            if (args.Length > 0 && string.Equals(args[0], "--install-mouse-bridge", StringComparison.OrdinalIgnoreCase))
            {
                return MouseBridgeSetup.Setup("install");
            }
            if (args.Length > 0 && string.Equals(args[0], "--uninstall-mouse-bridge", StringComparison.OrdinalIgnoreCase))
            {
                return MouseBridgeSetup.Setup("uninstall");
            }
            if (args.Length > 0 && string.Equals(args[0], "--restore-shortcuts", StringComparison.OrdinalIgnoreCase))
            {
                string msg = ShortcutCompat.Restore();
                ChildLog.Write("CLI restore-shortcuts: " + msg);
                return 0;
            }
            if (args.Length > 0 && string.Equals(args[0], "--apply-shortcuts", StringComparison.OrdinalIgnoreCase))
            {
                string msg = ShortcutCompat.Apply();
                ChildLog.Write("CLI apply-shortcuts: " + msg);
                return 0;
            }
            if (args.Length > 0 && string.Equals(args[0], "--game-windowed", StringComparison.OrdinalIgnoreCase))
            {
                string msg = GameCompat.ApplyWindowed(1600, 900);
                ChildLog.Write("CLI game-windowed: " + msg);
                return 0;
            }
            if (args.Length > 0 && string.Equals(args[0], "--game-restore", StringComparison.OrdinalIgnoreCase))
            {
                string msg = GameCompat.Restore();
                ChildLog.Write("CLI game-restore: " + msg);
                return 0;
            }
            if (args.Length > 0 && string.Equals(args[0], "--apply-game-admin", StringComparison.OrdinalIgnoreCase))
            {
                string msg = GameLauncherCompat.Apply();
                ChildLog.Write("CLI apply-game-admin: " + msg);
                return 0;
            }
            if (args.Length > 0 && string.Equals(args[0], "--restore-game-admin", StringComparison.OrdinalIgnoreCase))
            {
                string msg = GameLauncherCompat.Restore();
                ChildLog.Write("CLI restore-game-admin: " + msg);
                return 0;
            }
            string selftest = null;
            string autoConnect = null;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "--selftest", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    selftest = args[i + 1];
                }
                else if (string.Equals(args[i], "--autoconnect", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    autoConnect = args[i + 1];
                }
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += delegate(object s, System.Threading.ThreadExceptionEventArgs e)
            {
                try { File.AppendAllText(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HZHouse", "HZHouse.log"), "UI exception: " + e.Exception + "\r\n"); } catch { }
            };
            if (selftest != null)
            {
                Application.Run(new ChildForm(selftest, null));
            }
            else if (autoConnect != null)
            {
                Application.Run(new ChildForm(null, autoConnect));
            }
            else
            {
                Application.Run(new HomeForm());
            }
            return 0;
        }
    }
}
