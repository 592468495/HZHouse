using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HZHouse
{
    // 内置的简单使用说明（窗口内直接查看，不再用记事本打开 md/txt 文件）
    internal sealed class GuideForm : Form
    {
        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] private static extern bool AttachThreadInput(uint a, uint b, bool attach);
        [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr h);

        public GuideForm()
        {
            Text = "使用说明";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(640, 640);
            BackColor = UiKit.FormBg;
            Font = UiKit.UIFont(9.5f, FontStyle.Regular);
            KeyPreview = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            GlyphBadge badge = new GlyphBadge("\uE946");
            badge.BackColor = UiKit.FormBg;
            badge.Location = new Point(22, 14);
            badge.Size = new Size(32, 32);
            Controls.Add(badge);
            Label title = new Label();
            title.Text = "使用说明";
            title.Font = UiKit.UIFont(12f, FontStyle.Bold);
            title.ForeColor = UiKit.Text;
            title.BackColor = Color.Transparent;
            title.AutoSize = true;
            title.Location = new Point(64, 18);
            Controls.Add(title);
            CloseButton close = new CloseButton();
            close.Location = new Point(ClientSize.Width - 44, 14);
            close.Size = new Size(32, 32);
            close.Click += delegate { Close(); };
            Controls.Add(close);
            AttachDrag(title);
            AttachDrag(badge);
            this.MouseDown += delegate(object s, MouseEventArgs me)
            {
                if (me.Button == MouseButtons.Left && me.Y < 58) StartDrag();
            };

            Panel body = new Panel();
            body.Location = new Point(24, 62);
            body.Size = new Size(592, 520);
            body.BackColor = UiKit.FormBg;
            body.AutoScroll = true;
            Controls.Add(body);

            string[][] sections = new string[][]
            {
                new string[] { "连接虚拟桌面", "在主窗口输入 Windows 登录密码，点“连接”，会弹出一个桌面窗口，里面是一个独立的虚拟桌面。" },
                new string[] { "操纵模式 / 观看模式", "操纵模式：键鼠进入虚拟桌面，鼠标锁在桌面画面内；观看模式：只看不操作，键鼠留在主桌面。按 Alt+Shift+V 或点控制中心切换。" },
                new string[] { "控制中心（悬浮球）", "观看模式下悬浮球平时隐藏，把鼠标移到窗口顶部或右侧边缘，右边会出现悬浮球，点它打开控制中心：切换模式、全屏、设置、使用说明、音量、断开连接；操纵模式下悬浮球隐藏，鼠标不会碰到它。全屏时鼠标移到屏幕最上沿会显示“退出全屏”提示。" },
                new string[] { "音量", "控制中心里的音量条调节虚拟桌面（子会话）的音量，也就是虚拟桌面右下角那个“远程音频”音量；点喇叭图标可切换虚拟桌面静音。" },
                new string[] { "关闭窗口", "点桌面窗口右上角 X，可选“最小化到通知栏”（不断开，之后在主窗口点“显示远程桌面”重新打开）或“断开连接”；勾选“记住选择”后不再询问（也可在 设置 → 常规 修改）。主窗口 X 可选“最小化到托盘区”或“退出应用”。" },
                new string[] { "快捷键（默认值，可在 设置 → 键盘 修改）", "Alt+Shift+V 切换操纵/观看；Ctrl+Alt+Shift+H 显示/隐藏窗口；Ctrl+Alt+Shift+F 全屏；Ctrl+Alt+Shift+Q 断开连接。" },
            };

            int y = 2;
            int wrapW = 566;
            foreach (string[] sec in sections)
            {
                Label h = new Label();
                h.Text = sec[0];
                h.Font = UiKit.UIFont(10.5f, FontStyle.Bold);
                h.ForeColor = UiKit.AccentText;
                h.BackColor = Color.Transparent;
                h.AutoSize = true;
                h.MaximumSize = new Size(wrapW, 0);
                h.Location = new Point(2, y);
                body.Controls.Add(h);
                y += h.PreferredHeight + 5;
                Label b = new Label();
                b.Text = sec[1];
                b.Font = UiKit.UIFont(9.5f, FontStyle.Regular);
                b.ForeColor = UiKit.Text;
                b.BackColor = Color.Transparent;
                b.AutoSize = true;
                b.MaximumSize = new Size(wrapW, 0);
                b.Location = new Point(2, y);
                body.Controls.Add(b);
                y += b.PreferredHeight + 16;
            }

            PillButton ok = new PillButton("知道了", PillButton.Style.Primary, 96, 34);
            ok.Location = new Point(ClientSize.Width - 24 - 96, ClientSize.Height - 46);
            ok.Click += delegate { Close(); };
            Controls.Add(ok);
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

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x20000;
                return cp;
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            ApplyRoundRegion();
        }

        // 观看模式下桌面窗口是不激活窗口，从控制中心点“使用说明”时主动把对话框置前
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            try
            {
                IntPtr fg = GetForegroundWindow();
                if (fg != Handle)
                {
                    uint pid;
                    uint fgTid = GetWindowThreadProcessId(fg, out pid);
                    uint myTid = GetCurrentThreadId();
                    if (fgTid != 0 && fgTid != myTid) AttachThreadInput(myTid, fgTid, true);
                    SetForegroundWindow(Handle);
                    BringToFront();
                    if (fgTid != 0 && fgTid != myTid) AttachThreadInput(myTid, fgTid, false);
                }
            }
            catch { }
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

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { Close(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
