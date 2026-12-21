using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HZHouse
{
    // 对话框里的“记住选择”胶囊：圆角小卡片 + 自绘圆角勾选框 + 文字，选中时蓝色高亮
    internal sealed class CheckChip : Control
    {
        private bool _checked;
        private bool _hover;
        public bool Checked { get { return _checked; } set { if (_checked != value) { _checked = value; Invalidate(); } } }
        public CheckChip(string text)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = UiKit.FormBg;
            Font = UiKit.UIFont(9.5f, FontStyle.Regular);
            Text = text;
            Size = new Size(32 + TextRenderer.MeasureText(text, Font).Width + 14, 28);
            Cursor = Cursors.Hand;
            TabStop = false;
        }
        protected override void OnClick(EventArgs e)
        {
            _checked = !_checked;
            Invalidate();
            base.OnClick(e);
        }
        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            UiKit.HiQ(e.Graphics);
            e.Graphics.Clear(BackColor);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath p = UiKit.RoundRect(r, 9f))
            {
                Color fill = _checked
                    ? (_hover ? Color.FromArgb(222, 234, 255) : Color.FromArgb(232, 240, 255))
                    : (_hover ? Color.FromArgb(236, 240, 246) : Color.FromArgb(243, 246, 250));
                Color border = _checked ? Color.FromArgb(120, 150, 235) : Color.FromArgb(226, 232, 240);
                using (SolidBrush b = new SolidBrush(fill)) e.Graphics.FillPath(b, p);
                using (Pen pen = new Pen(border, 1f)) e.Graphics.DrawPath(pen, p);
            }
            RectangleF cb = new RectangleF(9f, (Height - 16f) / 2f, 16f, 16f);
            using (GraphicsPath p = UiKit.RoundRect(cb, 4.5f))
            {
                if (_checked)
                {
                    using (SolidBrush b = new SolidBrush(UiKit.Accent)) e.Graphics.FillPath(b, p);
                }
                else
                {
                    using (SolidBrush b = new SolidBrush(Color.White)) e.Graphics.FillPath(b, p);
                    using (Pen pen = new Pen(Color.FromArgb(186, 196, 210), 1.4f)) e.Graphics.DrawPath(pen, p);
                }
            }
            if (_checked)
            {
                using (Pen pen = new Pen(Color.White, 1.9f))
                {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                    float cx = cb.X + 8f, cy = cb.Y + 8f;
                    e.Graphics.DrawLines(pen, new PointF[] { new PointF(cx - 3.6f, cy + 0.2f), new PointF(cx - 1.1f, cy + 2.8f), new PointF(cx + 3.8f, cy - 2.6f) });
                }
            }
            Size ts = TextRenderer.MeasureText(Text, Font);
            TextRenderer.DrawText(e.Graphics, Text, Font, new Point(33, (Height - ts.Height) / 2), _checked ? Color.FromArgb(28, 74, 168) : Color.FromArgb(72, 82, 98), TextFormatFlags.NoPadding);
        }
    }
    // 关闭主窗口时的选择对话框：最小化到托盘区 / 退出应用 + 记住选择 + 取消/确定
    internal sealed class ExitDialog : Form
    {
        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] private static extern bool AttachThreadInput(uint a, uint b, bool attach);
        [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr h);

        private PillButton _trayBtn, _exitBtn;
        private CheckChip _remember;
        private bool _tray = true;

        public string Choice { get { return _tray ? "tray" : "exit"; } }
        public bool Remember { get { return _remember != null && _remember.Checked; } }

        public ExitDialog()
        {
            Text = "退出 洪宰妙妙屋";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(430, 180);
            BackColor = UiKit.FormBg;
            Font = UiKit.UIFont(9.5f, FontStyle.Regular);
            KeyPreview = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            GlyphBadge badge = new GlyphBadge("\uE7E8");
            badge.BackColor = UiKit.FormBg;
            badge.Location = new Point(22, 12);
            badge.Size = new Size(32, 32);
            Controls.Add(badge);
            Label title = new Label();
            title.Text = "退出 洪宰妙妙屋";
            title.Font = UiKit.UIFont(12f, FontStyle.Bold);
            title.ForeColor = UiKit.Text;
            title.BackColor = Color.Transparent;
            title.AutoSize = true;
            title.Location = new Point(64, 16);
            Controls.Add(title);
            CloseButton close = new CloseButton();
            close.Location = new Point(ClientSize.Width - 44, 12);
            close.Size = new Size(32, 32);
            close.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(close);
            AttachDrag(title);
            AttachDrag(badge);
            this.MouseDown += delegate(object s, MouseEventArgs me)
            {
                if (me.Button == MouseButtons.Left && me.Y < 56) StartDrag();
            };

            _trayBtn = new PillButton("最小化到托盘区", PillButton.Style.Primary, 152, 38);
            _trayBtn.Location = new Point(24, 60);
            _trayBtn.Click += delegate { _tray = true; UpdateSelection(); };
            Controls.Add(_trayBtn);
            _exitBtn = new PillButton("退出应用", PillButton.Style.Ghost, 112, 38);
            _exitBtn.Location = new Point(184, 60);
            _exitBtn.Click += delegate { _tray = false; UpdateSelection(); };
            Controls.Add(_exitBtn);

            _remember = new CheckChip("记住选择");
            _remember.Location = new Point(24, 104);
            Controls.Add(_remember);
            Label rl = new Label();
            rl.Text = "可在 设置 → 常规 里修改";
            rl.Font = UiKit.UIFont(8.5f, FontStyle.Regular);
            rl.ForeColor = UiKit.SubText;
            rl.BackColor = Color.Transparent;
            rl.AutoSize = true;
            rl.Location = new Point(24 + _remember.Width + 10, 110);
            Controls.Add(rl);

            PillButton cancel = new PillButton("取消", PillButton.Style.Ghost, 84, 34);
            cancel.Location = new Point(ClientSize.Width - 24 - 84 - 8 - 96, 136);
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(cancel);
            PillButton ok = new PillButton("确定", PillButton.Style.Primary, 96, 34);
            ok.Location = new Point(ClientSize.Width - 24 - 96, 136);
            ok.Click += delegate { DialogResult = DialogResult.OK; Close(); };
            Controls.Add(ok);
            UpdateSelection();
        }

        private void UpdateSelection()
        {
            if (_trayBtn != null) _trayBtn.Kind = _tray ? PillButton.Style.Primary : PillButton.Style.Ghost;
            if (_exitBtn != null) _exitBtn.Kind = _tray ? PillButton.Style.Ghost : PillButton.Style.Primary;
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

        // 观看模式下桌面窗口是“不激活”窗口，点它的关闭按钮时对话框可能拿不到前台；这里主动把对话框置前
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
            if (keyData == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); return true; }
            if (keyData == Keys.Enter) { DialogResult = DialogResult.OK; Close(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    // 关闭虚拟桌面窗口时的选择：最小化到通知栏（不断开）/ 断开连接
    internal sealed class ViewerCloseDialog : Form
    {
        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] private static extern bool AttachThreadInput(uint a, uint b, bool attach);
        [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr h);

        private PillButton _minBtn, _discBtn;
        private CheckChip _remember;
        private bool _minimize = true;

        public bool Minimize { get { return _minimize; } }
        public bool Remember { get { return _remember != null && _remember.Checked; } }

        public ViewerCloseDialog()
        {
            Text = "关闭虚拟桌面窗口";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(440, 180);
            BackColor = UiKit.FormBg;
            Font = UiKit.UIFont(9.5f, FontStyle.Regular);
            KeyPreview = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            GlyphBadge badge = new GlyphBadge("\uE7F4");
            badge.BackColor = UiKit.FormBg;
            badge.Location = new Point(22, 12);
            badge.Size = new Size(32, 32);
            Controls.Add(badge);
            Label title = new Label();
            title.Text = "关闭虚拟桌面窗口";
            title.Font = UiKit.UIFont(12f, FontStyle.Bold);
            title.ForeColor = UiKit.Text;
            title.BackColor = Color.Transparent;
            title.AutoSize = true;
            title.Location = new Point(64, 16);
            Controls.Add(title);
            CloseButton close = new CloseButton();
            close.Location = new Point(ClientSize.Width - 44, 12);
            close.Size = new Size(32, 32);
            close.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(close);
            AttachDrag(title);
            AttachDrag(badge);
            this.MouseDown += delegate(object s, MouseEventArgs me)
            {
                if (me.Button == MouseButtons.Left && me.Y < 56) StartDrag();
            };

            _minBtn = new PillButton("最小化到通知栏", PillButton.Style.Primary, 152, 38);
            _minBtn.Location = new Point(24, 60);
            _minBtn.Click += delegate { _minimize = true; UpdateSelection(); };
            Controls.Add(_minBtn);
            _discBtn = new PillButton("断开连接", PillButton.Style.Ghost, 112, 38);
            _discBtn.Location = new Point(184, 60);
            _discBtn.Click += delegate { _minimize = false; UpdateSelection(); };
            Controls.Add(_discBtn);

            _remember = new CheckChip("记住选择");
            _remember.Location = new Point(24, 104);
            Controls.Add(_remember);
            Label rl = new Label();
            rl.Text = "可在 设置 → 常规 里修改";
            rl.Font = UiKit.UIFont(8.5f, FontStyle.Regular);
            rl.ForeColor = UiKit.SubText;
            rl.BackColor = Color.Transparent;
            rl.AutoSize = true;
            rl.Location = new Point(24 + _remember.Width + 10, 110);
            Controls.Add(rl);

            PillButton cancel = new PillButton("取消", PillButton.Style.Ghost, 84, 34);
            cancel.Location = new Point(ClientSize.Width - 24 - 84 - 8 - 96, 136);
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(cancel);
            PillButton ok = new PillButton("确定", PillButton.Style.Primary, 96, 34);
            ok.Location = new Point(ClientSize.Width - 24 - 96, 136);
            ok.Click += delegate { DialogResult = DialogResult.OK; Close(); };
            Controls.Add(ok);
            UpdateSelection();
        }

        private void UpdateSelection()
        {
            if (_minBtn != null) _minBtn.Kind = _minimize ? PillButton.Style.Primary : PillButton.Style.Ghost;
            if (_discBtn != null) _discBtn.Kind = _minimize ? PillButton.Style.Ghost : PillButton.Style.Primary;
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

        // 观看模式下桌面窗口是“不激活”窗口，点它的关闭按钮时对话框可能拿不到前台；这里主动把对话框置前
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
            if (keyData == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); return true; }
            if (keyData == Keys.Enter) { DialogResult = DialogResult.OK; Close(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }}
