using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HZHouse
{
    // ===== 现代浅色风格设置窗口（左侧导航 + 圆角卡片 + 开关 + 键帽 + 铅笔编辑） =====

    internal static class UiKit
    {
        public static readonly Color FormBg = Color.FromArgb(243, 245, 248);
        public static readonly Color SideBg = Color.FromArgb(247, 248, 250);
        public static readonly Color CardBorder = Color.FromArgb(230, 234, 240);
        public static readonly Color Divider = Color.FromArgb(238, 241, 245);
        public static readonly Color Text = Color.FromArgb(31, 35, 41);
        public static readonly Color SubText = Color.FromArgb(138, 144, 153);
        public static readonly Color Accent = Color.FromArgb(47, 125, 255);
        public static readonly Color AccentSoft = Color.FromArgb(232, 241, 255);
        public static readonly Color AccentText = Color.FromArgb(47, 111, 224);
        public static readonly Color ChipBg = Color.FromArgb(232, 241, 255);
        public static readonly Color TrackOff = Color.FromArgb(214, 218, 226);
        public static readonly Color Green = Color.FromArgb(38, 166, 91);
        public static readonly Color Red = Color.FromArgb(232, 72, 72);
        public static readonly Color Hover = Color.FromArgb(238, 242, 247);
        public static readonly Color GhostBorder = Color.FromArgb(217, 222, 230);
        public const string FontUI = "Microsoft YaHei UI";
        public const string FontIcons = "Segoe MDL2 Assets";

        public static GraphicsPath RoundRect(RectangleF r, float rad)
        {
            float d = rad * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            GraphicsPath p = new GraphicsPath();
            if (d <= 0.01f) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180f, 90f);
            p.AddArc(r.Right - d, r.Y, d, d, 270f, 90f);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0f, 90f);
            p.AddArc(r.X, r.Bottom - d, d, d, 90f, 90f);
            p.CloseFigure();
            return p;
        }

        public static void HiQ(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        }

        public static Font UIFont(float size, FontStyle style) { return new Font(FontUI, size, style); }
        public static Font IconFont(float size) { return new Font(FontIcons, size, FontStyle.Regular); }

        public static void DrawCentered(Graphics g, string text, Font font, Color color, RectangleF rect, StringFormat sf)
        {
            using (SolidBrush b = new SolidBrush(color)) g.DrawString(text, font, b, rect, sf);
        }
    }

    internal sealed class ModernCard : Panel
    {
        public ModernCard()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            UiKit.HiQ(e.Graphics);
            e.Graphics.Clear(UiKit.FormBg);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath p = UiKit.RoundRect(r, 10f))
            {
                using (SolidBrush b = new SolidBrush(Color.White)) e.Graphics.FillPath(b, p);
                using (Pen pen = new Pen(UiKit.CardBorder, 1f)) e.Graphics.DrawPath(pen, p);
            }
        }
    }

    internal sealed class ToggleSwitch : Control
    {
        private bool _checked;
        private bool _hover;
        public event EventHandler CheckedChanged;
        public bool Checked { get { return _checked; } set { if (_checked != value) { _checked = value; Invalidate(); } } }

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(46, 26);
            BackColor = Color.White;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            UiKit.HiQ(e.Graphics);
            e.Graphics.Clear(BackColor);
            Color track;
            if (!Enabled) track = Color.FromArgb(232, 235, 240);
            else track = _checked ? (_hover ? Color.FromArgb(72, 142, 255) : UiKit.Accent) : (_hover ? Color.FromArgb(196, 202, 212) : UiKit.TrackOff);
            using (GraphicsPath p = UiKit.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), (Height - 1f) / 2f))
            using (SolidBrush b = new SolidBrush(track)) e.Graphics.FillPath(b, p);
            float k = Height - 8f;
            float kx = _checked ? Width - k - 4f : 4f;
            using (SolidBrush b = new SolidBrush(Enabled ? Color.White : Color.FromArgb(246, 247, 249))) e.Graphics.FillEllipse(b, kx, 4f, k, k);
        }

        protected override void OnClick(EventArgs e)
        {
            _checked = !_checked;
            Invalidate();
            if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            base.OnClick(e);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    }

    internal sealed class PillButton : Control
    {
        public enum Style { Primary, Ghost, Soft, Warn }
        private Style _kind;
        private bool _hover;
        public PillButton(string text, Style kind, int w, int h)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.White;
            Font = UiKit.UIFont(9f, FontStyle.Bold);
            Cursor = Cursors.Hand;
            TabStop = false;
            Size = new Size(w, h);
            Text = text;
            _kind = kind;
        }
        public Style Kind { get { return _kind; } set { if (_kind != value) { _kind = value; Invalidate(); } } }

        protected override void OnPaint(PaintEventArgs e)
        {
            UiKit.HiQ(e.Graphics);
            e.Graphics.Clear(BackColor);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Color fill, border, fore;
            if (!Enabled) { fill = Color.FromArgb(243, 245, 248); border = Color.FromArgb(229, 232, 237); fore = Color.FromArgb(184, 190, 201); }
            else if (_kind == Style.Primary) { fill = _hover ? Color.FromArgb(72, 142, 255) : UiKit.Accent; border = fill; fore = Color.White; }
            else if (_kind == Style.Soft) { fill = _hover ? Color.FromArgb(218, 232, 255) : UiKit.AccentSoft; border = fill; fore = UiKit.AccentText; }
            else if (_kind == Style.Warn) { fill = _hover ? Color.FromArgb(255, 232, 199) : Color.FromArgb(255, 243, 224); border = fill; fore = Color.FromArgb(178, 106, 0); }
            else { fill = _hover ? UiKit.Hover : Color.White; border = UiKit.GhostBorder; fore = UiKit.Text; }
            using (GraphicsPath p = UiKit.RoundRect(r, 7f))
            {
                using (SolidBrush b = new SolidBrush(fill)) e.Graphics.FillPath(b, p);
                using (Pen pen = new Pen(border, 1f)) e.Graphics.DrawPath(pen, p);
            }
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                UiKit.DrawCentered(e.Graphics, Text, Font, fore, new RectangleF(0, 0, Width, Height), sf);
            }
        }
        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); }
        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    }

    internal sealed class KeyChip : Control
    {
        public KeyChip(string text)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.White;
            Font = UiKit.UIFont(9f, FontStyle.Bold);
            Text = text;
            int w = TextRenderer.MeasureText(text, Font, new Size(2000, 100), TextFormatFlags.NoPadding).Width + 20;
            Size = new Size(Math.Max(26, w), 27);
            Cursor = Cursors.Hand;
            TabStop = false;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            UiKit.HiQ(e.Graphics);
            e.Graphics.Clear(BackColor);
            using (GraphicsPath p = UiKit.RoundRect(new RectangleF(0, 0, Width, Height), 6f))
            using (SolidBrush b = new SolidBrush(UiKit.ChipBg)) e.Graphics.FillPath(b, p);
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                UiKit.DrawCentered(e.Graphics, Text, Font, UiKit.AccentText, new RectangleF(0, 0, Width, Height), sf);
            }
        }
    }

    internal sealed class IconButton : Control
    {
        private bool _hover;
        private readonly string _glyph;
        public IconButton(string glyph, int size)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.White;
            Size = new Size(size, size);
            _glyph = glyph;
            Cursor = Cursors.Hand;
            TabStop = false;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            UiKit.HiQ(e.Graphics);
            e.Graphics.Clear(BackColor);
            if (_hover)
            {
                using (GraphicsPath p = UiKit.RoundRect(new RectangleF(0, 0, Width, Height), 6f))
                using (SolidBrush b = new SolidBrush(UiKit.Hover)) e.Graphics.FillPath(b, p);
            }
            using (Font f = UiKit.IconFont(10.5f))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                UiKit.DrawCentered(e.Graphics, _glyph, f, _hover ? UiKit.Accent : Color.FromArgb(110, 118, 130), new RectangleF(0, 0, Width, Height), sf);
            }
        }
        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    }

    internal sealed class CloseButton : Control
    {
        private bool _hover;
        public CloseButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = UiKit.FormBg;
            Size = new Size(32, 32);
            Cursor = Cursors.Hand;
            TabStop = false;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            UiKit.HiQ(e.Graphics);
            e.Graphics.Clear(BackColor);
            if (_hover)
            {
                using (GraphicsPath p = UiKit.RoundRect(new RectangleF(0, 0, Width, Height), 8f))
                using (SolidBrush b = new SolidBrush(Color.FromArgb(240, 222, 222))) e.Graphics.FillPath(b, p);
            }
            using (Pen pen = new Pen(_hover ? Color.FromArgb(200, 60, 60) : Color.FromArgb(100, 108, 120), 1.6f))
            {
                e.Graphics.DrawLine(pen, Width / 2f - 5f, Height / 2f - 5f, Width / 2f + 5f, Height / 2f + 5f);
                e.Graphics.DrawLine(pen, Width / 2f + 5f, Height / 2f - 5f, Width / 2f - 5f, Height / 2f + 5f);
            }
        }
        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    }

    internal sealed class MinimizeButton : Control
    {
        private bool _hover;
        public MinimizeButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = UiKit.FormBg;
            Size = new Size(32, 32);
            Cursor = Cursors.Hand;
            TabStop = false;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            UiKit.HiQ(e.Graphics);
            e.Graphics.Clear(BackColor);
            if (_hover)
            {
                using (GraphicsPath p = UiKit.RoundRect(new RectangleF(0, 0, Width, Height), 8f))
                using (SolidBrush b = new SolidBrush(UiKit.Hover)) e.Graphics.FillPath(b, p);
            }
            using (Pen pen = new Pen(_hover ? UiKit.Text : Color.FromArgb(100, 108, 120), 1.6f))
                e.Graphics.DrawLine(pen, Width / 2f - 5f, Height / 2f, Width / 2f + 5f, Height / 2f);
        }
        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    }

    // 圆角输入框（内嵌无边框 TextBox）
    internal sealed class ModernInput : Panel
    {
        private readonly TextBox _box;
        private bool _focus;
        public TextBox Box { get { return _box; } }
        public string Value { get { return _box.Text; } set { _box.Text = value ?? ""; } }
        public ModernInput(int w, int h, bool password)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
            Size = new Size(w, h);
            _box = new TextBox();
            _box.BorderStyle = BorderStyle.None;
            _box.BackColor = Color.White;
            _box.ForeColor = UiKit.Text;
            _box.Font = UiKit.UIFont(10.5f, FontStyle.Regular);
            _box.UseSystemPasswordChar = password;
            _box.Location = new Point(14, (h - 24) / 2);
            _box.Width = w - 28;
            _box.Enter += delegate { _focus = true; Invalidate(); };
            _box.Leave += delegate { _focus = false; Invalidate(); };
            _box.TextChanged += delegate { Invalidate(); };
            Controls.Add(_box);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            UiKit.HiQ(e.Graphics);
            e.Graphics.Clear(BackColor);
            RectangleF r = new RectangleF(1f, 1f, Width - 2f, Height - 2f);
            using (GraphicsPath p = UiKit.RoundRect(r, 9f))
            using (SolidBrush b = new SolidBrush(Color.White)) e.Graphics.FillPath(b, p);
            using (GraphicsPath p = UiKit.RoundRect(r, 9f))
            using (Pen pen = new Pen(_focus ? UiKit.Accent : Color.FromArgb(213, 218, 226), _focus ? 1.6f : 1f)) e.Graphics.DrawPath(pen, p);
        }
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_box != null) { _box.Width = Math.Max(20, Width - 28); _box.Location = new Point(14, (Height - _box.Height) / 2); }
        }
    }

    // 全屏时鼠标碰到屏幕顶边才出现的“退出全屏”提示按钮
    internal sealed class TopHint : Control
    {
        private bool _hover;
        public TopHint(string text)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.FromArgb(6, 11, 22);
            Font = UiKit.UIFont(9.5f, FontStyle.Bold);
            Text = text;
            int w = TextRenderer.MeasureText(text, Font, new Size(2000, 100), TextFormatFlags.NoPadding).Width + 40;
            Size = new Size(Math.Max(140, w), 34);
            Cursor = Cursors.Hand;
            TabStop = false;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            UiKit.HiQ(e.Graphics);
            e.Graphics.Clear(BackColor);
            using (GraphicsPath p = UiKit.RoundRect(new RectangleF(0, 0, Width, Height), 10f))
            using (SolidBrush b = new SolidBrush(_hover ? Color.FromArgb(52, 62, 80) : Color.FromArgb(34, 42, 56))) e.Graphics.FillPath(b, p);
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                UiKit.DrawCentered(e.Graphics, Text, Font, Color.White, new RectangleF(0, 0, Width, Height), sf);
            }
        }
        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    }

    internal sealed class GlyphBadge : Control
    {
        private readonly string _glyph;
        public GlyphBadge(string glyph)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.White;
            _glyph = glyph;
            Size = new Size(34, 34);
            TabStop = false;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            UiKit.HiQ(e.Graphics);
            e.Graphics.Clear(BackColor);
            using (GraphicsPath p = UiKit.RoundRect(new RectangleF(0, 0, Width, Height), 9f))
            using (SolidBrush b = new SolidBrush(UiKit.AccentSoft)) e.Graphics.FillPath(b, p);
            using (Font f = UiKit.IconFont(12.5f))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                UiKit.DrawCentered(e.Graphics, _glyph, f, UiKit.Accent, new RectangleF(0, 0, Width, Height), sf);
            }
        }
    }

    internal sealed class NavItem : Control
    {
        private readonly string _glyph;
        private bool _selected;
        private bool _hover;
        public bool Selected { get { return _selected; } set { if (_selected != value) { _selected = value; Invalidate(); } } }
        public NavItem(string glyph, string text)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = UiKit.SideBg;
            _glyph = glyph;
            Text = text;
            Font = UiKit.UIFont(10f, FontStyle.Regular);
            Cursor = Cursors.Hand;
            TabStop = false;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            UiKit.HiQ(e.Graphics);
            e.Graphics.Clear(BackColor);
            if (_selected || _hover)
            {
                using (GraphicsPath p = UiKit.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), 8f))
                {
                    using (SolidBrush b = new SolidBrush(_selected ? Color.White : Color.FromArgb(236, 240, 245))) e.Graphics.FillPath(b, p);
                    if (_selected) { using (Pen pen = new Pen(Color.FromArgb(232, 236, 242), 1f)) e.Graphics.DrawPath(pen, p); }
                }
            }
            Color fore = _selected ? UiKit.Accent : Color.FromArgb(78, 89, 105);
            using (Font f = UiKit.IconFont(11f))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                UiKit.DrawCentered(e.Graphics, _glyph, f, fore, new RectangleF(10, 0, 28, Height), sf);
            }
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Near;
                sf.LineAlignment = StringAlignment.Center;
                using (SolidBrush b = new SolidBrush(fore))
                    e.Graphics.DrawString(Text, Font, b, new RectangleF(42, 0, Width - 46, Height), sf);
            }
        }
        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    }

    internal sealed class AppIconBox : Control
    {
        private readonly Icon _icon;
        private readonly int _size;
        public AppIconBox(Icon icon, int size)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            _icon = icon;
            _size = size;
            Size = new Size(size, size);
            TabStop = false;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            UiKit.HiQ(e.Graphics);
            if (_icon != null)
            {
                try { e.Graphics.DrawIcon(_icon, new Rectangle(0, 0, _size, _size)); return; } catch { }
            }
            using (GraphicsPath p = UiKit.RoundRect(new RectangleF(0, 0, _size, _size), _size * 0.24f))
            using (SolidBrush b = new SolidBrush(UiKit.Accent)) e.Graphics.FillPath(b, p);
        }
    }

    internal sealed class SettingsForm : Form
    {
        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private readonly ChildForm _main;
        private readonly Icon _appIcon;
        private readonly NavItem[] _nav = new NavItem[3];
        private readonly Panel[] _pages = new Panel[3];
        private int _page = -1;

        // 常规
        private ResolutionDropdown _resCombo;
        private bool _resSyncing;
        private ToggleSwitch _fitToggle, _fullToggle;
        private PillButton _cadBtn;
        private Label _cadHint;
        private PillButton _closeAskBtn, _closeTrayBtn, _closeExitBtn;
        private PillButton _vCloseAskBtn, _vCloseMinBtn, _vCloseDiscBtn;

        // 键盘
        private ModernCard _kbCard;
        private ToggleSwitch _hkEnable;
        private readonly Label[] _rowName = new Label[4];
        private readonly Label[] _rowStatus = new Label[4];
        private readonly IconButton[] _rowEdit = new IconButton[4];
        private readonly List<Control>[] _rowChips = new List<Control>[4];
        private int _captureRow = -1;

        private const int CardW = 664;
        private const int KbRowsY = 78;
        private const int KbRowH = 56;

        public SettingsForm(ChildForm main)
        {
            _main = main;
            try { _appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { _appIcon = null; }
            for (int i = 0; i < 4; i++) _rowChips[i] = new List<Control>();
            Text = "设置 - 洪宰妙妙屋";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            ClientSize = new Size(920, 694);
            BackColor = UiKit.FormBg;
            Font = UiKit.UIFont(9.5f, FontStyle.Regular);
            KeyPreview = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BuildUi();
            ShowPage(0);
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

        private void StartDrag()
        {
            ReleaseCapture();
            SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero); // WM_NCLBUTTONDOWN / HTCAPTION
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

        private static void AddCardHead(Control card, string glyph, string title, string sub)
        {
            GlyphBadge badge = new GlyphBadge(glyph);
            badge.Location = new Point(20, 14);
            badge.Size = new Size(34, 34);
            card.Controls.Add(badge);
            Label t = MakeLabel(title, 11f, FontStyle.Bold, UiKit.Text);
            t.Location = new Point(64, 13);
            card.Controls.Add(t);
            Label s = MakeLabel(sub, 8.5f, FontStyle.Regular, UiKit.SubText);
            s.Location = new Point(64, 37);
            s.MaximumSize = new Size(Math.Max(200, card.Width - 64 - 150), 0);
            card.Controls.Add(s);
        }

        private ToggleSwitch AddToggleRow(Control card, int y, string name, string sub)
        {
            Label ln = MakeLabel(name, 10.5f, FontStyle.Bold, UiKit.Text);
            ln.Location = new Point(20, y);
            card.Controls.Add(ln);
            Label ls = MakeLabel(sub, 8.5f, FontStyle.Regular, UiKit.SubText);
            ls.Location = new Point(20, y + 24);
            card.Controls.Add(ls);
            ToggleSwitch t = new ToggleSwitch();
            t.Location = new Point(card.Width - 20 - t.Width, y + 10);
            card.Controls.Add(t);
            return t;
        }

        private void BuildUi()
        {
            // ---- 左侧栏 ----
            Panel side = new Panel();
            side.Location = new Point(0, 0);
            side.Size = new Size(210, ClientSize.Height);
            side.BackColor = UiKit.SideBg;
            side.Paint += delegate(object s, PaintEventArgs pe)
            {
                using (Pen p = new Pen(Color.FromArgb(232, 235, 240))) pe.Graphics.DrawLine(p, side.Width - 1, 0, side.Width - 1, side.Height);
            };
            Controls.Add(side);

            AppIconBox ico = new AppIconBox(_appIcon, 24);
            ico.Location = new Point(18, 17);
            side.Controls.Add(ico);
            Label appName = MakeLabel("洪宰妙妙屋", 10.5f, FontStyle.Bold, UiKit.Text);
            appName.Location = new Point(50, 15);
            side.Controls.Add(appName);
            Label appVer = MakeLabel(_main.AppVersionText, 8.5f, FontStyle.Regular, UiKit.SubText);
            appVer.Location = new Point(50, 38);
            side.Controls.Add(appVer);
            AttachDrag(ico);
            AttachDrag(appName);
            AttachDrag(appVer);

            string[] navText = new string[] { "常规", "键盘", "关于" };
            string[] navGlyph = new string[] { "\uE713", "\uE765", "\uE946" };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                NavItem n = new NavItem(navGlyph[i], navText[i]);
                n.Location = new Point(12, 84 + i * 48);
                n.Size = new Size(186, 42);
                n.Click += delegate { ShowPage(idx); };
                side.Controls.Add(n);
                _nav[i] = n;
            }
            AttachDrag(side);

            // ---- 内容标题 ----
            Label head = MakeLabel("设置", 19f, FontStyle.Bold, UiKit.Text);
            head.Location = new Point(238, 26);
            Controls.Add(head);
            AttachDrag(head);
            CloseButton close = new CloseButton();
            close.Location = new Point(ClientSize.Width - 46, 14);
            close.Size = new Size(32, 32);
            close.Click += delegate { Close(); };
            Controls.Add(close);

            this.MouseDown += delegate(object s, MouseEventArgs me)
            {
                if (me.Button == MouseButtons.Left && me.Y < 70) StartDrag();
            };

            // ---- 页面 ----
            for (int i = 0; i < 3; i++)
            {
                Panel p = new Panel();
                p.Location = new Point(232, 88);
                p.Size = new Size(CardW, 590);
                p.BackColor = UiKit.FormBg;
                p.Visible = false;
                Controls.Add(p);
                _pages[i] = p;
            }
            BuildGeneral(_pages[0]);
            BuildKeyboard(_pages[1]);
            BuildAbout(_pages[2]);
        }

        private void BuildGeneral(Panel page)
        {
            ModernCard c1 = new ModernCard();
            c1.Location = new Point(0, 0);
            c1.Size = new Size(CardW, 292);
            page.Controls.Add(c1);
            AddCardHead(c1, "\uE7F4", "画面", "分辨率与显示方式（修改分辨率需要重新连接）");

            Label l1 = MakeLabel("分辨率", 10.5f, FontStyle.Bold, UiKit.Text);
            l1.Location = new Point(20, 68);
            c1.Controls.Add(l1);
            Label s1 = MakeLabel("选择虚拟桌面分辨率；已连接时会询问是否立即重新连接", 8.5f, FontStyle.Regular, UiKit.SubText);
            s1.Location = new Point(20, 92);
            c1.Controls.Add(s1);

            Rectangle scr = Screen.FromControl(this).Bounds;
            int sw = scr.Width, sh = scr.Height;
            _resCombo = new ResolutionDropdown();
            _resCombo.Location = new Point(20, 118);
            _resCombo.Size = new Size(300, 40);
            _resCombo.Options.AddRange(BuildResolutionOptions(sw, sh, _main.ResWidth, _main.ResHeight));
            _resCombo.SelectedIndexChanged += delegate
            {
                if (_resSyncing) return;
                ResolutionOption opt = _resCombo.Selected;
                if (opt == null) return;
                if (opt.Custom) { BeginInvoke(new MethodInvoker(OpenCustomResolutionDialog)); return; }
                SelectResolution(opt.W, opt.H);
            };
            c1.Controls.Add(_resCombo);
            Label lres = MakeLabel("按本机屏幕 " + sw + "×" + sh + " 筛选 · 只列常用分辨率", 8.4f, FontStyle.Regular, UiKit.SubText);
            lres.Location = new Point(332, 129);
            c1.Controls.Add(lres);

            _fitToggle = AddToggleRow(c1, 176, "适应窗口（自动缩放）", "自动缩放虚拟桌面画面到窗口大小");
            _fitToggle.Checked = _main.FitEnabled;
            _fitToggle.CheckedChanged += delegate { _main.SetFitFromSettings(_fitToggle.Checked); };
            _fullToggle = AddToggleRow(c1, 228, "全屏显示", "全屏显示虚拟桌面，隐藏所有界面元素");
            _fullToggle.Checked = _main.FullscreenOn;
            _fullToggle.CheckedChanged += delegate
            {
                _main.ToggleFullscreenFromSettings();
                _fullToggle.Checked = _main.FullscreenOn;
            };

            ModernCard c2 = new ModernCard();
            c2.Location = new Point(0, 304);
            c2.Size = new Size(CardW, 118);
            page.Controls.Add(c2);
            AddCardHead(c2, "\uE756", "操作", "向虚拟桌面发送系统按键");
            Label ln = MakeLabel("发送 Ctrl+Alt+Del", 10.5f, FontStyle.Bold, UiKit.Text);
            ln.Location = new Point(20, 62);
            c2.Controls.Add(ln);
            Label ls = MakeLabel("发送 Ctrl+Alt+Del（等效 Ctrl+Alt+End）；会先关闭本设置窗口", 8.5f, FontStyle.Regular, UiKit.SubText);
            ls.Location = new Point(20, 86);
            c2.Controls.Add(ls);
            PillButton send = new PillButton("发送", PillButton.Style.Ghost, 84, 32);
            send.Location = new Point(CardW - 20 - 84, 66);
            send.Click += delegate { _main.CloseAndSendCad(); };
            c2.Controls.Add(send);
            _cadBtn = send;
            _cadHint = MakeLabel("（连接后可用）", 8f, FontStyle.Regular, UiKit.SubText);
            _cadHint.Location = new Point(20, 102);
            c2.Controls.Add(_cadHint);

            // ---- 关闭窗口时的行为（主窗口 / 虚拟桌面窗口） ----
            ModernCard c3 = new ModernCard();
            c3.Location = new Point(0, 434);
            c3.Size = new Size(CardW, 146);
            page.Controls.Add(c3);
            AddCardHead(c3, "\uE8BB", "关闭窗口时", "点击关闭按钮时的动作（对话框里勾选“记住选择”也会同步到这里）");

            Label lc1 = MakeLabel("关闭主窗口", 10.5f, FontStyle.Bold, UiKit.Text);
            lc1.Location = new Point(20, 63);
            c3.Controls.Add(lc1);
            _closeAskBtn = new PillButton("每次询问", PillButton.Style.Ghost, 92, 30);
            _closeAskBtn.Location = new Point(156, 58);
            _closeAskBtn.Click += delegate { _main.CloseAction = "ask"; RefreshClosePills(); };
            c3.Controls.Add(_closeAskBtn);
            _closeTrayBtn = new PillButton("最小化到托盘区", PillButton.Style.Ghost, 128, 30);
            _closeTrayBtn.Location = new Point(254, 58);
            _closeTrayBtn.Click += delegate { _main.CloseAction = "tray"; RefreshClosePills(); };
            c3.Controls.Add(_closeTrayBtn);
            _closeExitBtn = new PillButton("退出应用", PillButton.Style.Ghost, 92, 30);
            _closeExitBtn.Location = new Point(388, 58);
            _closeExitBtn.Click += delegate { _main.CloseAction = "exit"; RefreshClosePills(); };
            c3.Controls.Add(_closeExitBtn);

            Label lc2 = MakeLabel("关闭虚拟桌面窗口", 10.5f, FontStyle.Bold, UiKit.Text);
            lc2.Location = new Point(20, 103);
            c3.Controls.Add(lc2);
            _vCloseAskBtn = new PillButton("每次询问", PillButton.Style.Ghost, 92, 30);
            _vCloseAskBtn.Location = new Point(156, 98);
            _vCloseAskBtn.Click += delegate { _main.CloseViewerAction = "ask"; RefreshClosePills(); };
            c3.Controls.Add(_vCloseAskBtn);
            _vCloseMinBtn = new PillButton("最小化到通知栏", PillButton.Style.Ghost, 128, 30);
            _vCloseMinBtn.Location = new Point(254, 98);
            _vCloseMinBtn.Click += delegate { _main.CloseViewerAction = "minimize"; RefreshClosePills(); };
            c3.Controls.Add(_vCloseMinBtn);
            _vCloseDiscBtn = new PillButton("断开连接", PillButton.Style.Ghost, 92, 30);
            _vCloseDiscBtn.Location = new Point(388, 98);
            _vCloseDiscBtn.Click += delegate { _main.CloseViewerAction = "disconnect"; RefreshClosePills(); };
            c3.Controls.Add(_vCloseDiscBtn);
        }
        private void RefreshClosePills()
        {
            string a = _main.CloseAction;
            if (_closeAskBtn != null) _closeAskBtn.Kind = a == "ask" ? PillButton.Style.Primary : PillButton.Style.Ghost;
            if (_closeTrayBtn != null) _closeTrayBtn.Kind = a == "tray" ? PillButton.Style.Primary : PillButton.Style.Ghost;
            if (_closeExitBtn != null) _closeExitBtn.Kind = a == "exit" ? PillButton.Style.Primary : PillButton.Style.Ghost;
            string va = _main.CloseViewerAction;
            if (_vCloseAskBtn != null) _vCloseAskBtn.Kind = va == "ask" ? PillButton.Style.Primary : PillButton.Style.Ghost;
            if (_vCloseMinBtn != null) _vCloseMinBtn.Kind = va == "minimize" ? PillButton.Style.Primary : PillButton.Style.Ghost;
            if (_vCloseDiscBtn != null) _vCloseDiscBtn.Kind = va == "disconnect" ? PillButton.Style.Primary : PillButton.Style.Ghost;
        }

        private void BuildKeyboard(Panel page)
        {
            ModernCard c0 = new ModernCard();
            c0.Location = new Point(0, 0);
            c0.Size = new Size(CardW, 92);
            page.Controls.Add(c0);
            AddCardHead(c0, "\uE765", "全局快捷键", "启用后，下面的功能快捷键在主机本地生效，不会发送到虚拟桌面");
            _hkEnable = new ToggleSwitch();
            _hkEnable.Location = new Point(CardW - 20 - _hkEnable.Width, 22);
            _hkEnable.Checked = _main.HotkeyEnabled;
            _hkEnable.CheckedChanged += delegate
            {
                _main.HotkeyEnabled = _hkEnable.Checked;
                RefreshHotkeyRows();
            };
            c0.Controls.Add(_hkEnable);

            _kbCard = new ModernCard();
            _kbCard.Location = new Point(0, 108);
            _kbCard.Size = new Size(CardW, KbRowsY + 4 * KbRowH + 6);
            page.Controls.Add(_kbCard);
            AddCardHead(_kbCard, "\uE765", "功能快捷键", "按以下快捷键时，仅在主机本地触发对应功能，不会发送到虚拟桌面");
            PillButton restore = new PillButton("还原默认按键", PillButton.Style.Ghost, 112, 30);
            restore.Location = new Point(CardW - 20 - 112, 16);
            restore.Click += delegate
            {
                _captureRow = -1;
                _main.RestoreDefaultHotkeysFromSettings();
                RefreshHotkeyRows();
            };
            _kbCard.Controls.Add(restore);

            for (int i = 0; i < 4; i++)
            {
                int row = i;
                int y = KbRowsY + i * KbRowH;
                Label nm = MakeLabel(ChildForm.HotkeyActionNames[i], 10.5f, FontStyle.Bold, UiKit.Text);
                nm.Location = new Point(64, y + 7);
                _kbCard.Controls.Add(nm);
                _rowName[i] = nm;
                Label st = MakeLabel("", 8.5f, FontStyle.Regular, UiKit.SubText);
                st.Location = new Point(64, y + 30);
                _kbCard.Controls.Add(st);
                _rowStatus[i] = st;
                IconButton edit = new IconButton("\uE70F", 28);
                edit.Location = new Point(CardW - 20 - 28, y + 14);
                edit.Click += delegate { BeginCapture(row); };
                _kbCard.Controls.Add(edit);
                _rowEdit[i] = edit;
                if (i < 3)
                {
                    Panel div = new Panel();
                    div.BackColor = UiKit.Divider;
                    div.Location = new Point(20, y + KbRowH - 1);
                    div.Size = new Size(CardW - 40, 1);
                    _kbCard.Controls.Add(div);
                }
            }
        }

        private void BuildAbout(Panel page)
        {
            ModernCard c1 = new ModernCard();
            c1.Location = new Point(0, 0);
            c1.Size = new Size(CardW, 150);
            page.Controls.Add(c1);
            AppIconBox ico = new AppIconBox(_appIcon, 52);
            ico.Location = new Point(22, 24);
            c1.Controls.Add(ico);
            Label t = MakeLabel("洪宰妙妙屋", 14f, FontStyle.Bold, UiKit.Text);
            t.Location = new Point(92, 22);
            c1.Controls.Add(t);
            Label v = MakeLabel("版本 " + _main.AppVersionText, 10f, FontStyle.Bold, UiKit.AccentText);
            v.Location = new Point(92, 56);
            c1.Controls.Add(v);
            Label d1 = MakeLabel("独立的 Windows 虚拟桌面，和主桌面互不干扰", 9f, FontStyle.Regular, UiKit.SubText);
            d1.Location = new Point(92, 86);
            c1.Controls.Add(d1);
            Label d2 = MakeLabel("单文件 HZHouse.exe · .NET Framework 4.8", 9f, FontStyle.Regular, UiKit.SubText);
            d2.Location = new Point(92, 108);
            c1.Controls.Add(d2);

            ModernCard c2 = new ModernCard();
            c2.Location = new Point(0, 166);
            c2.Size = new Size(CardW, 176);
            page.Controls.Add(c2);
            AddCardHead(c2, "\uE8A5", "文件与说明", "配置、日志与使用说明");
            Label g1 = MakeLabel("使用说明", 10.5f, FontStyle.Bold, UiKit.Text);
            g1.Location = new Point(20, 64);
            c2.Controls.Add(g1);
            Label g2 = MakeLabel("内置使用说明（在窗口里直接查看）", 8.5f, FontStyle.Regular, UiKit.SubText);
            g2.Location = new Point(20, 87);
            c2.Controls.Add(g2);
            PillButton guide = new PillButton("查看说明", PillButton.Style.Ghost, 96, 32);
            guide.Location = new Point(CardW - 20 - 96, 68);
            guide.Click += delegate { _main.OpenGuideFromSettings(); };
            c2.Controls.Add(guide);

            Label lg1 = MakeLabel("配置与日志目录", 10.5f, FontStyle.Bold, UiKit.Text);
            lg1.Location = new Point(20, 128);
            c2.Controls.Add(lg1);
            Label lg2 = MakeLabel(_main.LogDirPath, 8.5f, FontStyle.Regular, UiKit.SubText);
            lg2.Location = new Point(20, 151);
            lg2.MaximumSize = new Size(440, 0);
            c2.Controls.Add(lg2);
            PillButton dir = new PillButton("打开目录", PillButton.Style.Ghost, 96, 32);
            dir.Location = new Point(CardW - 20 - 96, 132);
            dir.Click += delegate { _main.OpenLogDir(); };
            c2.Controls.Add(dir);
        }

        private void ShowPage(int idx)
        {
            if (idx < 0 || idx > 2) return;
            if (_captureRow >= 0) { _captureRow = -1; RefreshHotkeyRows(); }
            _page = idx;
            for (int i = 0; i < 3; i++)
            {
                _pages[i].Visible = (i == idx);
                _nav[i].Selected = (i == idx);
            }
            if (idx == 0)
            {
                RefreshResolutionSelection();
                _fitToggle.Checked = _main.FitEnabled;
                _fullToggle.Checked = _main.FullscreenOn;
                bool conn = _main.IsConnected;
                _fullToggle.Enabled = conn;
                if (_cadBtn != null) _cadBtn.Enabled = conn;
                if (_cadHint != null) _cadHint.Visible = !conn;
                RefreshClosePills();
            }
            else if (idx == 1) RefreshHotkeyRows();
        }

        private void RefreshResolutionSelection()
        {
            if (_resCombo == null) return;
            int cw = _main.ResWidth, ch = _main.ResHeight;
            int idx = -1;
            for (int i = 0; i < _resCombo.Options.Count; i++)
            {
                if (_resCombo.Options[i].W == cw && _resCombo.Options[i].H == ch) { idx = i; break; }
            }
            _resSyncing = true;
            try { _resCombo.SelectedIndex = idx; } finally { _resSyncing = false; }
        }

        private void SelectResolution(int w, int h)
        {
            _main.SetResolutionFromSettings(w, h, this);
            RefreshResolutionSelection();
        }

        private static bool HasRes(List<ResolutionOption> list, int w, int h)
        {
            for (int i = 0; i < list.Count; i++) if (list[i].W == w && list[i].H == h) return true;
            return false;
        }

        // 先检测实际屏幕，再列出不超过屏幕大小的常用分辨率（含本机屏幕本身与当前设置值）
        private static List<ResolutionOption> BuildResolutionOptions(int screenW, int screenH, int curW, int curH)
        {
            List<ResolutionOption> list = new List<ResolutionOption>();
            list.Add(new ResolutionOption { W = screenW, H = screenH, Note = "本机屏幕" });
            int[][] commons = new int[][]
            {
                new int[] { 1024, 768 }, new int[] { 1280, 720 }, new int[] { 1280, 800 }, new int[] { 1280, 1024 },
                new int[] { 1366, 768 }, new int[] { 1440, 900 }, new int[] { 1600, 900 }, new int[] { 1600, 1200 },
                new int[] { 1680, 1050 }, new int[] { 1920, 1080 }, new int[] { 1920, 1200 }, new int[] { 2048, 1152 },
                new int[] { 2560, 1080 }, new int[] { 2560, 1440 }, new int[] { 2560, 1600 }, new int[] { 2880, 1620 },
                new int[] { 3200, 1800 }, new int[] { 3440, 1440 }, new int[] { 3840, 1080 }, new int[] { 3840, 2160 }
            };
            foreach (int[] r in commons)
            {
                if (r[0] > screenW || r[1] > screenH) continue;
                if (HasRes(list, r[0], r[1])) continue;
                list.Add(new ResolutionOption { W = r[0], H = r[1] });
            }
            if (curW > 0 && curH > 0 && !HasRes(list, curW, curH)) list.Add(new ResolutionOption { W = curW, H = curH, Note = "当前设置" });
            list.Sort(delegate(ResolutionOption a, ResolutionOption b)
            {
                int c = (a.W * a.H).CompareTo(b.W * b.H);
                if (c != 0) return c;
                return a.W.CompareTo(b.W);
            });
            list.Add(new ResolutionOption { Custom = true }); // 最后一项：自定义分辨率…
            return list;
        }

        private void OpenCustomResolutionDialog()
        {
            RefreshResolutionSelection(); // 先还原成当前分辨率，等用户在对话框里确认
            using (CustomResolutionDialog dlg = new CustomResolutionDialog(_main.ResWidth, _main.ResHeight))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                int w = dlg.WidthValue, h = dlg.HeightValue;
                ResolutionOption opt = null;
                for (int i = 0; i < _resCombo.Options.Count; i++)
                {
                    ResolutionOption o = _resCombo.Options[i];
                    if (!o.Custom && o.W == w && o.H == h) { opt = o; break; }
                }
                if (opt == null)
                {
                    opt = new ResolutionOption { W = w, H = h, Note = "自定义" };
                    // 插到“自定义…”项之前，按面积排序
                    int idx = _resCombo.Options.Count - 1;
                    while (idx > 0 && !_resCombo.Options[idx - 1].Custom && _resCombo.Options[idx - 1].W * _resCombo.Options[idx - 1].H > w * h) idx--;
                    _resCombo.Options.Insert(idx, opt);
                }
                SelectResolution(w, h);
                RefreshResolutionSelection();
            }
        }

        private static List<string> HotkeyParts(Hotkey hk)
        {
            List<string> parts = new List<string>();
            if (hk == null) return parts;
            if ((hk.Mods & HotkeyUtil.MOD_CONTROL) != 0) parts.Add("Ctrl");
            if ((hk.Mods & HotkeyUtil.MOD_ALT) != 0) parts.Add("Alt");
            if ((hk.Mods & HotkeyUtil.MOD_SHIFT) != 0) parts.Add("Shift");
            if ((hk.Mods & HotkeyUtil.MOD_WIN) != 0) parts.Add("Win");
            parts.Add(HotkeyUtil.KeyName(hk.Vk));
            return parts;
        }

        private void RefreshHotkeyRows()
        {
            if (_kbCard == null) return;
            Hotkey[] hks = _main.GetHotkeys();
            bool enabled = _main.HotkeyEnabled;
            for (int i = 0; i < 4; i++)
            {
                foreach (Control c in _rowChips[i])
                {
                    _kbCard.Controls.Remove(c);
                    c.Dispose();
                }
                _rowChips[i].Clear();
                bool capturing = _captureRow == i;
                int y = KbRowsY + i * KbRowH;
                if (!capturing && hks[i] != null)
                {
                    List<string> parts = HotkeyParts(hks[i]);
                    List<KeyChip> chips = new List<KeyChip>();
                    int total = 0;
                    foreach (string p in parts)
                    {
                        KeyChip kc = new KeyChip(p);
                        chips.Add(kc);
                        total += kc.Width + 6;
                    }
                    total -= 6;
                    int cx = CardW - 20 - 28 - 10 - total;
                    foreach (KeyChip kc in chips)
                    {
                        kc.Location = new Point(cx, y + 15);
                        int row = i;
                        kc.Click += delegate { BeginCapture(row); };
                        _kbCard.Controls.Add(kc);
                        _rowChips[i].Add(kc);
                        cx += kc.Width + 6;
                    }
                }
                if (capturing)
                {
                    _rowStatus[i].Text = "请按下新的组合键…（Esc 取消）";
                    _rowStatus[i].ForeColor = UiKit.Accent;
                }
                else if (!enabled)
                {
                    _rowStatus[i].Text = "已关闭（全局快捷键未启用）";
                    _rowStatus[i].ForeColor = UiKit.SubText;
                }
                else
                {
                    string err = _main.ValidateHotkeyForSettings(hks[i], i);
                    if (err == null) { _rowStatus[i].Text = "可用"; _rowStatus[i].ForeColor = UiKit.Green; }
                    else { _rowStatus[i].Text = "冲突：" + err; _rowStatus[i].ForeColor = UiKit.Red; }
                }
            }
        }

        private void BeginCapture(int row)
        {
            _captureRow = row;
            RefreshHotkeyRows();
            Activate();
            Focus();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (_captureRow >= 0)
            {
                Keys k = keyData & Keys.KeyCode;
                if (k == Keys.Escape && (keyData & (Keys.Alt | Keys.Control | Keys.Shift)) == 0)
                {
                    _captureRow = -1;
                    RefreshHotkeyRows();
                    return true;
                }
                if (HotkeyUtil.IsModifierOnly(keyData)) return true;
                Hotkey hk = HotkeyUtil.FromKeys(keyData);
                if (hk != null)
                {
                    int row = _captureRow;
                    string err = _main.ValidateHotkeyForSettings(hk, row);
                    if (err != null)
                    {
                        _rowStatus[row].Text = "冲突：" + err + "（请换一个组合键，Esc 取消）";
                        _rowStatus[row].ForeColor = UiKit.Red;
                        return true;
                    }
                    _main.ApplyHotkeyFromSettings(row, hk);
                    _captureRow = -1;
                    RefreshHotkeyRows();
                    return true;
                }
                return true;
            }
            if (keyData == Keys.Escape)
            {
                Close();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _captureRow = -1;
            base.OnFormClosed(e);
        }
    }

    // ===== 分辨率下拉框（先检测实际屏幕，按屏幕大小筛选常用分辨率） =====

    internal sealed class ResolutionOption
    {
        public int W, H;
        public string Note; // 例如 "本机屏幕" / "当前设置" / "自定义"
        public bool Custom; // 列表最后一项“自定义分辨率…”
    }

    internal sealed class ResolutionDropdown : Control
    {
        public readonly List<ResolutionOption> Options = new List<ResolutionOption>();
        private int _index = -1;
        private bool _hover, _open;
        private ResolutionPopup _popup;
        public event EventHandler SelectedIndexChanged;

        public ResolutionDropdown()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = Color.White;
            Font = UiKit.UIFont(10.5f, FontStyle.Bold);
            Cursor = Cursors.Hand;
            TabStop = true;
            Size = new Size(300, 40);
        }

        public int SelectedIndex
        {
            get { return _index; }
            set
            {
                if (_index == value) return;
                _index = value;
                Invalidate();
                EventHandler h = SelectedIndexChanged;
                if (h != null) h(this, EventArgs.Empty);
            }
        }

        public ResolutionOption Selected
        {
            get { return _index >= 0 && _index < Options.Count ? Options[_index] : null; }
        }

        public static string AspectText(int w, int h)
        {
            if (h <= 0 || w <= 0) return "";
            double r = (double)w / h;
            if (Math.Abs(r - 16.0 / 9) < 0.015) return "16:9";
            if (Math.Abs(r - 16.0 / 10) < 0.015) return "16:10";
            if (Math.Abs(r - 4.0 / 3) < 0.015) return "4:3";
            if (Math.Abs(r - 5.0 / 4) < 0.015) return "5:4";
            if (Math.Abs(r - 21.0 / 9) < 0.08) return "21:9";
            int a = w, b = h;
            while (b != 0) { int tt = a % b; a = b; b = tt; }
            return (w / a) + ":" + (h / a);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            UiKit.HiQ(e.Graphics);
            e.Graphics.Clear(BackColor);
            bool active = _open || _hover || Focused;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath p = UiKit.RoundRect(r, 8f))
            {
                using (SolidBrush b = new SolidBrush(_open ? Color.FromArgb(247, 251, 255) : (_hover ? Color.FromArgb(250, 252, 255) : Color.White)))
                    e.Graphics.FillPath(b, p);
                using (Pen pen = new Pen(active ? UiKit.Accent : UiKit.GhostBorder, 1f)) e.Graphics.DrawPath(pen, p);
            }
            ResolutionOption o = Selected;
            string main = o == null ? "选择分辨率" : (o.Custom ? "自定义分辨率…" : (o.W + " × " + o.H));
            using (StringFormat sf = new StringFormat())
            {
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                using (SolidBrush b = new SolidBrush(o != null ? UiKit.Text : UiKit.SubText))
                    e.Graphics.DrawString(main, Font, b, new RectangleF(14, 0, Width - 126, Height), sf);
            }
            using (Font icon = UiKit.IconFont(8.5f))
            using (StringFormat cf = new StringFormat())
            {
                cf.Alignment = StringAlignment.Center;
                cf.LineAlignment = StringAlignment.Center;
                UiKit.DrawCentered(e.Graphics, "\uE70D", icon, active ? UiKit.Accent : UiKit.SubText, new RectangleF(Width - 32, 0, 20, Height), cf);
            }
            if (o != null && !o.Custom)
            {
                using (Font small = UiKit.UIFont(8.5f, FontStyle.Regular))
                {
                    float right = Width - 38;
                    string ratio = AspectText(o.W, o.H);
                    if (ratio.Length > 0)
                    {
                        using (StringFormat rf = new StringFormat())
                        {
                            rf.Alignment = StringAlignment.Far;
                            rf.LineAlignment = StringAlignment.Center;
                            rf.FormatFlags = StringFormatFlags.NoWrap;
                            using (SolidBrush b = new SolidBrush(UiKit.SubText))
                                e.Graphics.DrawString(ratio, small, b, new RectangleF(right - 48, 0, 48, Height), rf);
                        }
                        right -= 56;
                    }
                    if (!string.IsNullOrEmpty(o.Note))
                    {
                        SizeF sz = e.Graphics.MeasureString(o.Note, small);
                        float cw = (float)Math.Ceiling(sz.Width) + 12f;
                        RectangleF cr = new RectangleF(right - cw, (Height - 21) / 2f, cw, 21f);
                        using (GraphicsPath cp = UiKit.RoundRect(cr, 5f))
                        using (SolidBrush cb = new SolidBrush(UiKit.AccentSoft)) e.Graphics.FillPath(cb, cp);
                        using (StringFormat csf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                        using (SolidBrush cb = new SolidBrush(UiKit.AccentText))
                            e.Graphics.DrawString(o.Note, small, cb, cr, csf);
                    }
                }
            }
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { if (!_open) _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left) { Focus(); TogglePopup(); }
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { TogglePopup(); e.Handled = true; }
        }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        public void TogglePopup()
        {
            if (_popup != null) { _popup.Close(); return; }
            if (Options.Count == 0) return;
            ResolutionPopup popup = new ResolutionPopup(this);
            int w = Width;
            int h = ResolutionPopup.Pad * 2 + Options.Count * ResolutionPopup.RowH;
            Rectangle wa = Screen.FromControl(this).WorkingArea;
            Point tl = PointToScreen(new Point(0, 0));
            int x = Math.Max(wa.Left, Math.Min(tl.X, wa.Right - w));
            int y = tl.Y + Height + 4;
            if (y + h > wa.Bottom) y = tl.Y - h - 4;
            if (y < wa.Top) y = wa.Top;
            popup.Bounds = new Rectangle(x, y, w, h);
            _popup = popup;
            popup.FormClosed += delegate { if (_popup == popup) { _popup = null; _open = false; _hover = false; Invalidate(); } };
            _open = true;
            Invalidate();
            Form owner = FindForm();
            if (owner != null) popup.Show(owner); else popup.Show();
        }

        internal void PickIndex(int idx)
        {
            if (idx < 0 || idx >= Options.Count) return;
            SelectedIndex = idx;
        }
    }

    internal sealed class ResolutionPopup : Form
    {
        public const int RowH = 36;
        public const int Pad = 6;
        private readonly ResolutionDropdown _owner;
        private int _hover = -1;

        public ResolutionPopup(ResolutionDropdown owner)
        {
            _owner = owner;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            BackColor = Color.White;
            KeyPreview = true;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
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
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            using (GraphicsPath p = UiKit.RoundRect(new RectangleF(0, 0, Width, Height), 8f))
                Region = new Region(p);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            UiKit.HiQ(e.Graphics);
            e.Graphics.Clear(Color.White);
            using (Pen pen = new Pen(UiKit.GhostBorder, 1f))
            using (GraphicsPath p = UiKit.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), 8f))
                e.Graphics.DrawPath(pen, p);
            using (Font small = UiKit.UIFont(8.5f, FontStyle.Regular))
            using (Font bold = UiKit.UIFont(10f, FontStyle.Bold))
            using (Font normal = UiKit.UIFont(10f, FontStyle.Regular))
            using (Font icon = UiKit.IconFont(9f))
            {
                for (int i = 0; i < _owner.Options.Count; i++)
                {
                    ResolutionOption o = _owner.Options[i];
                    Rectangle row = new Rectangle(Pad, Pad + i * RowH, Width - Pad * 2, RowH);
                    bool sel = i == _owner.SelectedIndex;
                    bool hov = i == _hover;
                    if (o.Custom)
                    {
                        using (Pen sep = new Pen(UiKit.Divider, 1f)) e.Graphics.DrawLine(sep, row.X + 8, row.Y + 1, row.Right - 8, row.Y + 1);
                        if (hov)
                        {
                            using (GraphicsPath rp = UiKit.RoundRect(new RectangleF(row.X, row.Y + 2, row.Width, row.Height - 3), 6f))
                            using (SolidBrush b = new SolidBrush(UiKit.AccentSoft)) e.Graphics.FillPath(b, rp);
                        }
                        using (StringFormat sf0 = new StringFormat())
                        {
                            sf0.LineAlignment = StringAlignment.Center;
                            sf0.FormatFlags = StringFormatFlags.NoWrap;
                            using (SolidBrush b = new SolidBrush(hov ? UiKit.AccentText : UiKit.SubText))
                                e.Graphics.DrawString("＋ 自定义分辨率…", normal, b, new RectangleF(row.X + 10, row.Y, row.Width - 20, row.Height), sf0);
                        }
                        continue;
                    }
                    if (hov || sel)
                    {
                        using (GraphicsPath rp = UiKit.RoundRect(new RectangleF(row.X, row.Y + 1, row.Width, row.Height - 2), 6f))
                        using (SolidBrush b = new SolidBrush(hov ? UiKit.AccentSoft : Color.FromArgb(246, 249, 253)))
                            e.Graphics.FillPath(b, rp);
                    }
                    using (StringFormat sf = new StringFormat())
                    {
                        sf.LineAlignment = StringAlignment.Center;
                        sf.FormatFlags = StringFormatFlags.NoWrap;
                        using (SolidBrush b = new SolidBrush(sel ? UiKit.AccentText : UiKit.Text))
                            e.Graphics.DrawString(o.W + " × " + o.H, sel ? bold : normal, b, new RectangleF(row.X + 10, row.Y, row.Width - 120, row.Height), sf);
                    }
                    float right = row.Right - 8;
                    if (sel)
                    {
                        using (StringFormat cf = new StringFormat())
                        {
                            cf.Alignment = StringAlignment.Center;
                            cf.LineAlignment = StringAlignment.Center;
                            UiKit.DrawCentered(e.Graphics, "\uE73E", icon, UiKit.Accent, new RectangleF(right - 18, row.Y, 18, row.Height), cf);
                        }
                        right -= 24;
                    }
                    string ratio = ResolutionDropdown.AspectText(o.W, o.H);
                    if (ratio.Length > 0)
                    {
                        using (StringFormat rf = new StringFormat())
                        {
                            rf.Alignment = StringAlignment.Far;
                            rf.LineAlignment = StringAlignment.Center;
                            rf.FormatFlags = StringFormatFlags.NoWrap;
                            using (SolidBrush b = new SolidBrush(UiKit.SubText))
                                e.Graphics.DrawString(ratio, small, b, new RectangleF(right - 52, row.Y, 52, row.Height), rf);
                        }
                        right -= 58;
                    }
                    if (!string.IsNullOrEmpty(o.Note))
                    {
                        SizeF sz = e.Graphics.MeasureString(o.Note, small);
                        float cw = (float)Math.Ceiling(sz.Width) + 12f;
                        RectangleF cr = new RectangleF(right - cw, row.Y + (row.Height - 21) / 2f, cw, 21f);
                        using (GraphicsPath cp = UiKit.RoundRect(cr, 5f))
                        using (SolidBrush cb = new SolidBrush(UiKit.AccentSoft)) e.Graphics.FillPath(cb, cp);
                        using (StringFormat csf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                        using (SolidBrush cb = new SolidBrush(UiKit.AccentText))
                            e.Graphics.DrawString(o.Note, small, cb, cr, csf);
                    }
                }
            }
        }
        private int IndexAt(int y)
        {
            int i = (y - Pad) / RowH;
            return (y >= Pad && i >= 0 && i < _owner.Options.Count) ? i : -1;
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int i = IndexAt(e.Y);
            if (i != _hover) { _hover = i; Invalidate(); }
        }
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hover != -1) { _hover = -1; Invalidate(); }
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                int i = IndexAt(e.Y);
                if (i >= 0) { _owner.PickIndex(i); Close(); }
            }
        }
        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            Close();
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) Close();
        }
    }

    // 自定义分辨率对话框：宽 640–7680、高 480–4320
    internal sealed class CustomResolutionDialog : Form
    {
        private readonly TextBox _wBox, _hBox;
        public int WidthValue, HeightValue;

        public CustomResolutionDialog(int curW, int curH)
        {
            Text = "自定义分辨率";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(420, 250);
            BackColor = Color.White;
            Font = UiKit.UIFont(9.5f, FontStyle.Regular);
            KeyPreview = true;

            Label t = new Label();
            t.Text = "自定义虚拟桌面分辨率";
            t.Font = UiKit.UIFont(13f, FontStyle.Bold);
            t.ForeColor = UiKit.Text;
            t.AutoSize = true;
            t.Location = new Point(24, 20);
            Controls.Add(t);
            Label s = new Label();
            s.Text = "宽 640–7680、高 480–4320 的整数（像素）；已连接时确定后会询问是否立即重新连接。";
            s.Font = UiKit.UIFont(8.5f, FontStyle.Regular);
            s.ForeColor = UiKit.SubText;
            s.AutoSize = true;
            s.MaximumSize = new Size(372, 0);
            s.Location = new Point(24, 50);
            Controls.Add(s);

            Label lw = new Label();
            lw.Text = "宽度 (px)";
            lw.AutoSize = true;
            lw.Location = new Point(24, 92);
            lw.ForeColor = UiKit.Text;
            lw.Font = UiKit.UIFont(10f, FontStyle.Bold);
            Controls.Add(lw);
            _wBox = new TextBox();
            _wBox.Location = new Point(24, 118);
            _wBox.Size = new Size(150, 32);
            _wBox.Font = UiKit.UIFont(12f, FontStyle.Bold);
            _wBox.TextAlign = HorizontalAlignment.Center;
            _wBox.Text = curW.ToString();
            Controls.Add(_wBox);
            Label lx = new Label();
            lx.Text = "×";
            lx.AutoSize = true;
            lx.Location = new Point(190, 124);
            lx.ForeColor = UiKit.SubText;
            lx.Font = UiKit.UIFont(12f, FontStyle.Regular);
            Controls.Add(lx);
            Label lh = new Label();
            lh.Text = "高度 (px)";
            lh.AutoSize = true;
            lh.Location = new Point(228, 92);
            lh.ForeColor = UiKit.Text;
            lh.Font = UiKit.UIFont(10f, FontStyle.Bold);
            Controls.Add(lh);
            _hBox = new TextBox();
            _hBox.Location = new Point(228, 118);
            _hBox.Size = new Size(150, 32);
            _hBox.Font = UiKit.UIFont(12f, FontStyle.Bold);
            _hBox.TextAlign = HorizontalAlignment.Center;
            _hBox.Text = curH.ToString();
            Controls.Add(_hBox);

            PillButton ok = new PillButton("确定", PillButton.Style.Primary, 100, 34);
            ok.Location = new Point(ClientSize.Width - 24 - 100, 194);
            ok.Click += delegate { TryAccept(); };
            Controls.Add(ok);
            PillButton cancel = new PillButton("取消", PillButton.Style.Ghost, 80, 34);
            cancel.Location = new Point(ClientSize.Width - 24 - 100 - 8 - 80, 194);
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(cancel);

            _wBox.KeyDown += delegate(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { TryAccept(); e.Handled = true; } };
            _hBox.KeyDown += delegate(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { TryAccept(); e.Handled = true; } };
        }

        private void TryAccept()
        {
            int w, h;
            if (!int.TryParse(_wBox.Text.Trim(), out w) || w < 640 || w > 7680)
            {
                MessageBox.Show(this, "宽度需要是 640–7680 之间的整数。", "自定义分辨率", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _wBox.Focus(); _wBox.SelectAll(); return;
            }
            if (!int.TryParse(_hBox.Text.Trim(), out h) || h < 480 || h > 4320)
            {
                MessageBox.Show(this, "高度需要是 480–4320 之间的整数。", "自定义分辨率", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _hBox.Focus(); _hBox.SelectAll(); return;
            }
            WidthValue = w; HeightValue = h;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); }
        }
    }
}
