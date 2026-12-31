using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MemoryManager
{
    public static class Theme
    {
        public static string Name = "white";
        public static float FontScale = 1.0f;

        public static Color BgWindow;
        public static Color BgCard;
        public static Color BgHeader;
        public static Color BgControl;
        public static Color BgControlHover;
        public static Color BgRowAlt;
        public static Color BgSelected;
        public static Color Border;
        public static Color BorderStrong;
        public static Color TextPrimary;
        public static Color TextSecondary;
        public static Color TextDim;
        public static Color Accent;
        public static Color Accent2;
        public static Color Good;
        public static Color Warn;
        public static Color Alert;
        public static bool IsDark;

        static Theme()
        {
            Apply("white", "normal");
        }

        public static void Apply(string themeName, string textSize)
        {
            Name = themeName;
            FontScale = textSize == "small" ? 0.90f : (textSize == "large" ? 1.15f : 1.0f);

            if (themeName == "black")
            {
                IsDark = true;
                BgWindow = Color.FromArgb(0, 0, 0);
                BgCard = Color.FromArgb(10, 10, 10);
                BgHeader = Color.FromArgb(6, 6, 6);
                BgControl = Color.FromArgb(20, 20, 20);
                BgControlHover = Color.FromArgb(32, 32, 32);
                BgRowAlt = Color.FromArgb(15, 15, 15);
                BgSelected = Color.FromArgb(38, 38, 38);
                Border = Color.FromArgb(32, 32, 32);
                BorderStrong = Color.FromArgb(54, 54, 54);
                TextPrimary = Color.FromArgb(242, 242, 242);
                TextSecondary = Color.FromArgb(165, 165, 165);
                TextDim = Color.FromArgb(108, 108, 108);
                Accent = Color.FromArgb(96, 165, 250);
                Accent2 = Color.FromArgb(129, 140, 248);
                Good = Color.FromArgb(52, 211, 153);
                Warn = Color.FromArgb(251, 191, 36);
                Alert = Color.FromArgb(251, 146, 60);
            }
            else if (themeName == "blue")
            {
                IsDark = true;
                BgWindow = Color.FromArgb(12, 23, 42);
                BgCard = Color.FromArgb(19, 34, 60);
                BgHeader = Color.FromArgb(15, 28, 50);
                BgControl = Color.FromArgb(28, 49, 84);
                BgControlHover = Color.FromArgb(38, 64, 108);
                BgRowAlt = Color.FromArgb(22, 40, 70);
                BgSelected = Color.FromArgb(40, 78, 134);
                Border = Color.FromArgb(38, 62, 102);
                BorderStrong = Color.FromArgb(64, 98, 152);
                TextPrimary = Color.FromArgb(235, 244, 255);
                TextSecondary = Color.FromArgb(165, 192, 226);
                TextDim = Color.FromArgb(112, 144, 188);
                Accent = Color.FromArgb(56, 189, 248);
                Accent2 = Color.FromArgb(99, 102, 241);
                Good = Color.FromArgb(52, 211, 153);
                Warn = Color.FromArgb(251, 191, 36);
                Alert = Color.FromArgb(251, 146, 60);
            }
            else // white (light)
            {
                IsDark = false;
                BgWindow = Color.FromArgb(245, 246, 249);
                BgCard = Color.FromArgb(255, 255, 255);
                BgHeader = Color.FromArgb(248, 249, 252);
                BgControl = Color.FromArgb(236, 239, 245);
                BgControlHover = Color.FromArgb(224, 229, 238);
                BgRowAlt = Color.FromArgb(250, 251, 253);
                BgSelected = Color.FromArgb(219, 234, 254);
                Border = Color.FromArgb(224, 228, 236);
                BorderStrong = Color.FromArgb(196, 203, 216);
                TextPrimary = Color.FromArgb(20, 24, 34);
                TextSecondary = Color.FromArgb(78, 86, 104);
                TextDim = Color.FromArgb(124, 132, 148);
                Accent = Color.FromArgb(37, 99, 235);
                Accent2 = Color.FromArgb(79, 70, 229);
                Good = Color.FromArgb(16, 150, 96);
                Warn = Color.FromArgb(202, 128, 12);
                Alert = Color.FromArgb(217, 92, 18);
            }
        }

        public static Font UiFont(float pt, FontStyle style)
        {
            return new Font("Segoe UI", pt * FontScale, style);
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);

        public static void ApplyTitleBarTheme(IntPtr hwnd)
        {
            try
            {
                int dark = IsDark ? 1 : 0;
                DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int));
            }
            catch { }
        }

        public static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            var p = new GraphicsPath();
            float d = radius * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static Color Blend(Color a, Color b, float t)
        {
            if (t < 0f) t = 0f; if (t > 1f) t = 1f;
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t)
            );
        }
    }

    /// <summary>Stylish pill stepper:  &lt;  60  &gt;</summary>
    public class StepperControl : Control
    {
        private int _value;
        private int _hoverZone; // -1 left, 1 right, 0 none
        public int Minimum { get; set; }
        public int Maximum { get; set; }
        public int StepAmount { get; set; }
        public string Suffix { get; set; }
        public event EventHandler ValueChanged;

        public int Value
        {
            get { return _value; }
            set
            {
                int clamped = Math.Max(Minimum, Math.Min(Maximum, value));
                if (clamped != _value)
                {
                    _value = clamped;
                    Invalidate();
                    if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
                }
            }
        }

        public StepperControl()
        {
            DoubleBuffered = true;
            Size = new Size(104, 28);
            Minimum = 1;
            Maximum = 1440;
            StepAmount = 1;
            Suffix = "";
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int zone = e.X < 28 ? -1 : (e.X > Width - 28 ? 1 : 0);
            if (zone != _hoverZone) { _hoverZone = zone; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hoverZone = 0;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (e.X < 28) Value = _value - StepAmount;
            else if (e.X > Width - 28) Value = _value + StepAmount;
            base.OnMouseDown(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            Value = _value + (e.Delta > 0 ? StepAmount : -StepAmount);
            base.OnMouseWheel(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);
            using (GraphicsPath path = Theme.RoundedRect(rect, 7f))
            {
                using (var bg = new SolidBrush(Theme.BgControl)) e.Graphics.FillPath(bg, path);
                using (var pen = new Pen(Theme.BorderStrong, 1f)) e.Graphics.DrawPath(pen, path);
            }

            if (_hoverZone == -1)
            {
                var l = new RectangleF(1.5f, 1.5f, 26f, Height - 4f);
                using (GraphicsPath lp = Theme.RoundedRect(l, 6f))
                using (var hb = new SolidBrush(Theme.BgControlHover)) e.Graphics.FillPath(hb, lp);
            }
            else if (_hoverZone == 1)
            {
                var r = new RectangleF(Width - 28.5f, 1.5f, 26f, Height - 4f);
                using (GraphicsPath rp = Theme.RoundedRect(r, 6f))
                using (var hb = new SolidBrush(Theme.BgControlHover)) e.Graphics.FillPath(hb, rp);
            }

            Font arrowFont = Theme.UiFont(9f, FontStyle.Bold);
            Font valFont = Theme.UiFont(8.5f, FontStyle.Bold);
            TextRenderer.DrawText(e.Graphics, "<", arrowFont, new Rectangle(0, 0, 28, Height), _hoverZone == -1 ? Theme.Accent : Theme.TextSecondary, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(e.Graphics, ">", arrowFont, new Rectangle(Width - 28, 0, 28, Height), _hoverZone == 1 ? Theme.Accent : Theme.TextSecondary, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(e.Graphics, _value + Suffix, valFont, new Rectangle(26, 0, Width - 52, Height), Theme.TextPrimary, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    public class ToggleSwitch : Control
    {
        private float _knob;
        public bool Checked { get; set; }
        public event EventHandler CheckedChanged;

        public ToggleSwitch()
        {
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
            Size = new Size(40, 22);
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        public void SetCheckedImmediate(bool value) { Checked = value; _knob = value ? 1f : 0f; Invalidate(); }

        public void Step()
        {
            float target = Checked ? 1f : 0f;
            float diff = target - _knob;
            if (Math.Abs(diff) < 0.03f) { if (_knob != target) { _knob = target; Invalidate(); } return; }
            _knob += diff * 0.28f;
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            Checked = !Checked;
            if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var track = new RectangleF(1f, 2f, Width - 2f, Height - 4f);
            Color offColor = Theme.IsDark ? Theme.BgControlHover : Color.FromArgb(203, 210, 224);
            Color fill = Theme.Blend(offColor, Theme.Accent, _knob);
            using (GraphicsPath p = Theme.RoundedRect(track, track.Height / 2f))
            using (var br = new SolidBrush(fill)) e.Graphics.FillPath(br, p);

            float d = track.Height - 4f;
            float x = track.X + 2f + (track.Width - d - 4f) * _knob;
            using (var br = new SolidBrush(Color.White)) e.Graphics.FillEllipse(br, x, track.Y + 2f, d, d);
        }
    }

    public class AnimatedBar : Control
    {
        private float _current;
        public float Target { get; set; }

        public AnimatedBar() { DoubleBuffered = true; Height = 7; }

        public void Step()
        {
            float diff = Target - _current;
            if (Math.Abs(diff) < 0.08f) { if (_current != Target) { _current = Target; Invalidate(); } return; }
            _current += diff * 0.16f;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Theme.BgCard);
            var rect = new RectangleF(0, 0, Width - 1, Height - 1);
            if (rect.Width <= 2 || rect.Height <= 2) return;
            float r = rect.Height / 2f;
            using (GraphicsPath tp = Theme.RoundedRect(rect, r))
            using (var tb = new SolidBrush(Theme.BgControl)) e.Graphics.FillPath(tb, tp);

            float fw = rect.Width * (Math.Max(0f, Math.Min(100f, _current)) / 100f);
            if (fw > 2f)
            {
                var fr = new RectangleF(0, 0, fw, rect.Height);
                using (GraphicsPath fp = Theme.RoundedRect(fr, r))
                using (var gb = new LinearGradientBrush(fr, Theme.Accent, Theme.Accent2, LinearGradientMode.Horizontal))
                    e.Graphics.FillPath(gb, fp);
            }
        }
    }

    public class SparklineControl : Control
    {
        private readonly List<float> _values = new List<float>();
        private const int MaxPoints = 36;

        public SparklineControl() { DoubleBuffered = true; }

        public void Push(float value)
        {
            _values.Add(Math.Max(0f, Math.Min(100f, value)));
            while (_values.Count > MaxPoints) _values.RemoveAt(0);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Theme.BgCard);
            if (_values.Count < 2) return;

            float padY = 4f;
            float plotH = Math.Max(1f, Height - padY * 2f);
            float stepX = (float)(Width - 2) / (MaxPoints - 1);
            int offset = MaxPoints - _values.Count;
            var pts = new PointF[_values.Count];
            for (int i = 0; i < _values.Count; i++)
                pts[i] = new PointF((offset + i) * stepX + 1f, Height - padY - (_values[i] / 100f) * plotH);

            using (var area = new GraphicsPath())
            {
                area.AddLines(pts);
                area.AddLine(pts[pts.Length - 1].X, Height - 1, pts[0].X, Height - 1);
                area.CloseFigure();
                using (var br = new LinearGradientBrush(new RectangleF(0, 0, Width, Height), Color.FromArgb(55, Theme.Accent), Color.FromArgb(0, Theme.Accent), LinearGradientMode.Vertical))
                    e.Graphics.FillPath(br, area);
            }
            using (var pen = new Pen(Theme.Accent, 1.6f)) { pen.LineJoin = LineJoin.Round; e.Graphics.DrawLines(pen, pts); }
        }
    }

    public class ActionButton : Control
    {
        private bool _hovered;
        private float _anim;
        public bool Primary { get; set; }

        public ActionButton()
        {
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
            Size = new Size(112, 30);
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        public void Step()
        {
            float target = _hovered ? 1f : 0f;
            float diff = target - _anim;
            if (Math.Abs(diff) < 0.04f) { if (_anim != target) { _anim = target; Invalidate(); } return; }
            _anim += diff * 0.28f;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { _hovered = true; base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hovered = false; base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);
            Color baseFill = Primary ? Theme.Accent : Theme.BgControl;
            Color hoverFill = Primary ? Theme.Accent2 : Theme.BgControlHover;
            Color fill = Theme.Blend(baseFill, hoverFill, _anim);
            Color border = Primary ? Theme.Accent : Theme.Blend(Theme.BorderStrong, Theme.Accent, _anim * 0.4f);

            using (GraphicsPath p = Theme.RoundedRect(rect, 7f))
            {
                using (var br = new SolidBrush(fill)) e.Graphics.FillPath(br, p);
                using (var pen = new Pen(border, 1f)) e.Graphics.DrawPath(pen, p);
            }
            Color fg = Primary ? Color.White : Theme.Blend(Theme.TextSecondary, Theme.TextPrimary, 0.55f + _anim * 0.45f);
            TextRenderer.DrawText(e.Graphics, Text, Theme.UiFont(8.4f, FontStyle.Bold), ClientRectangle, fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    public class SlidingTabBar : Control
    {
        private readonly List<string> _tabs = new List<string>();
        private int _selected;
        private int _hover = -1;
        private float _indX, _indW;
        public event EventHandler SelectedIndexChanged;

        public int SelectedIndex
        {
            get { return _selected; }
            set
            {
                if (value >= 0 && value < _tabs.Count && value != _selected)
                {
                    _selected = value;
                    if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
                    Invalidate();
                }
            }
        }

        public SlidingTabBar() { DoubleBuffered = true; Height = 36; Cursor = Cursors.Hand; }

        public void SetTabs(params string[] labels)
        {
            _tabs.Clear(); _tabs.AddRange(labels);
            var r = GetRect(0); _indX = r.X; _indW = r.Width; Invalidate();
        }

        public void Step()
        {
            if (_tabs.Count == 0) return;
            RectangleF t = GetRect(_selected);
            float dx = t.X - _indX, dw = t.Width - _indW;
            if (Math.Abs(dx) < 0.5f && Math.Abs(dw) < 0.5f) { _indX = t.X; _indW = t.Width; return; }
            _indX += dx * 0.25f; _indW += dw * 0.25f; Invalidate();
        }

        private RectangleF GetRect(int i)
        {
            Font f = Theme.UiFont(9f, FontStyle.Bold);
            float x = 0f;
            for (int k = 0; k < _tabs.Count; k++)
            {
                float w = TextRenderer.MeasureText(_tabs[k], f).Width + 28f;
                if (k == i) return new RectangleF(x, 2f, w, Height - 6f);
                x += w + 6f;
            }
            return new RectangleF(0f, 2f, 80f, Height - 6f);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int next = -1;
            for (int i = 0; i < _tabs.Count; i++) if (GetRect(i).Contains(e.Location)) { next = i; break; }
            if (next != _hover) { _hover = next; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e) { _hover = -1; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnClick(EventArgs e)
        {
            Point pt = PointToClient(Cursor.Position);
            for (int i = 0; i < _tabs.Count; i++) if (GetRect(i).Contains(pt)) { SelectedIndex = i; break; }
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Theme.BgWindow);

            var pill = new RectangleF(_indX, 2f, Math.Max(20f, _indW), Height - 8f);
            using (GraphicsPath p = Theme.RoundedRect(pill, 7f))
            using (var br = new SolidBrush(Theme.BgCard))
            using (var pen = new Pen(Theme.Border, 1f))
            {
                e.Graphics.FillPath(br, p);
                e.Graphics.DrawPath(pen, p);
            }
            var line = new RectangleF(_indX + 12f, Height - 4.5f, Math.Max(12f, _indW - 24f), 2.5f);
            using (GraphicsPath lp = Theme.RoundedRect(line, 1.25f))
            using (var lb = new LinearGradientBrush(line, Theme.Accent, Theme.Accent2, LinearGradientMode.Horizontal))
                e.Graphics.FillPath(lb, lp);

            Font f = Theme.UiFont(9f, FontStyle.Bold);
            for (int i = 0; i < _tabs.Count; i++)
            {
                Color fg = i == _selected ? Theme.TextPrimary : (i == _hover ? Theme.TextSecondary : Theme.TextDim);
                TextRenderer.DrawText(e.Graphics, _tabs[i], f, Rectangle.Round(GetRect(i)), fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }
    }

    public class CardPanel : Panel
    {
        public CardPanel() { DoubleBuffered = true; }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Parent != null ? Parent.BackColor : Theme.BgWindow);
            var rect = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);
            using (GraphicsPath p = Theme.RoundedRect(rect, 9f))
            {
                using (var br = new SolidBrush(Theme.BgCard)) e.Graphics.FillPath(br, p);
                using (var pen = new Pen(Theme.Border, 1f)) e.Graphics.DrawPath(pen, p);
            }
        }
    }

    public class ThemedListView : ListView
    {
        public ThemedListView()
        {
            DoubleBuffered = true;
            OwnerDraw = true;
            View = View.Details;
            FullRowSelect = true;
            GridLines = false;
            HideSelection = false;
            BorderStyle = BorderStyle.None;
            HeaderStyle = ColumnHeaderStyle.Nonclickable;
        }

        public void StretchLastColumn()
        {
            if (Columns.Count == 0 || ClientSize.Width <= 40) return;
            int used = 0;
            for (int i = 0; i < Columns.Count - 1; i++) used += Columns[i].Width;
            int rem = ClientSize.Width - used - 4;
            if (rem > 55) Columns[Columns.Count - 1].Width = rem;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            StretchLastColumn();
        }

        protected override void OnDrawColumnHeader(DrawListViewColumnHeaderEventArgs e)
        {
            using (var bg = new SolidBrush(Theme.BgHeader)) e.Graphics.FillRectangle(bg, e.Bounds);
            using (var line = new Pen(Theme.Border, 1f))
                e.Graphics.DrawLine(line, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            TextRenderer.DrawText(
                e.Graphics,
                e.Header.Text.ToUpperInvariant(),
                Theme.UiFont(7.2f, FontStyle.Bold),
                new Rectangle(e.Bounds.X + 8, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 10), e.Bounds.Height),
                Theme.TextDim,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
            );
        }

        protected override void OnDrawItem(DrawListViewItemEventArgs e)
        {
            Color bg = e.Item.Selected ? Theme.BgSelected : (e.ItemIndex % 2 == 0 ? Theme.BgCard : Theme.BgRowAlt);
            using (var br = new SolidBrush(bg)) e.Graphics.FillRectangle(br, e.Bounds);

            // Draw all subitems inside OnDrawItem so WinForms scrolling never drops columns.
            int x = e.Bounds.Left;
            for (int col = 0; col < Columns.Count; col++)
            {
                int colW = Columns[col].Width;
                var cell = new Rectangle(x, e.Bounds.Top, colW, e.Bounds.Height);
                string text = col < e.Item.SubItems.Count ? e.Item.SubItems[col].Text : "";

                bool isBadge = col == Columns.Count - 1 && (
                    text == "Idle Ready" || text == "Playing" || text == "Active" ||
                    text == "Protected" || text == "Whitelisted" || text == "Idle" || text == "Background"
                );

                if (isBadge && cell.Width > 48)
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    Color pill = Theme.TextDim;
                    if (text == "Idle Ready") pill = Theme.Alert;
                    else if (text == "Playing" || text == "Active") pill = Theme.Good;
                    else if (text == "Whitelisted") pill = Theme.Warn;
                    else if (text == "Protected") pill = Theme.Accent;

                    Font bf = Theme.UiFont(7.3f, FontStyle.Bold);
                    int ph = 19;
                    int pw = Math.Min(cell.Width - 10, TextRenderer.MeasureText(text, bf).Width + 14);
                    var pr = new RectangleF(cell.X + 6, cell.Y + (cell.Height - ph) / 2f, pw, ph);
                    using (GraphicsPath path = Theme.RoundedRect(pr, 8f))
                    using (var pbg = new SolidBrush(Color.FromArgb(Theme.IsDark ? 38 : 28, pill)))
                    using (var pen = new Pen(Color.FromArgb(90, pill), 1f))
                    {
                        e.Graphics.FillPath(pbg, path);
                        e.Graphics.DrawPath(pen, path);
                    }
                    TextRenderer.DrawText(e.Graphics, text, bf, Rectangle.Round(pr), pill, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                }
                else
                {
                    Color fg = col == 0 ? Theme.TextPrimary : Theme.TextSecondary;
                    Font f = col == 0 ? Theme.UiFont(8.5f, FontStyle.Bold) : Theme.UiFont(8.3f, FontStyle.Regular);
                    TextRenderer.DrawText(
                        e.Graphics,
                        text,
                        f,
                        new Rectangle(cell.X + 8, cell.Y, Math.Max(0, cell.Width - 10), cell.Height),
                        fg,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
                    );
                }

                x += colW;
            }

            e.DrawDefault = false;
        }

        protected override void OnDrawSubItem(DrawListViewSubItemEventArgs e)
        {
            // All cells are painted atomically in OnDrawItem to prevent scroll blanking.
        }
    }
}
