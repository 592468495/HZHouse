using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HZHouse
{
    // 远程桌面窗口右侧的“悬浮球”（替代原来的顶栏/控制中心胶囊按钮）：
    // 平时隐藏，鼠标移到窗口顶部或右侧边缘时出现，点击弹出控制中心菜单；全屏时同样可用。
    internal sealed class ControlCenterButton : Control
    {
        private bool _hover;
        public ControlCenterButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.FromArgb(6, 11, 22);
            Size = new Size(44, 44);
            Cursor = Cursors.Hand;
            TabStop = false;
        }
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Width > 0 && Height > 0)
            {
                Region old = Region;
                using (GraphicsPath p = UiKit.RoundRect(new RectangleF(0, 0, Width, Height), Math.Min(Width, Height) / 2f)) Region = new Region(p);
                if (old != null) old.Dispose();
            }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            UiKit.HiQ(e.Graphics);
            e.Graphics.Clear(BackColor);
            RectangleF r = new RectangleF(1f, 1f, Width - 2f, Height - 2f);
            using (GraphicsPath p = UiKit.RoundRect(r, Math.Min(Width, Height) / 2f - 1f))
            {
                using (SolidBrush b = new SolidBrush(_hover ? Color.FromArgb(58, 70, 94) : Color.FromArgb(30, 37, 50))) e.Graphics.FillPath(b, p);
                using (Pen pen = new Pen(Color.FromArgb(70, 255, 255, 255), 1.2f)) e.Graphics.DrawPath(pen, p);
            }
            float cx = Width / 2f, cy = Height / 2f;
            using (Pen pen = new Pen(Color.FromArgb(235, 240, 248), 1.5f))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                e.Graphics.DrawLine(pen, cx - 9f, cy - 6f, cx + 9f, cy - 6f);
                e.Graphics.DrawLine(pen, cx - 9f, cy, cx + 9f, cy);
                e.Graphics.DrawLine(pen, cx - 9f, cy + 6f, cx + 9f, cy + 6f);
            }
            using (SolidBrush b = new SolidBrush(Color.White))
            {
                e.Graphics.FillEllipse(b, cx - 5f, cy - 8.2f, 4.8f, 4.8f);
                e.Graphics.FillEllipse(b, cx + 1f, cy - 2.2f, 4.8f, 4.8f);
                e.Graphics.FillEllipse(b, cx - 6f, cy + 3.8f, 4.8f, 4.8f);
            }
            if (_hover)
            {
                using (GraphicsPath p = UiKit.RoundRect(r, Math.Min(Width, Height) / 2f - 1f))
                using (Pen pen = new Pen(UiKit.Accent, 1.6f)) e.Graphics.DrawPath(pen, p);
            }
        }
        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    }
    // 控制中心下拉菜单（自绘：当前模式 + 切换模式 / 全屏 / 设置 / 使用说明 / 断开连接）
    internal sealed class ControlCenterMenu : Form
    {
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] private static extern bool AttachThreadInput(uint a, uint b, bool attach);
        [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr h);

        private sealed class Item
        {
            public string Glyph;
            public string Text;
            public string Hint;
            public bool Danger;
            public bool Volume;
            public Action Action;
        }
        private static readonly Font FHeader = UiKit.UIFont(10.5f, FontStyle.Bold);
        private static readonly Font FRow = UiKit.UIFont(10f, FontStyle.Regular);
        private static readonly Font FHint = UiKit.UIFont(8.5f, FontStyle.Regular);

        private const int W = 246;
        private const int PadX = 8;
        private const int TopPad = 8;
        private const int HeaderH = 38;
        private const int RowH = 40;
        private const int SepH = 9;
        private const int VolRowH = 46;
        private const int BottomPad = 8;

        private readonly List<Item> _items = new List<Item>();
        private readonly int[] _tops;
        private readonly bool _controlMode;
        private int _hover = -1;
        private bool _closed;
        private readonly ChildForm _owner;
        private int _volTop = -1;
        private float _vol;
        private bool _volDrag;
        private bool _muteClick;

        public ControlCenterMenu(ChildForm owner, bool controlMode, bool fullscreen)
        {
            _controlMode = controlMode;
            _owner = owner;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.White;
            Font = FRow;
            KeyPreview = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            _items.Add(new Item
            {
                Glyph = "\uE765",
                Text = controlMode ? "切换到观看模式" : "切换到操纵模式",
                Hint = HotkeyUtil.Format(owner.ModeHotkey),
                Action = delegate { owner.MenuToggleMode(); }
            });
            _items.Add(new Item { Glyph = "\uE7F4", Text = fullscreen ? "退出全屏" : "全屏", Hint = HotkeyUtil.Format(owner.FullscreenHotkey), Action = delegate { owner.MenuToggleFullscreen(); } });
            _items.Add(new Item { Glyph = "\uE713", Text = "设置", Hint = "", Action = delegate { owner.MenuOpenSettings(); } });
            _items.Add(new Item { Glyph = "\uE946", Text = "使用说明", Hint = "", Action = delegate { owner.MenuOpenGuide(); } });
            _items.Add(null);
            _items.Add(new Item { Volume = true });
            _items.Add(null);
            _items.Add(new Item { Glyph = "\uE8BB", Text = "断开连接", Hint = HotkeyUtil.Format(owner.DisconnectHotkey), Danger = true, Action = delegate { owner.MenuDisconnect(); } });

            _tops = new int[_items.Count];
            int y = TopPad + HeaderH;
            for (int i = 0; i < _items.Count; i++)
            {
                _tops[i] = y;
                if (_items[i] == null) y += SepH;
                else if (_items[i].Volume) { _volTop = y; y += VolRowH; }
                else y += RowH;
            }
            Size = new Size(W, y + BottomPad);
            _vol = owner.ChildVolume / 100f;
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

        // 观看模式下桌面窗口是“不激活”窗口，点悬浮球弹出菜单时主动把菜单置前，否则菜单点不到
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
            UiKit.HiQ(e.Graphics);
            e.Graphics.Clear(Color.White);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath p = UiKit.RoundRect(r, 12f))
            using (Pen pen = new Pen(UiKit.CardBorder, 1f)) e.Graphics.DrawPath(pen, p);

            // 顶部：当前模式
            float cy = TopPad + HeaderH / 2f;
            Color dot = _controlMode ? UiKit.Accent : Color.FromArgb(240, 160, 40);
            using (SolidBrush b = new SolidBrush(dot)) e.Graphics.FillEllipse(b, 20f, cy - 5f, 10f, 10f);
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Near;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                using (SolidBrush b = new SolidBrush(UiKit.Text))
                    e.Graphics.DrawString(_controlMode ? "操纵模式" : "观看模式", FHeader, b, new RectangleF(40, TopPad, W - 56, HeaderH), sf);
            }

            for (int i = 0; i < _items.Count; i++)
            {
                Item it = _items[i];
                int y = _tops[i];
                if (it == null)
                {
                    using (Pen pen = new Pen(Color.FromArgb(237, 240, 244), 1f))
                        e.Graphics.DrawLine(pen, 16, y + SepH / 2, W - 16, y + SepH / 2);
                    continue;
                }
                if (it.Volume)
                {
                    PaintVolume(e.Graphics, y);
                    continue;
                }
                bool hov = _hover == i;
                RectangleF rr = new RectangleF(PadX, y, W - PadX * 2, RowH - 2);
                if (hov)
                {
                    using (GraphicsPath p = UiKit.RoundRect(rr, 8f))
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(241, 245, 251))) e.Graphics.FillPath(b, p);
                }
                Color glyphColor = it.Danger ? UiKit.Red : (hov ? UiKit.Accent : Color.FromArgb(90, 101, 115));
                using (Font f = UiKit.IconFont(11.5f))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    UiKit.DrawCentered(e.Graphics, it.Glyph, f, glyphColor, new RectangleF(PadX + 8, y, 28, RowH - 2), sf);
                }
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Near;
                    sf.LineAlignment = StringAlignment.Center;
                    sf.FormatFlags = StringFormatFlags.NoWrap;
                    Color tc = it.Danger ? UiKit.Red : (hov ? UiKit.Accent : UiKit.Text);
                    using (SolidBrush b = new SolidBrush(tc))
                        e.Graphics.DrawString(it.Text, FRow, b, new RectangleF(PadX + 44, y, W - PadX - 44 - 80, RowH - 2), sf);
                }
                if (!string.IsNullOrEmpty(it.Hint))
                {
                    using (StringFormat sf = new StringFormat())
                    {
                        sf.Alignment = StringAlignment.Far;
                        sf.LineAlignment = StringAlignment.Center;
                        sf.FormatFlags = StringFormatFlags.NoWrap;
                        using (SolidBrush b = new SolidBrush(UiKit.SubText))
                            e.Graphics.DrawString(it.Hint, FHint, b, new RectangleF(PadX, y, W - PadX * 2 - 12, RowH - 2), sf);
                    }
                }
            }
        }

        private int VolTrackLeft { get { return PadX + 46; } }
        private int VolTrackRight { get { return W - PadX - 8 - 38; } }

        private void PaintVolume(Graphics g, int y)
        {
            int cy = y + VolRowH / 2;
            using (Font f = UiKit.IconFont(12f))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                UiKit.DrawCentered(g, "\uE767", f, Color.FromArgb(90, 101, 115), new RectangleF(PadX + 6, y, 30, VolRowH), sf);
            }
            int x0 = VolTrackLeft, x1 = VolTrackRight;
            float v = _vol;
            using (GraphicsPath p = UiKit.RoundRect(new RectangleF(x0, cy - 2f, x1 - x0, 4f), 2f))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(229, 234, 241))) g.FillPath(b, p);
            int fx = x0 + (int)Math.Round((x1 - x0) * v);
            if (fx > x0 + 2)
            {
                using (GraphicsPath p = UiKit.RoundRect(new RectangleF(x0, cy - 2f, fx - x0, 4f), 2f))
                using (SolidBrush b = new SolidBrush(UiKit.Accent)) g.FillPath(b, p);
            }
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillEllipse(b, fx - 6f, cy - 6f, 12f, 12f);
            using (Pen pen = new Pen(UiKit.Accent, 2f)) g.DrawEllipse(pen, fx - 6f, cy - 6f, 12f, 12f);
            string pct = ((int)Math.Round(_vol * 100)) + "%";
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Far;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                using (SolidBrush b = new SolidBrush(UiKit.SubText)) g.DrawString(pct, FHint, b, new RectangleF(PadX, y, W - PadX * 2 - 4, VolRowH), sf);
            }
        }

        private bool InVolume(int y)
        {
            return _volTop >= 0 && y >= _volTop && y < _volTop + VolRowH;
        }

        private void SetVolFromX(int x)
        {
            int x0 = VolTrackLeft, x1 = VolTrackRight;
            float v = (float)(x - x0) / (float)(x1 - x0);
            if (v < 0f) v = 0f;
            if (v > 1f) v = 1f;
            _vol = v;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && InVolume(e.Y))
            {
                if (e.X < VolTrackLeft - 6)
                {
                    _muteClick = true;
                }
                else
                {
                    _volDrag = true;
                    SetVolFromX(e.X);
                }
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_muteClick)
            {
                _muteClick = false;
                CloseMenu();
                if (_owner != null) _owner.ToggleChildMute();
                return;
            }
            if (_volDrag)
            {
                _volDrag = false;
                int pct = (int)Math.Round(_vol * 100);
                CloseMenu();
                if (_owner != null) _owner.SetChildVolume(pct);
            }
        }

        private int HitTest(int y)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i] == null) continue;
                if (y >= _tops[i] && y < _tops[i] + RowH) return i;
            }
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_volDrag) { SetVolFromX(e.X); return; }
            int idx = HitTest(e.Y);
            if (idx != _hover) { _hover = idx; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hover != -1) { _hover = -1; Invalidate(); }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            if (InVolume(e.Y)) return;
            int idx = HitTest(e.Y);
            if (idx < 0) return;
            Action a = _items[idx].Action;
            CloseMenu();
            if (a != null) a();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) CloseMenu();
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            CloseMenu();
        }

        private void CloseMenu()
        {
            if (_closed) return;
            _closed = true;
            try { Close(); } catch { }
        }
    }
}
