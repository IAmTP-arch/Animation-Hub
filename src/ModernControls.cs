using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AnimationHub
{
    public static class UiTheme
    {
        public static readonly Color BgDeep = Color.FromArgb(9, 11, 22);
        public static readonly Color BgPanel = Color.FromArgb(18, 22, 40);
        public static readonly Color BgCard = Color.FromArgb(28, 35, 64);
        public static readonly Color BgCardHover = Color.FromArgb(42, 52, 92);
        public static readonly Color BorderSubtle = Color.FromArgb(50, 62, 108);
        public static readonly Color AccentPink = Color.FromArgb(255, 86, 165);
        public static readonly Color AccentCyan = Color.FromArgb(72, 224, 234);
        public static readonly Color AccentPurple = Color.FromArgb(148, 102, 255);
        public static readonly Color AccentOrange = Color.FromArgb(255, 159, 64);
        public static readonly Color AccentMint = Color.FromArgb(78, 242, 184);
        public static readonly Color TextMain = Color.FromArgb(244, 246, 255);
        public static readonly Color TextMuted = Color.FromArgb(148, 162, 202);

        public static Color CategoryColor(string cat)
        {
            if (cat == "Popular") return AccentPink;
            if (cat == "Dance") return AccentCyan;
            if (cat == "Chaos") return AccentOrange;
            if (cat == "Acrobatic") return AccentPurple;
            return AccentMint;
        }

        public static GraphicsPath RoundPath(RectangleF r, float radius)
        {
            float rad = Math.Min(radius, Math.Min(r.Width, r.Height) / 2f);
            float d = rad * 2f;
            var path = new GraphicsPath();
            if (d <= 0.5f)
            {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    // Smooth anti-aliased rounded pill button (zero white WinForms chrome)
    public class PillButton : Control
    {
        private bool hovered;
        private bool pressed;

        public Color FillColor { get; set; }
        public Color FillColor2 { get; set; }
        public Color BorderColor { get; set; }
        public bool Active { get; set; }
        public int CornerRadius { get; set; }
        public bool UseGradient { get; set; }

        public PillButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            FillColor = UiTheme.BgCard;
            FillColor2 = UiTheme.AccentPurple;
            BorderColor = UiTheme.BorderSubtle;
            ForeColor = UiTheme.TextMain;
            BackColor = Color.Transparent;
            Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            CornerRadius = 14;
            Cursor = Cursors.Hand;
            Size = new Size(100, 34);
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            var rect = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
            if (pressed) rect.Inflate(-0.8f, -0.8f);

            using (var path = UiTheme.RoundPath(rect, CornerRadius))
            {
                if (Active || UseGradient)
                {
                    Color c1 = Active ? UiTheme.AccentPink : FillColor;
                    Color c2 = Active ? UiTheme.AccentPurple : FillColor2;
                    using (var br = new LinearGradientBrush(rect, c1, c2, 20f))
                    {
                        g.FillPath(br, path);
                    }
                }
                else
                {
                    Color c = hovered ? Lighten(FillColor, 18) : FillColor;
                    if (!Enabled) c = Color.FromArgb(24, 28, 48);
                    using (var br = new SolidBrush(c))
                    {
                        g.FillPath(br, path);
                    }
                }

                Color bCol = Active ? UiTheme.AccentCyan : (hovered ? Lighten(BorderColor, 35) : BorderColor);
                using (var pen = new Pen(bCol, Active ? 1.8f : 1f))
                {
                    g.DrawPath(pen, path);
                }
            }

            Color txtCol = Enabled ? ForeColor : UiTheme.TextMuted;
            TextRenderer.DrawText(g, Text, Font, new Rectangle(4, 0, Width - 8, Height), txtCol, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        private static Color Lighten(Color c, int amt)
        {
            return Color.FromArgb(c.A, Math.Min(255, c.R + amt), Math.Min(255, c.G + amt), Math.Min(255, c.B + amt));
        }
    }

    // Sleek custom dark slider (replaces ugly native Windows TrackBar)
    public class ModernSlider : Control
    {
        private int min = 0;
        private int max = 100;
        private int val = 50;
        private bool dragging;
        private bool hovered;

        public event EventHandler ValueChanged;

        public string Label { get; set; }
        public Func<int, string> ValueFormatter { get; set; }
        public int Minimum { get { return min; } set { min = value; Invalidate(); } }
        public int Maximum { get { return max; } set { max = value; Invalidate(); } }
        public int Value
        {
            get { return val; }
            set
            {
                int clamped = Math.Max(min, Math.Min(max, value));
                if (clamped != val)
                {
                    val = clamped;
                    Invalidate();
                    if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
                }
            }
        }

        public ModernSlider()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = UiTheme.BgPanel;
            ForeColor = UiTheme.TextMain;
            Font = new Font("Segoe UI", 8.8f, FontStyle.Bold);
            Size = new Size(260, 44);
            Cursor = Cursors.Hand;
        }

        private void UpdateFromMouse(int x)
        {
            float pad = 12f;
            float w = Math.Max(1f, Width - pad * 2f);
            float t = Math.Max(0f, Math.Min(1f, (x - pad) / w));
            Value = (int)Math.Round(min + t * (max - min));
        }

        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { dragging = true; UpdateFromMouse(e.X); } base.OnMouseDown(e); }
        protected override void OnMouseMove(MouseEventArgs e) { if (dragging) UpdateFromMouse(e.X); base.OnMouseMove(e); }
        protected override void OnMouseUp(MouseEventArgs e) { dragging = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            string vStr = ValueFormatter != null ? ValueFormatter(val) : val.ToString();
            TextRenderer.DrawText(g, Label ?? "", Font, new Rectangle(2, 0, Width - 70, 20), UiTheme.TextMuted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, vStr, Font, new Rectangle(Width - 95, 0, 93, 20), UiTheme.AccentCyan, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);

            float pad = 12f;
            float trackY = 30f;
            float trackW = Math.Max(10f, Width - pad * 2f);
            float frac = max > min ? (float)(val - min) / (max - min) : 0f;
            float thumbX = pad + frac * trackW;

            using (var bgPath = UiTheme.RoundPath(new RectangleF(pad, trackY - 3.5f, trackW, 7f), 3.5f))
            using (var bgBr = new SolidBrush(Color.FromArgb(40, 48, 86)))
            {
                g.FillPath(bgBr, bgPath);
            }

            if (frac > 0.01f)
            {
                var fillRect = new RectangleF(pad, trackY - 3.5f, Math.Max(7f, frac * trackW), 7f);
                using (var fillPath = UiTheme.RoundPath(fillRect, 3.5f))
                using (var fillBr = new LinearGradientBrush(fillRect, UiTheme.AccentPink, UiTheme.AccentCyan, 0f))
                {
                    g.FillPath(fillBr, fillPath);
                }
            }

            float r = (hovered || dragging) ? 8.5f : 7f;
            using (var glowBr = new SolidBrush(Color.FromArgb(70, UiTheme.AccentPink)))
            {
                g.FillEllipse(glowBr, thumbX - r - 3f, trackY - r - 3f, (r + 3f) * 2f, (r + 3f) * 2f);
            }
            using (var thumbBr = new SolidBrush(Color.White))
            {
                g.FillEllipse(thumbBr, thumbX - r, trackY - r, r * 2f, r * 2f);
            }
        }
    }

    // Modern smooth pill toggle switch
    public class ModernToggle : Control
    {
        private bool isChecked;
        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return isChecked; }
            set
            {
                if (isChecked != value)
                {
                    isChecked = value;
                    Invalidate();
                    if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
                }
            }
        }

        public ModernToggle()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = UiTheme.BgPanel;
            ForeColor = UiTheme.TextMain;
            Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            Size = new Size(260, 30);
            Cursor = Cursors.Hand;
        }

        protected override void OnClick(EventArgs e)
        {
            Checked = !Checked;
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            TextRenderer.DrawText(g, Text, Font, new Rectangle(2, 0, Width - 52, Height), ForeColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

            var pill = new RectangleF(Width - 44, (Height - 22) / 2f, 40, 22);
            using (var path = UiTheme.RoundPath(pill, 11f))
            {
                if (isChecked)
                {
                    using (var br = new LinearGradientBrush(pill, UiTheme.AccentPink, UiTheme.AccentCyan, 0f))
                        g.FillPath(br, path);
                }
                else
                {
                    using (var br = new SolidBrush(Color.FromArgb(44, 52, 88)))
                        g.FillPath(br, path);
                }
            }

            float kx = isChecked ? pill.Right - 19f : pill.X + 3f;
            using (var br = new SolidBrush(Color.White))
            {
                g.FillEllipse(br, kx, pill.Y + 3f, 16f, 16f);
            }
        }
    }

    // Smooth wheel-scrollable container with sleek dark scrollbar (zero ugly white Windows scrollbars)
    public class DarkScrollPanel : Panel
    {
        private readonly Panel content = new Panel();
        private int scrollY = 0;

        public Panel Content { get { return content; } }

        public DarkScrollPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = UiTheme.BgPanel;
            content.BackColor = UiTheme.BgPanel;
            content.Location = new Point(0, 0);
            Controls.Add(content);
        }

        public void RefreshScrollBounds(int totalHeight)
        {
            content.Width = Math.Max(40, Width - 10);
            content.Height = Math.Max(Height, totalHeight);
            ClampScroll();
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            content.Width = Math.Max(40, Width - 10);
            ClampScroll();
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            scrollY -= e.Delta / 2;
            ClampScroll();
            Invalidate();
            base.OnMouseWheel(e);
        }

        private void ClampScroll()
        {
            int maxScroll = Math.Max(0, content.Height - Height);
            scrollY = Math.Max(0, Math.Min(maxScroll, scrollY));
            content.Top = -scrollY;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            int maxScroll = Math.Max(0, content.Height - Height);
            if (maxScroll <= 0) return;

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float thumbH = Math.Max(28f, (float)Height * Height / content.Height);
            float thumbY = (float)scrollY / maxScroll * (Height - thumbH - 6f) + 3f;
            using (var path = UiTheme.RoundPath(new RectangleF(Width - 7f, thumbY, 5f, thumbH), 2.5f))
            using (var br = new SolidBrush(Color.FromArgb(95, 130, 155, 220)))
            {
                g.FillPath(br, path);
            }
        }
    }

    // Skin preview card with live mini character badge
    public class SkinCardButton : Control
    {
        private bool hovered;
        public Skin SkinData { get; set; }
        public bool Selected { get; set; }

        public SkinCardButton(Skin skin)
        {
            SkinData = skin;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Size = new Size(124, 62);
            Cursor = Cursors.Hand;
            BackColor = UiTheme.BgPanel;
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            var rect = new RectangleF(1.5f, 1.5f, Width - 3f, Height - 3f);
            using (var path = UiTheme.RoundPath(rect, 14f))
            {
                Color bg = Selected ? Color.FromArgb(46, 58, 108) : (hovered ? UiTheme.BgCardHover : UiTheme.BgCard);
                using (var br = new SolidBrush(bg)) g.FillPath(br, path);
                using (var pen = new Pen(Selected ? UiTheme.AccentCyan : (hovered ? SkinData.Primary : UiTheme.BorderSubtle), Selected ? 2f : 1f))
                    g.DrawPath(pen, path);
            }

            // Color avatar dot with inner shine
            var av = new RectangleF(10, 14, 34, 34);
            using (var br = new LinearGradientBrush(av, SkinData.Primary, SkinData.Secondary, 45f))
                g.FillEllipse(br, av);
            using (var pen = new Pen(Color.FromArgb(20, 18, 38), 2f))
                g.DrawEllipse(pen, av);
            using (var shine = new SolidBrush(Color.FromArgb(95, 255, 255, 255)))
                g.FillEllipse(shine, av.X + 6, av.Y + 5, 11, 7);

            using (var fName = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            using (var fTag = new Font("Segoe UI", 7.3f))
            {
                TextRenderer.DrawText(g, SkinData.Name, fName, new Rectangle(49, 11, Width - 54, 22), UiTheme.TextMain, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                TextRenderer.DrawText(g, SkinData.Tag, fTag, new Rectangle(49, 32, Width - 54, 18), UiTheme.TextMuted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }
    }

    // Modern Emote Card with integrated +Q pill
    public class EmoteCardControl : Control
    {
        private bool hovered;
        private bool addHovered;
        public Emote EmoteData { get; set; }
        public bool Selected { get; set; }
        public event EventHandler Picked;
        public event EventHandler QueueAdded;

        private RectangleF QueueRect { get { return new RectangleF(Width - 38, Height - 25, 31, 19); } }

        public EmoteCardControl(Emote emote)
        {
            EmoteData = emote;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Size = new Size(134, 58);
            Cursor = Cursors.Hand;
            BackColor = UiTheme.BgPanel;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool qh = QueueRect.Contains(e.Location);
            if (qh != addHovered) { addHovered = qh; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; addHovered = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                if (QueueRect.Contains(e.Location))
                {
                    if (QueueAdded != null) QueueAdded(this, EventArgs.Empty);
                }
                else
                {
                    if (Picked != null) Picked(this, EventArgs.Empty);
                }
            }
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            var rect = new RectangleF(1.5f, 1.5f, Width - 3f, Height - 3f);
            using (var path = UiTheme.RoundPath(rect, 13f))
            {
                Color bg = Selected ? Color.FromArgb(84, 34, 78) : (hovered ? UiTheme.BgCardHover : UiTheme.BgCard);
                using (var br = new SolidBrush(bg)) g.FillPath(br, path);
                using (var pen = new Pen(Selected ? UiTheme.AccentPink : (hovered ? UiTheme.AccentPurple : UiTheme.BorderSubtle), Selected ? 1.8f : 1f))
                    g.DrawPath(pen, path);
            }

            using (var fName = new Font("Segoe UI", 8.6f, FontStyle.Bold))
            using (var fCat = new Font("Segoe UI", 7.3f, FontStyle.Bold))
            {
                TextRenderer.DrawText(g, EmoteData.Name, fName, new Rectangle(9, 7, Width - 16, 20), UiTheme.TextMain, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                Color catCol = UiTheme.CategoryColor(EmoteData.Category);
                using (var dotBr = new SolidBrush(catCol))
                    g.FillEllipse(dotBr, 10, 36, 7, 7);
                TextRenderer.DrawText(g, EmoteData.Category, fCat, new Rectangle(20, 31, Width - 62, 18), catCol, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            }

            var qr = QueueRect;
            using (var qPath = UiTheme.RoundPath(qr, 9f))
            using (var qBr = new SolidBrush(addHovered ? UiTheme.AccentCyan : Color.FromArgb(48, 60, 106)))
            {
                g.FillPath(qBr, qPath);
            }
            using (var fQ = new Font("Segoe UI", 7.3f, FontStyle.Bold))
            {
                TextRenderer.DrawText(g, "+Q", fQ, Rectangle.Round(qr), addHovered ? UiTheme.BgDeep : UiTheme.AccentCyan, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }
    }

    // Floating rounded dark panel container with crisp border
    public class RoundedPanel : Panel
    {
        public int CornerRadius { get; set; }
        public Color FillColor { get; set; }
        public Color BorderColor { get; set; }

        public RoundedPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            CornerRadius = 18;
            FillColor = UiTheme.BgPanel;
            BorderColor = UiTheme.BorderSubtle;
            BackColor = UiTheme.BgDeep;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            var rect = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
            using (var path = UiTheme.RoundPath(rect, CornerRadius))
            using (var br = new SolidBrush(FillColor))
            using (var pen = new Pen(BorderColor, 1.2f))
            {
                g.FillPath(br, path);
                g.DrawPath(pen, path);
            }
        }
    }

    // Modern rounded dark text input with placeholder support
    public class ModernTextBox : Control
    {
        private readonly TextBox inner = new TextBox();
        private bool focused;
        private string placeholder = "";

        public event EventHandler InputChanged;

        public string Placeholder
        {
            get { return placeholder; }
            set { placeholder = value ?? ""; Invalidate(); }
        }

        public string InputText
        {
            get { return inner.Text; }
            set { inner.Text = value ?? ""; Invalidate(); }
        }

        public ModernTextBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = UiTheme.BgPanel;
            Size = new Size(256, 34);

            inner.BorderStyle = BorderStyle.None;
            inner.BackColor = UiTheme.BgCard;
            inner.ForeColor = UiTheme.TextMain;
            inner.Font = new Font("Segoe UI", 9.5f);
            inner.Location = new Point(12, 8);
            inner.Width = Width - 24;
            inner.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            inner.GotFocus += (s, e) => { focused = true; Invalidate(); };
            inner.LostFocus += (s, e) => { focused = false; Invalidate(); };
            inner.TextChanged += (s, e) =>
            {
                Invalidate();
                if (InputChanged != null) InputChanged(this, EventArgs.Empty);
            };
            Controls.Add(inner);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            inner.Width = Math.Max(20, Width - 24);
            inner.Top = Math.Max(4, (Height - inner.Height) / 2);
        }

        protected override void OnClick(EventArgs e)
        {
            inner.Focus();
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            var rect = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
            using (var path = UiTheme.RoundPath(rect, 14f))
            using (var br = new SolidBrush(UiTheme.BgCard))
            using (var pen = new Pen(focused ? UiTheme.AccentCyan : UiTheme.BorderSubtle, focused ? 1.6f : 1f))
            {
                g.FillPath(br, path);
                g.DrawPath(pen, path);
            }

            if (string.IsNullOrEmpty(inner.Text) && !focused && !string.IsNullOrEmpty(placeholder))
            {
                TextRenderer.DrawText(g, placeholder, inner.Font, new Rectangle(12, 0, Width - 24, Height), UiTheme.TextMuted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            }
        }
    }

    // Visual Background Swatch Card
    public class BgThemeCard : Control
    {
        private bool hovered;
        public StageTheme ThemeData { get; set; }
        public bool Selected { get; set; }

        public BgThemeCard(StageTheme theme)
        {
            ThemeData = theme;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Size = new Size(124, 52);
            Cursor = Cursors.Hand;
            BackColor = UiTheme.BgPanel;
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            var rect = new RectangleF(1.5f, 1.5f, Width - 3f, Height - 3f);
            using (var path = UiTheme.RoundPath(rect, 12f))
            using (var br = new LinearGradientBrush(rect, ThemeData.Top, ThemeData.Mid, 35f))
            using (var pen = new Pen(Selected ? UiTheme.AccentCyan : (hovered ? ThemeData.Light1 : UiTheme.BorderSubtle), Selected ? 2.2f : 1f))
            {
                g.FillPath(br, path);
                // Accent stripe on bottom
                using (var dot1 = new SolidBrush(ThemeData.Light1))
                using (var dot2 = new SolidBrush(ThemeData.Light2))
                {
                    g.FillEllipse(dot1, Width - 28, 8, 9, 9);
                    g.FillEllipse(dot2, Width - 17, 8, 9, 9);
                }
                g.DrawPath(pen, path);
            }

            using (var f = new Font("Segoe UI", 8.2f, FontStyle.Bold))
            {
                TextRenderer.DrawText(g, ThemeData.Name, f, new Rectangle(9, 20, Width - 16, 26), Color.White, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }
    }
}
