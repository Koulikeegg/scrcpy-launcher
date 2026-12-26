using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace ScrcpyLauncher
{
    public static class Fonts
    {
        public static Font Title, Sub, Section, Chip, ChipBold, Button, Small, Mono, Status, Footer;

        public static void Init()
        {
            string family = "Microsoft YaHei UI";
            Title = new Font(family, 14.5f, FontStyle.Bold, GraphicsUnit.Point);
            Sub = new Font(family, 8.5f, FontStyle.Regular, GraphicsUnit.Point);
            Section = new Font(family, 8.5f, FontStyle.Bold, GraphicsUnit.Point);
            Chip = new Font(family, 9.25f, FontStyle.Regular, GraphicsUnit.Point);
            ChipBold = new Font(family, 9.25f, FontStyle.Bold, GraphicsUnit.Point);
            Button = new Font(family, 12.5f, FontStyle.Bold, GraphicsUnit.Point);
            Small = new Font(family, 8.0f, FontStyle.Regular, GraphicsUnit.Point);
            Status = new Font(family, 8.9f, FontStyle.Regular, GraphicsUnit.Point);
            Footer = new Font(family, 8.1f, FontStyle.Regular, GraphicsUnit.Point);
            Mono = new Font("Consolas", 10.5f, FontStyle.Regular, GraphicsUnit.Point);
        }

        public static void DisposeAll()
        {
            Font[] all = new Font[] { Title, Sub, Section, Chip, ChipBold, Button, Small, Status, Footer, Mono };
            foreach (Font f in all) { try { if (f != null) f.Dispose(); } catch { } }
        }
    }

    internal static class PaintKit
    {
        public static void Prep(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        }

        public static void Text(Graphics g, string text, Font font, Color color, RectangleF rect, StringAlignment align, StringAlignment line)
        {
            using (SolidBrush b = new SolidBrush(color))
            using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
            {
                sf.Alignment = align;
                sf.LineAlignment = line;
                sf.FormatFlags |= StringFormatFlags.NoWrap;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                g.DrawString(text, font, b, rect, sf);
            }
        }
    }

    public class ToggleChip : Control
    {
        public bool Checked;
        bool hover, press;
        public event EventHandler CheckedChanged;

        public ToggleChip(string text)
        {
            Text = text;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; press = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { press = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && press)
            {
                press = false;
                if (ClientRectangle.Contains(e.Location))
                {
                    Checked = !Checked;
                    Invalidate();
                    if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
                }
            }
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            PaintKit.Prep(g);
            float radius = Ui.S(12);
            RectangleF r = new RectangleF(0, 0, Width - 1, Height - 1);
            Color fill = Checked ? Theme.Surface(Theme.C("chip.on_bg")) : Theme.Surface(Theme.C("chip.bg"));
            if (hover) fill = Checked ? Theme.Surface(Theme.C("chip.on_bg_hover")) : Theme.Surface(Theme.C("chip.bg_hover"));
            Draw.FillRound(g, r, radius, fill);
            Color border = Checked ? Theme.C("chip.on_border") : Theme.C("chip.border");
            Draw.StrokeRound(g, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), radius, border, 1f);

            float sw = Ui.S(34), sh = Ui.S(18);
            float sx = Width - Ui.S(15) - sw;
            float sy = (Height - sh) / 2f;
            float textRight = sx - Ui.S(6);
            PaintKit.Text(g, Text, Checked ? Fonts.ChipBold : Fonts.Chip,
                Checked ? Theme.C("chip.on_text") : Theme.C("chip.text"),
                new RectangleF(Ui.S(15), 0, textRight - Ui.S(15), Height),
                StringAlignment.Near, StringAlignment.Center);

            RectangleF track = new RectangleF(sx, sy, sw, sh);
            Draw.FillRound(g, track, sh / 2f, Checked ? Theme.C("switch.on") : Theme.C("switch.off"));
            float kd = sh - Ui.S(4);
            float kx = Checked ? sx + sw - kd - Ui.S(2) : sx + Ui.S(2);
            float ky = sy + Ui.S(2);
            using (SolidBrush kb = new SolidBrush(Theme.C("switch.knob")))
                g.FillEllipse(kb, kx, ky, kd, kd);
        }
    }

    public class SegmentedControl : Control
    {
        public string[] Items = new string[0];
        public string PartPrefix = "seg";
        int selected;
        int hoverIndex = -1, pressIndex = -1;
        public event EventHandler SelectedChanged;

        public SegmentedControl(string[] items)
        {
            Items = items;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        public int SelectedIndex
        {
            get { return selected; }
            set
            {
                int v = value;
                if (v < 0) v = 0;
                if (Items.Length > 0 && v >= Items.Length) v = Items.Length - 1;
                if (selected != v) { selected = v; Invalidate(); }
            }
        }

        int HitIndex(Point p)
        {
            if (Items.Length == 0) return -1;
            int n = Items.Length;
            for (int i = 0; i < n; i++)
            {
                int x0 = (int)Math.Round(Width * (i / (double)n));
                int x1 = (int)Math.Round(Width * ((i + 1) / (double)n));
                if (p.X >= x0 && p.X < x1) return i;
            }
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = HitIndex(e.Location);
            if (h != hoverIndex) { hoverIndex = h; Invalidate(); }
            base.OnMouseMove(e);
        }
        protected override void OnMouseLeave(EventArgs e) { hoverIndex = -1; pressIndex = -1; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressIndex = HitIndex(e.Location); Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && pressIndex >= 0)
            {
                int hit = HitIndex(e.Location);
                int pressed = pressIndex;
                pressIndex = -1;
                if (hit == pressed && hit != selected)
                {
                    selected = hit;
                    Invalidate();
                    if (SelectedChanged != null) SelectedChanged(this, EventArgs.Empty);
                }
                else Invalidate();
            }
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            PaintKit.Prep(g);
            float radius = Ui.S(12);
            Draw.FillRound(g, new RectangleF(0, 0, Width - 1, Height - 1), radius, Theme.Surface(Theme.C(PartPrefix + ".bg")));
            Draw.StrokeRound(g, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), radius, Theme.C(PartPrefix + ".border"), 1f);
            int n = Items.Length;
            if (n == 0) return;
            float pad = Ui.S(3);
            for (int i = 0; i < n; i++)
            {
                float x0 = (float)(Width * (i / (double)n)) + pad;
                float x1 = (float)(Width * ((i + 1) / (double)n)) - pad;
                RectangleF seg = new RectangleF(x0, pad, x1 - x0, Height - pad * 2f);
                bool sel = i == selected;
                if (sel)
                {
                    Draw.FillRoundGradient(g, seg, Ui.S(9), Theme.C(PartPrefix + ".sel1"), Theme.C(PartPrefix + ".sel2"), 0f);
                    PaintKit.Text(g, Items[i], Fonts.ChipBold, Theme.C(PartPrefix + ".sel_text"), seg, StringAlignment.Center, StringAlignment.Center);
                }
                else
                {
                    Color c = i == hoverIndex ? Theme.C(PartPrefix + ".hover_text") : Theme.C(PartPrefix + ".text");
                    if (i == pressIndex) c = Theme.C(PartPrefix + ".sel1");
                    if (!Enabled) c = Theme.C(PartPrefix + ".text");
                    PaintKit.Text(g, Items[i], Fonts.Chip, c, seg, StringAlignment.Center, StringAlignment.Center);
                }
            }
        }
    }

    public class PillButton : Control
    {
        public bool Primary;
        bool hover, press;
        public new event EventHandler Click;
        public string Caption { get { return Text; } set { Text = value; Invalidate(); } }

        public PillButton(string text, bool primary)
        {
            Text = text;
            Primary = primary;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; press = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { press = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && press)
            {
                press = false;
                bool inside = ClientRectangle.Contains(e.Location);
                Invalidate();
                if (inside && Click != null) Click(this, EventArgs.Empty);
            }
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            PaintKit.Prep(g);
            float radius = Ui.S(11);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Color textColor;
            if (Primary)
            {
                Color c1 = Theme.C("btn.primary.1"), c2 = Theme.C("btn.primary.2");
                if (!Enabled) { Color b0 = Theme.C("seg.bg"); c1 = Draw.Blend(b0, c1, 0.35f); c2 = Draw.Blend(b0, c2, 0.35f); }
                Draw.FillRoundGradient(g, r, radius, c1, c2, 0f);
                if (hover && Enabled) Draw.FillRound(g, r, radius, Color.FromArgb(20, 255, 255, 255));
                if (press && Enabled) Draw.FillRound(g, r, radius, Color.FromArgb(32, 0, 0, 0));
                Color pt = Theme.C("btn.primary.text");
                textColor = Enabled ? pt : Draw.Blend(Theme.C("seg.bg"), pt, 0.55f);
            }
            else
            {
                Color bg = hover && Enabled ? Theme.C("btn.ghost.hover_bg") : Theme.C("btn.ghost.bg");
                if (!Enabled) bg = Theme.C("btn.ghost.disabled_bg");
                Draw.FillRound(g, r, radius, Theme.Surface(bg));
                Draw.StrokeRound(g, r, radius, hover && Enabled ? Theme.C("btn.ghost.hover_border") : Theme.C("btn.ghost.border"), 1f);
                Color gt = Theme.C("btn.ghost.text");
                textColor = Enabled ? (hover ? Draw.Blend(gt, Theme.C("title.text"), 0.35f) : gt) : Theme.C("btn.ghost.disabled_text");
                if (press && Enabled) Draw.FillRound(g, r, radius, Color.FromArgb(24, 0, 0, 0));
            }
            PaintKit.Text(g, Text, Fonts.ChipBold, textColor, new RectangleF(0, 0, Width, Height), StringAlignment.Center, StringAlignment.Center);
        }
    }

    public class AccentButton : Control
    {
        public bool Running;
        bool hover, press;
        public new event EventHandler Click;

        public AccentButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; press = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { press = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && press)
            {
                press = false;
                bool inside = ClientRectangle.Contains(e.Location);
                Invalidate();
                if (inside && Enabled && Click != null) Click(this, EventArgs.Empty);
            }
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            PaintKit.Prep(g);
            float pad = Ui.S(2);
            RectangleF r = new RectangleF(pad, pad, Width - pad * 2, Height - pad * 2);
            float radius = Ui.S(15);
            Color c1 = Running ? Theme.C("stop.1") : Theme.C("launch.1");
            Color c2 = Running ? Theme.C("stop.2") : Theme.C("launch.2");
            if (!Enabled) { Color b0 = Theme.C("seg.bg"); c1 = Draw.Blend(b0, c1, 0.32f); c2 = Draw.Blend(b0, c2, 0.32f); }
            // soft glow behind the button
            if (Enabled && !Running)
                Draw.Glow(g, new Point(Width / 2, Height / 2 + Ui.S(4)), Math.Max(Width / 2, Height), Theme.C("launch.1"), hover ? 52 : 34);
            Draw.FillRoundGradient(g, r, radius, c1, c2, 0f);
            if (hover && Enabled) Draw.FillRound(g, r, radius, Color.FromArgb(20, 255, 255, 255));
            if (press && Enabled) Draw.FillRound(g, r, radius, Color.FromArgb(38, 0, 0, 0));
            // subtle highlight border
            Draw.StrokeRound(g, new RectangleF(pad + 0.5f, pad + 0.5f, Width - pad * 2 - 1, Height - pad * 2 - 1), radius, Color.FromArgb(36, 255, 255, 255), 1f);

            string label = Running ? "停止投屏" : "开始投屏";
            Color ft = Running ? Theme.C("stop.text") : Theme.C("launch.text");
            Color fg = Enabled ? ft : Draw.Blend(Theme.C("seg.bg"), ft, 0.55f);
            SizeF ts;
            using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
            {
                sf.FormatFlags |= StringFormatFlags.NoWrap;
                ts = g.MeasureString(label, Fonts.Button, 1000, sf);
            }
            float iconW = Ui.S(13);
            float gap = Ui.S(9);
            float total = iconW + gap + ts.Width;
            float startX = (Width - total) / 2f;
            float cy = Height / 2f;
            using (SolidBrush fb = new SolidBrush(fg))
            {
                if (Running)
                {
                    float sq = Ui.S(11);
                    Draw.FillRound(g, new RectangleF(startX, cy - sq / 2f, sq, sq), Ui.S(2.5f), fg);
                }
                else
                {
                    PointF[] pts = new PointF[] {
                        new PointF(startX + Ui.S(1), cy - Ui.S(7)),
                        new PointF(startX + Ui.S(1), cy + Ui.S(7)),
                        new PointF(startX + Ui.S(12.5f), cy)
                    };
                    g.FillPolygon(fb, pts);
                    using (Pen p = new Pen(fg, Ui.S(2f)))
                    {
                        p.LineJoin = LineJoin.Round;
                        g.DrawPolygon(p, pts);
                    }
                }
                g.DrawString(label, Fonts.Button, fb, new PointF(startX + iconW + gap, cy - ts.Height / 2f - Ui.S(0.5f)));
            }
            if (Running)
            {
                // small pulsing indicator dot
                float d = Ui.S(6);
                using (SolidBrush db = new SolidBrush(Draw.Alpha(Theme.C("stop.text"), 210)))
                    g.FillEllipse(db, Width - Ui.S(26), cy - d / 2f, d, d);
            }
        }
    }

    public class IconButton : Control
    {
        public string Kind;
        bool hover, press;
        public new event EventHandler Click;

        public IconButton(string kind)
        {
            Kind = kind;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; press = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { press = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && press)
            {
                press = false;
                bool inside = ClientRectangle.Contains(e.Location);
                Invalidate();
                if (inside && Click != null) Click(this, EventArgs.Empty);
            }
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            PaintKit.Prep(g);
            RectangleF r = new RectangleF(1, 1, Width - 3, Height - 3);
            float radius = Ui.S(9);
            bool isClose = Kind == "close";
            Color glyph = Theme.C("icon.color");
            if (hover || press)
            {
                if (isClose)
                {
                    Color bg = Theme.C("close.hover_bg");
                    if (press) bg = Draw.Blend(bg, Color.Black, 0.12f);
                    Draw.FillRound(g, r, radius, bg);
                    glyph = Theme.C("close.hover_icon");
                }
                else
                {
                    Color bg = Theme.Surface(Theme.C("icon.hover_bg"));
                    if (press) bg = Draw.Blend(bg, Color.Black, 0.15f);
                    Draw.FillRound(g, r, radius, bg);
                    glyph = Theme.C("title.text");
                }
            }
            float cx = Width / 2f, cy = Height / 2f;
            if (Kind == "min")
            {
                using (Pen p = new Pen(glyph, Ui.S(1.7f)))
                {
                    p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                    g.DrawLine(p, cx - Ui.S(5), cy + Ui.S(0.5f), cx + Ui.S(5), cy + Ui.S(0.5f));
                }
            }
            else if (Kind == "close")
            {
                using (Pen p = new Pen(glyph, Ui.S(1.7f)))
                {
                    p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                    float d = Ui.S(4.6f);
                    g.DrawLine(p, cx - d, cy - d, cx + d, cy + d);
                    g.DrawLine(p, cx - d, cy + d, cx + d, cy - d);
                }
            }
            else if (Kind == "palette")
            {
                float d = Ui.S(6.4f);
                using (SolidBrush b1 = new SolidBrush(Theme.C("logo.1")))
                    g.FillEllipse(b1, cx - Ui.S(7.2f), cy - Ui.S(1.2f), d, d);
                using (SolidBrush b2 = new SolidBrush(Theme.C("logo.2")))
                    g.FillEllipse(b2, cx - Ui.S(0.2f), cy - Ui.S(6.6f), d, d);
                using (SolidBrush b3 = new SolidBrush(Theme.C("status.success")))
                    g.FillEllipse(b3, cx - Ui.S(0.2f), cy + Ui.S(1.2f), d, d);
            }
            else if (Kind == "files")
            {
                float dx = Ui.S(7.6f);
                using (Pen p = new Pen(glyph, Ui.S(1.6f)))
                {
                    p.LineJoin = LineJoin.Round;
                    p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                    using (GraphicsPath body = Draw.RoundRect(new RectangleF(cx - dx, cy - Ui.S(2.8f), dx * 2f, Ui.S(9.2f)), Ui.S(2f)))
                        g.DrawPath(p, body);
                    g.DrawLine(p, cx - dx + Ui.S(1.2f), cy - Ui.S(2.8f), cx - dx + Ui.S(1.2f), cy - Ui.S(5.2f));
                    g.DrawLine(p, cx - dx + Ui.S(1.2f), cy - Ui.S(5.2f), cx - Ui.S(2.2f), cy - Ui.S(5.2f));
                    g.DrawLine(p, cx - Ui.S(2.2f), cy - Ui.S(5.2f), cx + Ui.S(0.2f), cy - Ui.S(2.8f));
                }
            }
        }
    }
}
