using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HZHouse
{
    // 主窗口（启动时的界面）：只显示“输入 Windows 密码 + 连接 + 设置/帮助”，
    // 连接成功后虚拟桌面在单独的窗口（ChildForm）里显示。
    internal sealed class HomeForm : Form
    {
        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private readonly ChildForm _viewer;
        private ModernInput _pw;
        private ToggleSwitch _remember;
        private PillButton _connectBtn, _showBtn, _disconnectBtn, _settingsBtn, _guideBtn;
        private Label _status;
        private bool _connecting;
        private bool _appClosing;
        private bool _exitConfirmed;
        private NotifyIcon _tray;
        private ContextMenuStrip _trayMenu;

        public HomeForm()
        {
            _viewer = new ChildForm(null, null);
            _viewer.Home = this;

            Text = "洪宰妙妙屋";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(740, 456);
            BackColor = UiKit.FormBg;
            Font = UiKit.UIFont(9.5f, FontStyle.Regular);
            KeyPreview = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            BuildUi();
            BuildTray();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
                return cp;
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            ApplyRoundRegion();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ApplyRoundRegion();
        }

        private void ApplyRoundRegion()
        {
            if (Width <= 0 || Height <= 0) return;
            using (GraphicsPath p = UiKit.RoundRect(new RectangleF(0, 0, Width, Height), 12f))
            {
                Region old = Region;
                Region = new Region(p);
                if (old != null) old.Dispose();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            UiKit.HiQ(e.Graphics);
            using (Pen pen = new Pen(Color.FromArgb(220, 226, 234), 1f))
            using (GraphicsPath p = UiKit.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), 12f))
                e.Graphics.DrawPath(pen, p);
        }

        private static string AccountName()
        {
            return Environment.MachineName + "\\" + Environment.UserName;
        }

        private void StartDrag()
        {
            ReleaseCapture();
            SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
        }

        private void AttachDrag(Control c)
        {
            c.MouseDown += delegate(object s, MouseEventArgs me)
            {
                if (me.Button == MouseButtons.Left) StartDrag();
            };
        }

        private static Label MakeLabel(string text, float size, FontStyle style, Color color)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = UiKit.UIFont(size, style);
            l.ForeColor = color;
            l.BackColor = Color.Transparent;
            l.AutoSize = true;
            return l;
        }

        private void BuildTray()
        {
            try
            {
                Icon ico = null;
                try { ico = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
                _tray = new NotifyIcon();
                _tray.Icon = ico != null ? ico : SystemIcons.Application;
                _tray.Text = "洪宰妙妙屋";
                _tray.Visible = true;
                _tray.DoubleClick += delegate { ShowLauncherFromTray(); };
                _trayMenu = new ContextMenuStrip();
                _trayMenu.Items.Add("显示主窗口", null, delegate { ShowLauncherFromTray(); });
                _trayMenu.Items.Add("显示远程桌面", null, delegate { ShowLauncherFromTray(); if (_viewer != null) _viewer.ShowViewerFromHome(); });
                _trayMenu.Items.Add(new ToolStripSeparator());
                _trayMenu.Items.Add("退出应用", null, delegate { ExitApp(); });
                _tray.ContextMenuStrip = _trayMenu;
            }
            catch { }
        }

        private void BuildUi()
        {
            Icon ico = null;
            try { ico = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            AppIconBox iconBox = new AppIconBox(ico, 24);
            iconBox.Location = new Point(22, 15);
            Controls.Add(iconBox);
            Label appName = MakeLabel("洪宰妙妙屋", 11f, FontStyle.Bold, UiKit.Text);
            appName.Location = new Point(56, 11);
            Controls.Add(appName);
            Label appVer = MakeLabel(_viewer.AppVersionText, 8.5f, FontStyle.Regular, UiKit.SubText);
            appVer.Location = new Point(56, 34);
            Controls.Add(appVer);
            AttachDrag(iconBox);
            AttachDrag(appName);
            AttachDrag(appVer);
            MinimizeButton min = new MinimizeButton();
            min.Location = new Point(ClientSize.Width - 84, 12);
            min.Click += delegate { WindowState = FormWindowState.Minimized; };
            Controls.Add(min);
            CloseButton close = new CloseButton();
            close.Location = new Point(ClientSize.Width - 46, 12);
            close.Click += delegate { Close(); };
            Controls.Add(close);
            this.MouseDown += delegate(object s, MouseEventArgs me)
            {
                if (me.Button == MouseButtons.Left && me.Y < 56) StartDrag();
            };

            // ---- 连接到虚拟桌面 ----
            ModernCard c1 = new ModernCard();
            c1.Location = new Point(32, 70);
            c1.Size = new Size(676, 228);
            Controls.Add(c1);
            GlyphBadge badge = new GlyphBadge("\uE7F4");
            badge.Location = new Point(20, 14);
            c1.Controls.Add(badge);
            Label t1 = MakeLabel("连接到虚拟桌面", 12f, FontStyle.Bold, UiKit.Text);
            t1.Location = new Point(64, 13);
            c1.Controls.Add(t1);
            Label s1 = MakeLabel("输入 Windows 登录密码，连接后打开虚拟桌面窗口", 8.5f, FontStyle.Regular, UiKit.SubText);
            s1.Location = new Point(64, 38);
            s1.MaximumSize = new Size(590, 0);
            c1.Controls.Add(s1);

            Label pl = MakeLabel("Windows 密码", 10f, FontStyle.Bold, UiKit.Text);
            pl.Location = new Point(20, 68);
            c1.Controls.Add(pl);
            _pw = new ModernInput(636, 42, true);
            _pw.Location = new Point(20, 92);
            _pw.Box.KeyDown += delegate(object s, KeyEventArgs ke)
            {
                if (ke.KeyCode == Keys.Enter) { ke.SuppressKeyPress = true; ConnectNow(); }
            };
            c1.Controls.Add(_pw);

            _remember = new ToggleSwitch();
            _remember.Location = new Point(20, 150);
            c1.Controls.Add(_remember);
            Label rl = MakeLabel("记住密码（加密保存在本机）", 9f, FontStyle.Regular, UiKit.SubText);
            rl.Location = new Point(74, 154);
            c1.Controls.Add(rl);

            _connectBtn = new PillButton("连接", PillButton.Style.Primary, 120, 40);
            _connectBtn.Location = new Point(636 - 120, 146);
            _connectBtn.Click += delegate { ConnectNow(); };
            c1.Controls.Add(_connectBtn);
            _showBtn = new PillButton("显示远程桌面", PillButton.Style.Soft, 140, 40);
            _showBtn.Location = new Point(636 - 140 - 84 - 8, 146);
            _showBtn.Click += delegate { _viewer.ShowViewerFromHome(); };
            c1.Controls.Add(_showBtn);
            _disconnectBtn = new PillButton("断开", PillButton.Style.Ghost, 84, 40);
            _disconnectBtn.Location = new Point(636 - 84, 146);
            _disconnectBtn.Click += delegate { _viewer.DisconnectFromHome(); };
            c1.Controls.Add(_disconnectBtn);

            _status = MakeLabel("", 9f, FontStyle.Regular, UiKit.SubText);
            _status.Location = new Point(20, 198);
            _status.AutoSize = false;
            _status.Size = new Size(636, 20);
            _status.AutoEllipsis = true;
            c1.Controls.Add(_status);

            // ---- 设置与帮助 ----
            ModernCard c2 = new ModernCard();
            c2.Location = new Point(32, 314);
            c2.Size = new Size(676, 112);
            Controls.Add(c2);
            GlyphBadge badge2 = new GlyphBadge("\uE713");
            badge2.Location = new Point(20, 14);
            c2.Controls.Add(badge2);
            Label t2 = MakeLabel("设置与帮助", 12f, FontStyle.Bold, UiKit.Text);
            t2.Location = new Point(64, 13);
            c2.Controls.Add(t2);
            Label s2 = MakeLabel("快捷键、分辨率、适应窗口、关闭行为等设置都在这里", 8.5f, FontStyle.Regular, UiKit.SubText);
            s2.Location = new Point(64, 38);
            s2.MaximumSize = new Size(590, 0);
            c2.Controls.Add(s2);
            _settingsBtn = new PillButton("打开设置", PillButton.Style.Ghost, 120, 36);
            _settingsBtn.Location = new Point(20, 62);
            _settingsBtn.Click += delegate { _viewer.ShowSettingsForm(this, Bounds); };
            c2.Controls.Add(_settingsBtn);
            _guideBtn = new PillButton("使用说明", PillButton.Style.Ghost, 120, 36);
            _guideBtn.Location = new Point(150, 62);
            _guideBtn.Click += delegate { using (GuideForm g = new GuideForm()) g.ShowDialog(this); };
            c2.Controls.Add(_guideBtn);


            Shown += HomeForm_Shown;
            FormClosing += HomeForm_FormClosing;
        }

        private void HomeForm_Shown(object sender, EventArgs e)
        {
            _viewer.InitializeSession();
            string saved = _viewer.SavedPasswordText;
            if (!string.IsNullOrEmpty(saved)) { _pw.Value = saved; _remember.Checked = true; }
            else _remember.Checked = true;
            UpdateButtons();
            SetStatus("未连接。输入 Windows 登录密码后点击“连接”。", UiKit.SubText);
            if (_pw.Value.Length == 0) _pw.Box.Focus();
        }

        private void HomeForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (_exitConfirmed)
            {
                _appClosing = true;
                if (_tray != null)
                {
                    try { _tray.Visible = false; _tray.Dispose(); } catch { }
                    _tray = null;
                }
                if (_viewer != null)
                {
                    try
                    {
                        _viewer.PrepareAppExit();
                        _viewer.Close();
                    }
                    catch { }
                }
                return;
            }
            e.Cancel = true;
            string act = _viewer.CloseAction;
            if (act == "tray") { HideToTray(); return; }
            if (act == "exit") { ExitApp(); return; }
            ExitDialog dlg = new ExitDialog();
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                if (dlg.Remember) _viewer.CloseAction = dlg.Choice;
                if (dlg.Choice == "tray") HideToTray();
                else ExitApp();
            }
        }

        private void ExitApp()
        {
            if (_appClosing) return;
            _exitConfirmed = true;
            Close();
        }

        private void HideToTray()
        {
            Hide();
            if (_tray != null)
            {
                try { _tray.ShowBalloonTip(1600, "洪宰妙妙屋", "已最小化到托盘区，双击托盘图标可重新打开主窗口。", ToolTipIcon.Info); } catch { }
            }
        }

        private void ShowLauncherFromTray()
        {
            ShowLauncher(true);
        }

        // 把主窗口显示出来；activate=false 时只置前不抢焦点（观看模式下从桌面窗口最小化到通知栏时用）
        internal void ShowLauncher(bool activate)
        {
            if (_appClosing || _exitConfirmed) return;
            if (!Visible) Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            if (activate) Activate(); else BringToFront();
        }

        private void ConnectNow()
        {
            if (_appClosing || _exitConfirmed) return;
            string pw = _pw.Value ?? "";
            if (pw.Length == 0)
            {
                SetStatus("请输入 Windows 登录密码（不是 PIN）。", UiKit.Red);
                _pw.Box.Focus();
                return;
            }
            _connecting = true;
            UpdateButtons();
            SetStatus("正在连接…", UiKit.SubText);
            _viewer.ConnectWithPassword(pw, _remember.Checked);
        }

        private void SetStatus(string text, Color color)
        {
            if (_status == null) return;
            _status.Text = text;
            _status.ForeColor = color;
        }

        private void UpdateButtons()
        {
            bool active = _connecting || _viewer.IsConnected;
            if (_connectBtn != null)
            {
                _connectBtn.Visible = !active;
                _showBtn.Visible = active;
                _disconnectBtn.Visible = active;
            }
        }

        // ===== ChildForm（虚拟桌面窗口）回调 =====

        internal void NotifyConnected(uint sid)
        {
            _connecting = false;
            UpdateButtons();
            SetStatus("已连接（虚拟桌面窗口已打开）", UiKit.Green);
        }

        internal void NotifyConnectFailed(string msg)
        {
            _connecting = false;
            UpdateButtons();
            SetStatus("连接失败：" + msg, UiKit.Red);
        }

        internal void NotifyDisconnected(string msg, bool wasConnecting)
        {
            _connecting = false;
            UpdateButtons();
            SetStatus((wasConnecting ? "连接失败：" : "连接已断开：") + msg, UiKit.Red);
        }

        internal void NotifyViewerClosed()
        {
            _connecting = false;
            UpdateButtons();
            SetStatus("已断开（虚拟桌面窗口已关闭）。", UiKit.SubText);
        }

        // 桌面窗口点 X 选“最小化到通知栏”：连接保持，只把状态改为最小化提示
        internal void NotifyViewerMinimized()
        {
            _connecting = false;
            UpdateButtons();
            SetStatus("已连接（虚拟桌面已最小化到通知栏，点“显示远程桌面”重新打开）。", UiKit.Green);
            if (_tray != null)
            {
                try { _tray.ShowBalloonTip(1800, "洪宰妙妙屋", "虚拟桌面已最小化到通知栏，已保持连接；在主窗口点“显示远程桌面”可重新打开。", ToolTipIcon.Info); } catch { }
            }
        }

        // 桌面窗口重新显示（主窗口“显示远程桌面”/热键）
        internal void NotifyViewerShown()
        {
            _connecting = false;
            UpdateButtons();
            SetStatus("已连接（虚拟桌面窗口已打开）。", UiKit.Green);
        }

        internal void ToggleLauncherByHotkey()
        {
            if (Visible && WindowState != FormWindowState.Minimized)
            {
                WindowState = FormWindowState.Minimized;
                return;
            }
            ShowLauncherFromTray();
        }

        internal void ActivateLauncher()
        {
            ShowLauncherFromTray();
        }
    }
}
