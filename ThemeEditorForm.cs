using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ScrcpyLauncher
{
    public class ThemeEditorForm : Form
    {
        const int LogicalW = 520;
        const int LogicalH = 700;
        const int WM_NCLBUTTONDOWN = 0xA1;
        const int HTCAPTION = 0x2;

        [DllImport("user32.dll")]
        static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        LauncherForm owner;
        ThemeSnapshot snapshot;
        bool saved = false;
        bool suppress = true;
        int W, H;
        Color scrollBg;

        Panel scroll;
        ComboBox presetCombo;
        IconButton btnClose;
        Label bgLabel;
        NumericUpDown dimNum, surfNum;
        readonly Dictionary<string, TextBox> boxes = new Dictionary<string, TextBox>();
        readonly Dictionary<string, Panel> swatches = new Dictionary<string, Panel>();

        public ThemeEditorForm(LauncherForm ownerForm)
        {
            owner = ownerForm;
            snapshot = Theme.Snapshot();
            W = Ui.S(LogicalW);
            H = Ui.S(LogicalH);
            Text = "主题与背景";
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
            scrollBg = Draw.Blend(Theme.C("window.bg1"), Color.Black, 0.10f);
            PlaceBesideOwner();
            BuildControls();
            suppress = false;
            FormClosing += delegate (object s, FormClosingEventArgs e)
            {
                if (!saved)
                {
                    Theme.Restore(snapshot);
                    if (owner != null && !owner.IsDisposed) owner.PreviewTheme();
                }
            };
        }

        void PlaceBesideOwner()
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int x = owner.Right + Ui.S(14);
            int y = owner.Top;
            if (x + W > wa.Right) x = owner.Left - W - Ui.S(14);
            if (x < wa.Left) x = wa.Left + Math.Max(0, (wa.Width - W) / 2);
            if (y + H > wa.Bottom) y = Math.Max(wa.Top, wa.Bottom - H);
            if (y < wa.Top) y = wa.Top;
            Location = new Point(x, y);
        }

        Button SmallButton(string text, int x, int y, int w, int h)
        {
            Button b = new Button();
            b.Text = text;
            b.Font = Fonts.Chip;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = Theme.C("btn.ghost.border");
            b.BackColor = Theme.C("btn.ghost.bg");
            b.ForeColor = Theme.C("btn.ghost.text");
            b.Cursor = Cursors.Hand;
            b.TabStop = false;
            b.Bounds = new Rectangle(x, y, w, h);
            return b;
        }

        void AddGroupHeader(string text, ref int y)
        {
            Label gl = new Label();
            gl.Text = text;
            gl.Font = Fonts.Section;
            gl.ForeColor = Theme.C("footer.toast");
            gl.BackColor = scrollBg;
            gl.AutoSize = false;
            gl.Bounds = new Rectangle(Ui.S(12), y, Ui.S(410), Ui.S(22));
            gl.TextAlign = ContentAlignment.MiddleLeft;
            scroll.Controls.Add(gl);
            y += Ui.S(26);
        }

        void BuildControls()
        {
            // header close button
            int bs = Ui.S(32);
            btnClose = new IconButton("close");
            btnClose.Bounds = new Rectangle(W - Ui.S(18) - bs, Ui.S(16), bs, bs);
            btnClose.Click += delegate { CancelEditor(); };
            Controls.Add(btnClose);

            // preset combo
            presetCombo = new ComboBox();
            presetCombo.Font = Fonts.Chip;
            presetCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            presetCombo.FlatStyle = FlatStyle.Flat;
            presetCombo.BackColor = Theme.C("field.bg");
            presetCombo.ForeColor = Theme.C("field.text");
            presetCombo.Bounds = new Rectangle(Ui.S(104), Ui.S(60), Ui.S(150), Ui.S(28));
            foreach (ThemePreset p in Theme.Presets) presetCombo.Items.Add(p.Name);
            for (int i = 0; i < Theme.Presets.Length; i++)
                if (Theme.Presets[i].Key == Theme.PresetKey) presetCombo.SelectedIndex = i;
            presetCombo.SelectedIndexChanged += delegate
            {
                if (suppress) return;
                int idx = presetCombo.SelectedIndex;
                if (idx < 0 || idx >= Theme.Presets.Length) return;
                Theme.ApplyPreset(Theme.Presets[idx].Key);
                RefreshFromTheme();
                Preview();
            };
            Controls.Add(presetCombo);

            scroll = new Panel();
            scroll.Bounds = new Rectangle(Ui.S(20), Ui.S(94), Ui.S(480), Ui.S(536));
            scroll.BackColor = scrollBg;
            scroll.AutoScroll = true;
            Controls.Add(scroll);

            int y = Ui.S(8);
            string lastGroup = null;
            foreach (PartDef d in Theme.PartDefs)
            {
                if (d.Group != lastGroup)
                {
                    lastGroup = d.Group;
                    AddGroupHeader(d.Group, ref y);
                }
                string key = d.Key;
                Label lbl = new Label();
                lbl.Text = d.Label;
                lbl.Font = Fonts.Chip;
                lbl.ForeColor = Theme.C("title.text");
                lbl.BackColor = scrollBg;
                lbl.AutoSize = false;
                lbl.Bounds = new Rectangle(Ui.S(16), y, Ui.S(212), Ui.S(26));
                lbl.TextAlign = ContentAlignment.MiddleLeft;
                scroll.Controls.Add(lbl);

                TextBox tb = new TextBox();
                tb.Font = Fonts.Mono;
                tb.BorderStyle = BorderStyle.FixedSingle;
                tb.BackColor = Theme.C("field.bg");
                tb.ForeColor = Theme.C("field.text");
                tb.MaxLength = 7;
                tb.Text = Theme.ToHex(Theme.C(key));
                tb.TextAlign = HorizontalAlignment.Center;
                tb.Bounds = new Rectangle(Ui.S(236), y + Ui.S(1), Ui.S(98), Ui.S(24));
                tb.TextChanged += delegate (object s, EventArgs e)
                {
                    if (suppress) return;
                    TextBox tbx = (TextBox)s;
                    Color c;
                    if (Theme.TryHex(tbx.Text, out c))
                    {
                        tbx.ForeColor = Theme.C("field.text");
                        Theme.SetPart(key, c);
                        UpdateSwatch(key, c);
                        Preview();
                    }
                    else
                    {
                        tbx.ForeColor = Theme.C("status.error");
                    }
                };
                boxes[key] = tb;
                scroll.Controls.Add(tb);

                Panel sw = new Panel();
                sw.Size = new Size(Ui.S(38), Ui.S(24));
                sw.Location = new Point(Ui.S(344), y + Ui.S(1));
                sw.BackColor = Theme.C(key);
                sw.BorderStyle = BorderStyle.FixedSingle;
                sw.Cursor = Cursors.Hand;
                Panel swLocal = sw;
                TextBox tbLocal = tb;
                sw.Click += delegate { PickColor(key, tbLocal, swLocal); };
                swatches[key] = sw;
                scroll.Controls.Add(sw);
                y += Ui.S(32);
            }

            // background image section
            y += Ui.S(4);
            AddGroupHeader("背景图片", ref y);

            Label bl = new Label();
            bl.Text = "当前图片";
            bl.Font = Fonts.Chip;
            bl.ForeColor = Theme.C("title.text");
            bl.BackColor = scrollBg;
            bl.AutoSize = false;
            bl.Bounds = new Rectangle(Ui.S(16), y, Ui.S(96), Ui.S(26));
            bl.TextAlign = ContentAlignment.MiddleLeft;
            scroll.Controls.Add(bl);

            bgLabel = new Label();
            bgLabel.Font = Fonts.Small;
            bgLabel.ForeColor = Theme.C("caption.text");
            bgLabel.BackColor = scrollBg;
            bgLabel.AutoSize = false;
            bgLabel.AutoEllipsis = true;
            bgLabel.Bounds = new Rectangle(Ui.S(112), y, Ui.S(226), Ui.S(26));
            bgLabel.TextAlign = ContentAlignment.MiddleLeft;
            scroll.Controls.Add(bgLabel);
            y += Ui.S(32);

            Button choose = SmallButton("选择图片…", Ui.S(16), y, Ui.S(104), Ui.S(30));
            choose.Click += delegate { ChooseBackground(); };
            scroll.Controls.Add(choose);
            Button clear = SmallButton("清除图片", Ui.S(128), y, Ui.S(92), Ui.S(30));
            clear.Click += delegate { ClearBackground(); };
            scroll.Controls.Add(clear);
            y += Ui.S(42);

            Label dl = new Label();
            dl.Text = "背景蒙版深浅 (%)";
            dl.Font = Fonts.Chip;
            dl.ForeColor = Theme.C("title.text");
            dl.BackColor = scrollBg;
            dl.AutoSize = false;
            dl.Bounds = new Rectangle(Ui.S(16), y, Ui.S(212), Ui.S(28));
            dl.TextAlign = ContentAlignment.MiddleLeft;
            scroll.Controls.Add(dl);
            dimNum = new NumericUpDown();
            dimNum.Minimum = 0;
            dimNum.Maximum = 80;
            dimNum.Value = Math.Max(0, Math.Min(80, Theme.BackgroundDim));
            dimNum.Font = Fonts.Chip;
            dimNum.BackColor = Theme.C("field.bg");
            dimNum.ForeColor = Theme.C("field.text");
            dimNum.BorderStyle = BorderStyle.FixedSingle;
            dimNum.Bounds = new Rectangle(Ui.S(236), y, Ui.S(72), Ui.S(26));
            dimNum.ValueChanged += delegate
            {
                if (suppress) return;
                Theme.BackgroundDim = (int)dimNum.Value;
                Preview();
            };
            scroll.Controls.Add(dimNum);
            y += Ui.S(36);

            Label sl = new Label();
            sl.Text = "卡片不透明度 (%)";
            sl.Font = Fonts.Chip;
            sl.ForeColor = Theme.C("title.text");
            sl.BackColor = scrollBg;
            sl.AutoSize = false;
            sl.Bounds = new Rectangle(Ui.S(16), y, Ui.S(212), Ui.S(28));
            sl.TextAlign = ContentAlignment.MiddleLeft;
            scroll.Controls.Add(sl);
            surfNum = new NumericUpDown();
            surfNum.Minimum = 20;
            surfNum.Maximum = 100;
            surfNum.Value = Math.Max(20, Math.Min(100, Theme.SurfaceOpacity));
            surfNum.Font = Fonts.Chip;
            surfNum.BackColor = Theme.C("field.bg");
            surfNum.ForeColor = Theme.C("field.text");
            surfNum.BorderStyle = BorderStyle.FixedSingle;
            surfNum.Bounds = new Rectangle(Ui.S(236), y, Ui.S(72), Ui.S(26));
            surfNum.ValueChanged += delegate
            {
                if (suppress) return;
                Theme.SurfaceOpacity = (int)surfNum.Value;
                Preview();
            };
            scroll.Controls.Add(surfNum);
            y += Ui.S(38);

            Label note = new Label();
            note.Text = "支持 PNG / JPG / BMP，铺满窗口；图片不存在时自动回退到渐变背景。改颜色会实时预览，点保存才写入 config.ini。";
            note.Font = Fonts.Small;
            note.ForeColor = Theme.C("caption.text");
            note.BackColor = scrollBg;
            note.AutoSize = false;
            note.Bounds = new Rectangle(Ui.S(16), y, Ui.S(420), Ui.S(40));
            scroll.Controls.Add(note);
            y += Ui.S(48);
            scroll.AutoScrollMinSize = new Size(0, y);

            // bottom buttons
            int by = H - Ui.S(58);
            int bh = Ui.S(36);
            PillButton reset = new PillButton("恢复预设", false);
            reset.Bounds = new Rectangle(Ui.S(20), by, Ui.S(108), bh);
            reset.Click += delegate
            {
                Theme.ApplyPreset(Theme.PresetKey);
                RefreshFromTheme();
                Preview();
            };
            Controls.Add(reset);

            int saveW = Ui.S(96);
            PillButton save = new PillButton("保存", true);
            save.Bounds = new Rectangle(W - Ui.S(20) - saveW, by, saveW, bh);
            save.Click += delegate { SaveEditor(); };
            Controls.Add(save);

            int cw = Ui.S(86);
            PillButton cancel = new PillButton("取消", false);
            cancel.Bounds = new Rectangle(save.Left - Ui.S(10) - cw, by, cw, bh);
            cancel.Click += delegate { CancelEditor(); };
            Controls.Add(cancel);

            RefreshFromTheme();
        }

        void UpdateBgLabel()
        {
            if (bgLabel == null) return;
            if (string.IsNullOrEmpty(Theme.BackgroundImagePath))
            {
                bgLabel.Text = "（未设置，使用渐变色背景）";
                bgLabel.ForeColor = Theme.C("caption.text");
            }
            else if (Theme.BackgroundBitmap == null)
            {
                bgLabel.Text = "无法读取：" + Path.GetFileName(Theme.BackgroundImagePath);
                bgLabel.ForeColor = Theme.C("status.error");
            }
            else
            {
                bgLabel.Text = Path.GetFileName(Theme.BackgroundImagePath);
                bgLabel.ForeColor = Theme.C("caption.text");
            }
        }

        void RefreshFromTheme()
        {
            suppress = true;
            try
            {
                foreach (PartDef d in Theme.PartDefs)
                {
                    TextBox tb;
                    if (boxes.TryGetValue(d.Key, out tb))
                    {
                        tb.Text = Theme.ToHex(Theme.C(d.Key));
                        tb.ForeColor = Theme.C("field.text");
                    }
                    Panel sw;
                    if (swatches.TryGetValue(d.Key, out sw)) sw.BackColor = Theme.C(d.Key);
                }
                if (dimNum != null)
                {
                    int dv = Math.Max(0, Math.Min(80, Theme.BackgroundDim));
                    if (dimNum.Value != dv) dimNum.Value = dv;
                }
                if (surfNum != null)
                {
                    int sv = Math.Max(20, Math.Min(100, Theme.SurfaceOpacity));
                    if (surfNum.Value != sv) surfNum.Value = sv;
                }
                if (presetCombo != null)
                {
                    for (int i = 0; i < Theme.Presets.Length; i++)
                        if (Theme.Presets[i].Key == Theme.PresetKey && presetCombo.SelectedIndex != i) presetCombo.SelectedIndex = i;
                }
                UpdateBgLabel();
            }
            finally { suppress = false; }
        }

        void UpdateSwatch(string key, Color c)
        {
            Panel sw;
            if (swatches.TryGetValue(key, out sw)) sw.BackColor = c;
        }

        void PickColor(string key, TextBox tb, Panel sw)
        {
            using (ColorDialog cd = new ColorDialog())
            {
                cd.FullOpen = true;
                cd.AnyColor = true;
                cd.Color = Theme.C(key);
                if (cd.ShowDialog(this) == DialogResult.OK)
                {
                    Color c = cd.Color;
                    Theme.SetPart(key, c);
                    suppress = true;
                    tb.Text = Theme.ToHex(c);
                    tb.ForeColor = Theme.C("field.text");
                    suppress = false;
                    sw.BackColor = c;
                    Preview();
                }
            }
        }

        void ChooseBackground()
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "选择背景图片";
                ofd.Filter = "图片文件 (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp|所有文件 (*.*)|*.*";
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                Theme.BackgroundImagePath = ofd.FileName;
                Theme.LoadBackgroundImage();
                UpdateBgLabel();
                Preview();
            }
        }

        void ClearBackground()
        {
            Theme.BackgroundImagePath = "";
            Theme.LoadBackgroundImage();
            UpdateBgLabel();
            Preview();
        }

        void Preview()
        {
            if (owner != null && !owner.IsDisposed) owner.PreviewTheme();
        }

        void SaveEditor()
        {
            saved = true;
            if (owner != null && !owner.IsDisposed) owner.SaveSettings();
            DialogResult = DialogResult.OK;
            Close();
        }

        void CancelEditor()
        {
            Theme.Restore(snapshot);
            Preview();
            saved = true;
            DialogResult = DialogResult.Cancel;
            Close();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (LinearGradientBrush bg = new LinearGradientBrush(new Rectangle(0, 0, W, H), Theme.C("window.bg1"), Theme.C("window.bg2"), 90f))
                g.FillRectangle(bg, ClientRectangle);
            Draw.Glow(g, new Point(W - Ui.S(10), Ui.S(10)), Ui.S(180), Theme.C("logo.2"), 46);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            PaintKit.Prep(g);
            PaintKit.Text(g, "主题与背景", Fonts.Title, Theme.C("title.text"),
                new RectangleF(Ui.S(20), Ui.S(14), Ui.S(300), Ui.S(28)), StringAlignment.Near, StringAlignment.Center);
            PaintKit.Text(g, "逐部件十六进制色码 · 自定义背景图片 · 保存后写回 config.ini", Fonts.Sub, Theme.C("subtitle.text"),
                new RectangleF(Ui.S(21), Ui.S(40), Ui.S(430), Ui.S(16)), StringAlignment.Near, StringAlignment.Center);
            PaintKit.Text(g, "主题预设", Fonts.Section, Theme.C("section.text"),
                new RectangleF(Ui.S(20), Ui.S(60), Ui.S(82), Ui.S(26)), StringAlignment.Near, StringAlignment.Center);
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
