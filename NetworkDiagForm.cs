using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace ScrcpyLauncher
{
    public class NetworkDiagForm : Form
    {
        const int LogicalW = 540;
        const int LogicalH = 520;
        const int WM_NCLBUTTONDOWN = 0xA1;
        const int HTCAPTION = 0x2;

        [DllImport("user32.dll")]
        static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        readonly NetworkDiagnosis diag;
        readonly int W, H;
        IconButton btnClose;
        PillButton btnOk;

        public NetworkDiagForm(LauncherForm owner, NetworkDiagnosis diagnosis)
        {
            diag = diagnosis;
            W = Ui.S(LogicalW);
            H = Ui.S(LogicalH);
            Text = "网络自检";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.Manual;
            ClientSize = new Size(W, H);
            BackColor = Theme.C("window.bg2");
            DoubleBuffered = true;
            KeyPreview = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            using (GraphicsPath p = Draw.RoundRect(new RectangleF(0, 0, W, H), Ui.S(18)))
                Region = new Region(p);
            PlaceCentered(owner);
            int bs = Ui.S(32);
            btnClose = new IconButton("close");
            btnClose.Bounds = new Rectangle(W - Ui.S(18) - bs, Ui.S(16), bs, bs);
            btnClose.Click += delegate { Close(); };
            Controls.Add(btnClose);
            btnOk = new PillButton("知道了", true);
            btnOk.Bounds = new Rectangle(W - Ui.S(24) - Ui.S(128), H - Ui.S(22) - Ui.S(40), Ui.S(128), Ui.S(40));
            btnOk.Click += delegate { Close(); };
            Controls.Add(btnOk);
            KeyDown += delegate (object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape || e.KeyCode == Keys.Enter) Close();
            };
        }

        void PlaceCentered(LauncherForm owner)
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int x = wa.Left + Math.Max(0, (wa.Width - W) / 2);
            int y = wa.Top + Math.Max(0, (wa.Height - H) / 2);
            if (owner != null && !owner.IsDisposed)
            {
                x = owner.Left + (owner.Width - W) / 2;
                y = owner.Top + (owner.Height - H) / 2;
            }
            if (x < wa.Left) x = wa.Left;
            if (y < wa.Top) y = wa.Top;
            if (x + W > wa.Right) x = wa.Right - W;
            if (y + H > wa.Bottom) y = wa.Bottom - H;
            Location = new Point(x, y);
        }

        static List<string> WrapLines(Graphics g, string text, Font font, float maxWidth)
        {
            List<string> lines = new List<string>();
            if (text == null) return lines;
            string[] paragraphs = text.Replace("\r", "").Split('\n');
            foreach (string p in paragraphs)
            {
                if (p.Length == 0) { lines.Add(""); continue; }
                StringBuilder cur = new StringBuilder();
                foreach (char ch in p)
                {
                    string test = cur.ToString() + ch;
                    if (cur.Length > 0 && g.MeasureString(test, font).Width > maxWidth)
                    {
                        lines.Add(cur.ToString());
                        cur.Length = 0;
                    }
                    cur.Append(ch);
                }
                if (cur.Length > 0) lines.Add(cur.ToString());
            }
            return lines;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (LinearGradientBrush bg = new LinearGradientBrush(new Rectangle(0, 0, W, H), Theme.C("window.bg1"), Theme.C("window.bg2"), 90f))
                g.FillRectangle(bg, ClientRectangle);
            Draw.Glow(g, new Point(W - Ui.S(10), Ui.S(10)), Ui.S(190), Theme.C("logo.2"), 46);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            PaintKit.Prep(g);

            // header badge
            RectangleF badge = new RectangleF(Ui.S(24), Ui.S(20), Ui.S(34), Ui.S(34));
            Draw.FillRoundGradient(g, badge, Ui.S(10), Theme.C("logo.1"), Theme.C("logo.2"), 35f);
            PaintKit.Text(g, "!", Fonts.Button, Theme.C("btn.primary.text"), badge, StringAlignment.Center, StringAlignment.Center);
            PaintKit.Text(g, "网络自检", Fonts.Title, Theme.C("title.text"),
                new RectangleF(Ui.S(70), Ui.S(14), Ui.S(300), Ui.S(28)), StringAlignment.Near, StringAlignment.Center);
            PaintKit.Text(g, "无线连不上？自动对比电脑和手机的网络", Fonts.Sub, Theme.C("subtitle.text"),
                new RectangleF(Ui.S(71), Ui.S(40), Ui.S(380), Ui.S(16)), StringAlignment.Near, StringAlignment.Center);

            bool okNet = diag != null && diag.Kind == "network_ok";
            Color verdictColor = okNet ? Theme.C("status.warn") : Theme.C("status.error");

            // verdict card
            RectangleF card = new RectangleF(Ui.S(24), Ui.S(84), W - Ui.S(48), Ui.S(66));
            Draw.FillRound(g, card, Ui.S(12), Theme.C("chip.bg"));
            Draw.StrokeRound(g, new RectangleF(card.X + 0.5f, card.Y + 0.5f, card.Width - 1, card.Height - 1), Ui.S(12), Theme.C("chip.on_border"), 1f);
            float vx = card.X + Ui.S(19), vy = card.Y + card.Height / 2f;
            using (SolidBrush halo = new SolidBrush(Draw.Alpha(verdictColor, 52)))
                g.FillEllipse(halo, vx - Ui.S(7), vy - Ui.S(7), Ui.S(14), Ui.S(14));
            using (SolidBrush dot = new SolidBrush(verdictColor))
                g.FillEllipse(dot, vx - Ui.S(3.5f), vy - Ui.S(3.5f), Ui.S(7), Ui.S(7));
            string title = diag != null ? diag.Title : "网络自检不可用";
            PaintKit.Text(g, title, Fonts.ChipBold, Theme.C("title.text"),
                new RectangleF(card.X + Ui.S(38), card.Y, card.Width - Ui.S(52), card.Height), StringAlignment.Near, StringAlignment.Center);

            // report card
            RectangleF body = new RectangleF(Ui.S(24), Ui.S(164), W - Ui.S(48), Ui.S(272));
            Draw.FillRound(g, body, Ui.S(12), Theme.Surface(Theme.C("field.bg")));
            Draw.StrokeRound(g, new RectangleF(body.X + 0.5f, body.Y + 0.5f, body.Width - 1, body.Height - 1), Ui.S(12), Theme.C("field.border"), 1f);
            string report = diag != null ? diag.Report : "没有拿到网络诊断结果。";
            float tx = body.X + Ui.S(16);
            float maxW = body.Width - Ui.S(32);
            float lineH = Fonts.Chip.GetHeight(g) + Ui.S(3);
            List<string> lines = WrapLines(g, report, Fonts.Chip, maxW);
            float ty = body.Y + Ui.S(12);
            Color bodyColor = Draw.Blend(Theme.C("field.text"), Theme.C("subtitle.text"), 0.18f);
            float bottom = body.Bottom - Ui.S(8);
            foreach (string line in lines)
            {
                if (ty + lineH > bottom) break;
                if (line.Length > 0)
                    PaintKit.Text(g, line, Fonts.Chip, bodyColor, new RectangleF(tx, ty, maxW, lineH), StringAlignment.Near, StringAlignment.Center);
                ty += lineH;
            }

            PaintKit.Text(g, "字段：IP/掩码 · 网段 · ping · 处理建议", Fonts.Small, Theme.C("caption.text"),
                new RectangleF(Ui.S(26), H - Ui.S(46), W - Ui.S(200), Ui.S(20)), StringAlignment.Near, StringAlignment.Center);

            using (Pen pen = new Pen(Theme.C("window.border"), 1f))
            using (GraphicsPath bp = Draw.RoundRect(new RectangleF(0.5f, 0.5f, W - 1, H - 1), Ui.S(18)))
                g.DrawPath(pen, bp);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && e.Y <= Ui.S(56) && e.X < W - Ui.S(64))
            {
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
            }
            base.OnMouseDown(e);
        }
    }
}
