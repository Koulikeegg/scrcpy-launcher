using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ScrcpyLauncher
{
    // A lightweight self-drawn checklist of remote files/folders (no child controls per row).
    public class RemoteFileList : Panel
    {
        public readonly List<RemoteFileInfo> Files = new List<RemoteFileInfo>();
        readonly HashSet<string> selected = new HashSet<string>(StringComparer.Ordinal);
        readonly int rowH;
        int hoverIndex = -1;
        public bool Interactive = true;
        public string EmptyText = "正在读取手机 Download…";
        public event EventHandler SelectionChanged;
        public event Action<string> FolderActivated;

        public RemoteFileList()
        {
            rowH = Ui.S(34);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            AutoScroll = true;
            TabStop = true;
            BackColor = Draw.Blend(Theme.C("window.bg1"), Color.Black, 0.10f);
        }

        public int SelectedCount { get { return selected.Count; } }

        public void SetFiles(List<RemoteFileInfo> list)
        {
            Files.Clear();
            if (list != null) Files.AddRange(list);
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            foreach (RemoteFileInfo f in Files) names.Add(f.Name);
            selected.RemoveWhere(delegate (string n) { return !names.Contains(n); });
            AutoScrollPosition = new Point(0, 0);
            hoverIndex = -1;
            AutoScrollMinSize = new Size(0, Math.Max(1, Files.Count * rowH + Ui.S(4)));
            Invalidate();
            if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
        }

        public List<RemoteFileInfo> GetSelectedFiles()
        {
            List<RemoteFileInfo> list = new List<RemoteFileInfo>();
            foreach (RemoteFileInfo f in Files)
                if (selected.Contains(f.Name)) list.Add(f);
            return list;
        }

        public void ClearSelection()
        {
            if (selected.Count == 0) return;
            selected.Clear();
            Invalidate();
            if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
        }

        int IndexAt(int clientY)
        {
            int contentY = clientY - AutoScrollPosition.Y;
            if (contentY < 0) return -1;
            int idx = contentY / rowH;
            if (idx < 0 || idx >= Files.Count) return -1;
            return idx;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int idx = Interactive ? IndexAt(e.Y) : -1;
            if (idx != hoverIndex) { hoverIndex = idx; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (hoverIndex != -1) { hoverIndex = -1; Invalidate(); }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Interactive)
            {
                Focus();
                int idx = IndexAt(e.Y);
                if (idx >= 0)
                {
                    RemoteFileInfo item = Files[idx];
                    bool checkboxHit = e.X >= Ui.S(4) && e.X <= Ui.S(34);
                    if (item.IsDir && !checkboxHit)
                    {
                        if (FolderActivated != null) FolderActivated(item.Name);
                    }
                    else
                    {
                        string name = item.Name;
                        if (selected.Contains(name)) selected.Remove(name);
                        else selected.Add(name);
                        Invalidate();
                        if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
                    }
                }
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            hoverIndex = Interactive ? IndexAt(e.Y) : -1;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            PaintKit.Prep(g);
            if (Files.Count == 0)
            {
                PaintKit.Text(g, EmptyText, Fonts.Chip, Theme.C("caption.text"),
                    new RectangleF(Ui.S(12), 0, Width - Ui.S(24), Height), StringAlignment.Center, StringAlignment.Center);
                return;
            }
            int scrollY = AutoScrollPosition.Y;
            int first = Math.Max(0, (-scrollY) / rowH - 1);
            int last = Math.Min(Files.Count - 1, (-scrollY + Height) / rowH + 1);
            for (int i = first; i <= last; i++)
            {
                RemoteFileInfo f = Files[i];
                int ry = scrollY + i * rowH;
                RectangleF rr = new RectangleF(Ui.S(3), ry + Ui.S(1), Width - Ui.S(6), rowH - Ui.S(2));
                bool sel = selected.Contains(f.Name);
                if (sel)
                {
                    Draw.FillRound(g, rr, Ui.S(8), Theme.C("chip.on_bg"));
                    Draw.StrokeRound(g, new RectangleF(rr.X + 0.5f, rr.Y + 0.5f, rr.Width - 1, rr.Height - 1), Ui.S(8), Theme.C("chip.on_border"), 1f);
                }
                else if (Interactive && hoverIndex == i)
                {
                    Draw.FillRound(g, rr, Ui.S(8), Theme.C("chip.bg_hover"));
                }
                float box = Ui.S(16);
                float bx = Ui.S(12);
                float by = ry + (rowH - box) / 2f;
                RectangleF br = new RectangleF(bx, by, box, box);
                if (sel)
                {
                    Draw.FillRoundGradient(g, br, Ui.S(4.5f), Theme.C("logo.1"), Theme.C("logo.2"), 0f);
                    using (Pen p = new Pen(Theme.C("btn.primary.text"), Ui.S(1.9f)))
                    {
                        p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
                        PointF[] pts = new PointF[] {
                            new PointF(bx + Ui.S(3.6f), by + Ui.S(8.2f)),
                            new PointF(bx + Ui.S(6.9f), by + Ui.S(11.4f)),
                            new PointF(bx + Ui.S(12.4f), by + Ui.S(5.2f))
                        };
                        g.DrawLines(p, pts);
                    }
                }
                else
                {
                    Draw.FillRound(g, br, Ui.S(4.5f), Theme.C("field.bg"));
                    Draw.StrokeRound(g, new RectangleF(bx + 0.5f, by + 0.5f, box - 1, box - 1), Ui.S(4.5f), Theme.C("chip.border"), 1f);
                }
                float left = Ui.S(38);
                if (f.IsDir)
                {
                    float icx = Ui.S(47), icy = ry + rowH / 2f;
                    float dx = Ui.S(6.4f);
                    using (Pen fp = new Pen(Theme.C("logo.1"), Ui.S(1.5f)))
                    {
                        fp.LineJoin = LineJoin.Round; fp.StartCap = LineCap.Round; fp.EndCap = LineCap.Round;
                        using (GraphicsPath body = Draw.RoundRect(new RectangleF(icx - dx, icy - Ui.S(2.6f), dx * 2f, Ui.S(8.4f)), Ui.S(1.8f)))
                            g.DrawPath(fp, body);
                        g.DrawLine(fp, icx - dx + Ui.S(1f), icy - Ui.S(2.6f), icx - dx + Ui.S(1f), icy - Ui.S(4.8f));
                        g.DrawLine(fp, icx - dx + Ui.S(1f), icy - Ui.S(4.8f), icx - Ui.S(2f), icy - Ui.S(4.8f));
                        g.DrawLine(fp, icx - Ui.S(2f), icy - Ui.S(4.8f), icx + Ui.S(0.2f), icy - Ui.S(2.6f));
                    }
                    left = Ui.S(59);
                }
                float right = Width - Ui.S(118);
                Color nameColor = sel ? Theme.C("chip.on_text") : Theme.C("chip.text");
                if (Interactive && hoverIndex == i && !sel) nameColor = Theme.C("title.text");
                if (f.IsDir && !sel) nameColor = Theme.C("title.text");
                Font nameFont = (sel || f.IsDir) ? Fonts.ChipBold : Fonts.Chip;
                PaintKit.Text(g, f.Name, nameFont, nameColor,
                    new RectangleF(left, ry, Math.Max(Ui.S(40), right - left), rowH), StringAlignment.Near, StringAlignment.Center);
                PaintKit.Text(g, f.IsDir ? "文件夹 ›" : PhoneOps.FormatSize(f.Size), Fonts.Small, Theme.C("caption.text"),
                    new RectangleF(Width - Ui.S(114), ry, Ui.S(90), rowH), StringAlignment.Far, StringAlignment.Center);
            }
        }
    }

    public class FileTransferForm : Form
    {
        const int LogicalW = 520;
        const int LogicalH = 632;
        const int WM_NCLBUTTONDOWN = 0xA1;
        const int HTCAPTION = 0x2;

        [DllImport("user32.dll")]
        static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        LauncherForm owner;
        int W, H;
        IconButton btnClose;
        PillButton btnSend, btnReceive, btnRefresh, btnCancel, btnUp;
        RemoteFileList list;

        string serial = "";
        string currentPath = PhoneOps.DownloadRoot;
        string connText = "正在检查手机连接…";
        string connToken = "status.neutral";
        string statusText = "就绪 · 选择文件发送，或勾选手机文件/文件夹取回";
        string statusToken = "status.neutral";
        int progressPercent = -1;

        bool busy = false;
        bool loading = false;
        volatile bool cancelRequested = false;
        bool pendingClose = false;

        public FileTransferForm(LauncherForm ownerForm)
        {
            owner = ownerForm;
            W = Ui.S(LogicalW);
            H = Ui.S(LogicalH);
            Text = "文件传输";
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
            PlaceCentered();
            BuildControls();
            KeyDown += delegate (object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape) Close();
            };
            FormClosing += OnFormClosingSafe;
            Shown += async delegate { await RefreshListAsync(true); };
        }

        void PlaceCentered()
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

        void BuildControls()
        {
            int bs = Ui.S(32);
            btnClose = new IconButton("close");
            btnClose.Bounds = new Rectangle(W - Ui.S(18) - bs, Ui.S(16), bs, bs);
            btnClose.Click += delegate { Close(); };
            Controls.Add(btnClose);

            btnSend = new PillButton("选择文件发送…", true);
            btnSend.Bounds = new Rectangle(Ui.S(20), Ui.S(158), Ui.S(196), Ui.S(40));
            btnSend.Click += async delegate { await ChooseAndSendAsync(); };
            Controls.Add(btnSend);

            btnUp = new PillButton("上一级", false);
            btnUp.Bounds = new Rectangle(Ui.S(320), Ui.S(202), Ui.S(82), Ui.S(28));
            btnUp.Click += async delegate
            {
                if (busy || loading || !CanGoUp) return;
                GoUp();
                await RefreshListAsync(true);
            };
            Controls.Add(btnUp);

            btnRefresh = new PillButton("刷新列表", false);
            btnRefresh.Bounds = new Rectangle(Ui.S(410), Ui.S(202), Ui.S(90), Ui.S(28));
            btnRefresh.Click += async delegate
            {
                if (!busy && !loading) await RefreshListAsync(true);
            };
            Controls.Add(btnRefresh);

            list = new RemoteFileList();
            list.Bounds = new Rectangle(Ui.S(21), Ui.S(245), Ui.S(478), Ui.S(212));
            list.SelectionChanged += delegate { UpdateControlStates(); Invalidate(); };
            list.FolderActivated += delegate (string folderName)
            {
                if (busy || loading) return;
                OpenFolder(folderName);
            };
            Controls.Add(list);

            btnReceive = new PillButton("取回所选到电脑…", true);
            btnReceive.Bounds = new Rectangle(Ui.S(20), Ui.S(490), Ui.S(218), Ui.S(42));
            btnReceive.Click += async delegate { await ChooseAndReceiveAsync(); };
            Controls.Add(btnReceive);

            btnCancel = new PillButton("取消传输", false);
            btnCancel.Bounds = new Rectangle(Ui.S(250), Ui.S(490), Ui.S(130), Ui.S(42));
            btnCancel.Visible = false;
            btnCancel.Click += delegate
            {
                if (!busy || cancelRequested) return;
                cancelRequested = true;
                btnCancel.Enabled = false;
                btnCancel.Invalidate();
                statusText = "正在取消传输，请稍候…";
                statusToken = "status.warn";
                Invalidate();
            };
            Controls.Add(btnCancel);
            UpdateControlStates();
        }

        void OnFormClosingSafe(object sender, FormClosingEventArgs e)
        {
            if (busy)
            {
                e.Cancel = true;
                pendingClose = true;
                if (!cancelRequested)
                {
                    cancelRequested = true;
                    statusText = "正在取消传输，完成后自动关闭…";
                    statusToken = "status.warn";
                    if (btnCancel != null) { btnCancel.Enabled = false; btnCancel.Invalidate(); }
                    Invalidate();
                }
            }
        }

        void UpdateControlStates()
        {
            bool idle = !busy && !loading;
            if (btnSend != null) { btnSend.Enabled = idle; btnSend.Invalidate(); }
            if (btnRefresh != null) { btnRefresh.Enabled = idle; btnRefresh.Invalidate(); }
            if (btnUp != null) { btnUp.Enabled = idle && CanGoUp; btnUp.Invalidate(); }
            if (btnReceive != null) { btnReceive.Enabled = idle && list != null && list.SelectedCount > 0; btnReceive.Invalidate(); }
            if (btnCancel != null)
            {
                btnCancel.Visible = busy;
                btnCancel.Enabled = busy && !cancelRequested;
                btnCancel.Invalidate();
            }
            if (list != null)
            {
                list.Interactive = idle;
                if (!idle) list.Cursor = Cursors.Default;
                else list.Cursor = Cursors.Hand;
                list.Invalidate();
            }
        }

        void SetBusy(bool b)
        {
            busy = b;
            UpdateControlStates();
            Invalidate();
        }

        bool CanGoUp
        {
            get
            {
                return currentPath != PhoneOps.DownloadRoot &&
                       currentPath.StartsWith(PhoneOps.DownloadRoot + "/", StringComparison.Ordinal);
            }
        }

        void GoUp()
        {
            if (!CanGoUp) return;
            int slash = currentPath.LastIndexOf('/');
            if (slash <= 0) return;
            currentPath = currentPath.Substring(0, slash);
            if (currentPath.Length < PhoneOps.DownloadRoot.Length) currentPath = PhoneOps.DownloadRoot;
            list.ClearSelection();
        }

        async void OpenFolder(string folderName)
        {
            if (busy || loading || string.IsNullOrEmpty(folderName)) return;
            currentPath = PhoneOps.JoinRemotePath(currentPath, folderName);
            list.ClearSelection();
            await RefreshListAsync(true);
        }

        Action<int> MakeProgressCallback()
        {
            return delegate (int pct)
            {
                if (IsDisposed || !IsHandleCreated) return;
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        if (IsDisposed || !busy) return;
                        progressPercent = Math.Max(0, Math.Min(100, pct));
                        Invalidate();
                    }));
                }
                catch { }
            };
        }

        async Task RefreshListAsync(bool announce)
        {
            if (busy || loading) return;
            loading = true;
            UpdateControlStates();
            try
            {
                if (announce)
                {
                    statusText = "正在读取手机文件夹…";
                    statusToken = "status.info";
                    progressPercent = -1;
                    Invalidate();
                }
                string s = "";
                try { s = owner != null && !owner.IsDisposed ? owner.GetPreferredSerial() : PhoneOps.FirstDeviceSerial(); }
                catch { s = ""; }
                serial = s ?? "";
                if (serial.Length == 0)
                {
                    connText = "未连接 · 请先在启动器连接手机";
                    connToken = "status.warn";
                    list.EmptyText = "没有已连接的设备";
                    list.SetFiles(new List<RemoteFileInfo>());
                    if (announce)
                    {
                        statusText = "未检测到已连接的手机 · 请先连接后再刷新";
                        statusToken = "status.warn";
                    }
                    return;
                }
                if (announce)
                {
                    connText = "正在读取手机文件夹…";
                    connToken = "status.info";
                    list.EmptyText = "正在读取手机文件夹…";
                    list.Invalidate();
                    Invalidate();
                }
                string useSerial = serial;
                string usePath = currentPath;
                RemoteListing rr = await Task.Run(delegate { return PhoneOps.ListDirectory(useSerial, usePath); });
                if (IsDisposed) return;
                if (rr.Ok)
                {
                    connText = "已连接 · " + serial;
                    connToken = "status.success";
                    list.EmptyText = currentPath == PhoneOps.DownloadRoot ? "Download 文件夹里没有可显示的文件或文件夹" : "这个文件夹是空的";
                    list.SetFiles(rr.Files);
                    if (announce)
                    {
                        statusText = "已读取 " + rr.Files.Count + " 项 · 点文件夹进入，勾选后可取回电脑";
                        statusToken = "status.neutral";
                    }
                }
                else
                {
                    connText = "读取失败 · " + serial;
                    connToken = "status.error";
                    list.EmptyText = "读取手机文件夹失败";
                    list.SetFiles(new List<RemoteFileInfo>());
                    if (announce)
                    {
                        statusText = rr.Message;
                        statusToken = "status.error";
                    }
                }
            }
            catch (Exception ex)
            {
                if (!IsDisposed && announce)
                {
                    statusText = "读取列表失败：" + ex.Message;
                    statusToken = "status.error";
                }
            }
            finally
            {
                loading = false;
                if (!IsDisposed)
                {
                    UpdateControlStates();
                    Invalidate();
                }
            }
        }

        static string ShortName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            if (name.Length <= 30) return name;
            return name.Substring(0, 12) + "…" + name.Substring(name.Length - 12);
        }

        async Task ChooseAndSendAsync()
        {
            if (busy || loading) return;
            string[] files;
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "选择要发送到手机的文件（可多选）";
                ofd.Multiselect = true;
                ofd.CheckFileExists = true;
                ofd.Filter = "所有文件 (*.*)|*.*";
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                files = ofd.FileNames;
            }
            if (files == null || files.Length == 0) return;
            await SendFilesAsync(files);
        }

        async Task SendFilesAsync(string[] files)
        {
            if (string.IsNullOrEmpty(serial))
            {
                statusText = "没有已连接的手机 · 请先在启动器连接";
                statusToken = "status.warn";
                Invalidate();
                return;
            }
            loading = true;
            UpdateControlStates();
            RemoteListing check = null;
            try
            {
                string useSerial = serial;
                check = await Task.Run(delegate { return PhoneOps.ListDirectory(useSerial, PhoneOps.DownloadRoot); });
            }
            catch { check = null; }
            loading = false;
            UpdateControlStates();
            if (IsDisposed) return;
            if (check == null || !check.Ok)
            {
                statusText = check != null ? check.Message : "读取手机 Download 失败";
                statusToken = "status.error";
                Invalidate();
                return;
            }
            if (currentPath == PhoneOps.DownloadRoot)
            {
                list.EmptyText = "Download 文件夹里没有可显示的文件或文件夹";
                list.SetFiles(check.Files);
            }
            HashSet<string> remoteNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (RemoteFileInfo rf in check.Files) remoteNames.Add(rf.Name);
            List<string> conflicts = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string local in files)
            {
                string nm = Path.GetFileName(local);
                if ((remoteNames.Contains(nm) || !seen.Add(nm)) && !conflicts.Contains(nm)) conflicts.Add(nm);
            }
            if (conflicts.Count > 0)
            {
                string msg = "以下文件在手机 Download 中已存在（或本次重复），继续会覆盖：\n\n" +
                    string.Join("\n", conflicts.ToArray()) + "\n\n是否继续？";
                if (MessageBox.Show(this, msg, "确认覆盖", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                {
                    statusText = "已取消发送 · 没有修改手机上的文件";
                    statusToken = "status.neutral";
                    Invalidate();
                    return;
                }
            }
            cancelRequested = false;
            progressPercent = 0;
            SetBusy(true);
            Action<int> pcb = MakeProgressCallback();
            int ok = 0, fail = 0;
            string lastErr = "";
            bool canceled = false;
            int total = files.Length;
            try
            {
                for (int i = 0; i < total; i++)
                {
                    if (cancelRequested) { canceled = true; break; }
                    string local = files[i];
                    string name = Path.GetFileName(local);
                    progressPercent = 0;
                    statusText = string.Format("正在发送 {0}/{1} · {2}", i + 1, total, ShortName(name));
                    statusToken = "status.info";
                    Invalidate();
                    TransferOutcome tr = await Task.Run(delegate
                    {
                        return PhoneOps.PushFile(serial, local, name, pcb, delegate { return cancelRequested; });
                    });
                    if (IsDisposed) return;
                    if (tr.Ok) ok++;
                    else if (tr.Canceled) { canceled = true; break; }
                    else { fail++; lastErr = tr.Message; }
                }
            }
            catch (Exception ex)
            {
                fail++;
                lastErr = ex.Message;
            }
            bool wasPendingClose = pendingClose;
            pendingClose = false;
            bool wasCancel = cancelRequested && (canceled || fail > 0 || ok == 0);
            cancelRequested = false;
            SetBusy(false);
            if (canceled || wasCancel)
            {
                progressPercent = 0;
                statusText = "已取消传输" + (ok > 0 ? " · 已完成 " + ok + " 个文件" : "");
                statusToken = "status.warn";
            }
            else if (fail == 0)
            {
                progressPercent = 100;
                statusText = "发送完成 · 成功 " + ok + " 个文件 → 手机 Download";
                statusToken = "status.success";
            }
            else if (ok > 0)
            {
                progressPercent = 100;
                statusText = "部分完成 · 成功 " + ok + " 个，失败 " + fail + " 个 · " + lastErr;
                statusToken = "status.warn";
            }
            else
            {
                progressPercent = 0;
                statusText = "发送失败：" + lastErr;
                statusToken = "status.error";
            }
            Invalidate();
            if (wasPendingClose) { Close(); return; }
            await RefreshListAsync(false);
        }

        async Task ChooseAndReceiveAsync()
        {
            if (busy || loading) return;
            List<RemoteFileInfo> picked = list.GetSelectedFiles();
            if (picked.Count == 0)
            {
                statusText = "请先在列表中勾选要取回的文件或文件夹";
                statusToken = "status.warn";
                Invalidate();
                return;
            }
            if (string.IsNullOrEmpty(serial))
            {
                statusText = "没有已连接的手机 · 请先在启动器连接";
                statusToken = "status.warn";
                Invalidate();
                return;
            }
            string basePath = currentPath;
            string dir = "";
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                fbd.Description = "选择保存到电脑的文件夹";
                fbd.ShowNewFolderButton = true;
                if (fbd.ShowDialog(this) != DialogResult.OK) return;
                dir = fbd.SelectedPath;
            }
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;
            List<string> conflicts = new List<string>();
            foreach (RemoteFileInfo f in picked)
            {
                string lp = Path.Combine(dir, f.Name);
                if (File.Exists(lp) || Directory.Exists(lp)) conflicts.Add(f.Name);
            }
            if (conflicts.Count > 0)
            {
                string msg = "目标文件夹中已存在以下同名文件或文件夹，继续会覆盖同名文件（文件夹会合并）：\n\n" +
                    string.Join("\n", conflicts.ToArray()) + "\n\n是否继续？";
                if (MessageBox.Show(this, msg, "确认覆盖", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                {
                    statusText = "已取消取回 · 没有修改电脑上的文件";
                    statusToken = "status.neutral";
                    Invalidate();
                    return;
                }
            }
            cancelRequested = false;
            progressPercent = 0;
            SetBusy(true);
            Action<int> pcb = MakeProgressCallback();
            int ok = 0, fail = 0;
            string lastErr = "";
            bool canceled = false;
            int total = picked.Count;
            try
            {
                for (int i = 0; i < total; i++)
                {
                    if (cancelRequested) { canceled = true; break; }
                    RemoteFileInfo rf = picked[i];
                    progressPercent = 0;
                    string label = (rf.IsDir ? "文件夹 " : "") + ShortName(rf.Name);
                    statusText = string.Format("正在取回 {0}/{1} · {2}", i + 1, total, label);
                    statusToken = "status.info";
                    Invalidate();
                    string remoteItemPath = PhoneOps.JoinRemotePath(basePath, rf.Name);
                    TransferOutcome tr = await Task.Run(delegate
                    {
                        if (rf.IsDir)
                            return PhoneOps.PullFolder(serial, remoteItemPath, rf.Name, rf.Size, dir, pcb, delegate { return cancelRequested; });
                        return PhoneOps.PullFileFrom(serial, remoteItemPath, rf.Name, rf.Size, dir, pcb, delegate { return cancelRequested; });
                    });
                    if (IsDisposed) return;
                    if (tr.Ok) ok++;
                    else if (tr.Canceled) { canceled = true; break; }
                    else { fail++; lastErr = tr.Message; }
                }
            }
            catch (Exception ex)
            {
                fail++;
                lastErr = ex.Message;
            }
            bool wasPendingClose = pendingClose;
            pendingClose = false;
            bool wasCancel = cancelRequested && (canceled || fail > 0 || ok == 0);
            cancelRequested = false;
            SetBusy(false);
            if (canceled || wasCancel)
            {
                progressPercent = 0;
                statusText = "已取消取回" + (ok > 0 ? " · 已保存 " + ok + " 项" : "");
                statusToken = "status.warn";
            }
            else if (fail == 0)
            {
                progressPercent = 100;
                statusText = "取回完成 · 成功 " + ok + " 项 → " + dir;
                statusToken = "status.success";
            }
            else if (ok > 0)
            {
                progressPercent = 100;
                statusText = "部分完成 · 成功 " + ok + " 个，失败 " + fail + " 个 · " + lastErr;
                statusToken = "status.warn";
            }
            else
            {
                progressPercent = 0;
                statusText = "取回失败：" + lastErr;
                statusToken = "status.error";
            }
            Invalidate();
            if (wasPendingClose) Close();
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

            PaintKit.Text(g, "文件传输", Fonts.Title, Theme.C("title.text"),
                new RectangleF(Ui.S(20), Ui.S(14), Ui.S(300), Ui.S(28)), StringAlignment.Near, StringAlignment.Center);
            PaintKit.Text(g, "电脑 ↔ 手机 · 浏览手机 Download 文件夹", Fonts.Sub, Theme.C("subtitle.text"),
                new RectangleF(Ui.S(21), Ui.S(41), Ui.S(420), Ui.S(16)), StringAlignment.Near, StringAlignment.Center);

            // connection card
            RectangleF card = new RectangleF(Ui.S(20), Ui.S(84), W - Ui.S(40), Ui.S(40));
            Draw.FillRound(g, card, Ui.S(12), Theme.C("chip.bg"));
            Draw.StrokeRound(g, new RectangleF(card.X + 0.5f, card.Y + 0.5f, card.Width - 1, card.Height - 1), Ui.S(12), Theme.C("chip.border"), 1f);
            float dx = Ui.S(35), dy = Ui.S(104);
            Color cc = Theme.C(connToken);
            using (SolidBrush halo = new SolidBrush(Draw.Alpha(cc, 48)))
                g.FillEllipse(halo, dx - Ui.S(6.2f), dy - Ui.S(6.2f), Ui.S(12.4f), Ui.S(12.4f));
            using (SolidBrush dot = new SolidBrush(cc))
                g.FillEllipse(dot, dx - Ui.S(3.2f), dy - Ui.S(3.2f), Ui.S(6.4f), Ui.S(6.4f));
            PaintKit.Text(g, connText, Fonts.Status, Draw.Blend(cc, Theme.C("title.text"), 0.28f),
                new RectangleF(Ui.S(48), card.Y, card.Width - Ui.S(60), card.Height), StringAlignment.Near, StringAlignment.Center);

            Color sectionColor = Theme.C("section.text");
            PaintKit.Text(g, "发送到手机", Fonts.Section, sectionColor,
                new RectangleF(Ui.S(21), Ui.S(136), Ui.S(200), Ui.S(18)), StringAlignment.Near, StringAlignment.Center);
            PaintKit.Text(g, "可多选文件 · 保存到手机 /sdcard/Download/", Fonts.Small, Theme.C("caption.text"),
                new RectangleF(Ui.S(230), Ui.S(158), W - Ui.S(250), Ui.S(40)), StringAlignment.Near, StringAlignment.Center);

            PaintKit.Text(g, "手机文件", Fonts.Section, sectionColor,
                new RectangleF(Ui.S(21), Ui.S(206), Ui.S(260), Ui.S(18)), StringAlignment.Near, StringAlignment.Center);
            PaintKit.Text(g, currentPath, Fonts.Small, Theme.C("caption.text"),
                new RectangleF(Ui.S(23), Ui.S(224), W - Ui.S(46), Ui.S(16)), StringAlignment.Near, StringAlignment.Center);

            // list frame + background
            RectangleF lr = new RectangleF(Ui.S(20), Ui.S(244), W - Ui.S(40), Ui.S(214));
            Draw.FillRound(g, lr, Ui.S(11), Draw.Blend(Theme.C("window.bg1"), Color.Black, 0.10f));
            Draw.StrokeRound(g, new RectangleF(lr.X + 0.5f, lr.Y + 0.5f, lr.Width - 1, lr.Height - 1), Ui.S(11), Theme.C("chip.border"), 1f);

            // selection summary
            PaintKit.Text(g, "已选 " + list.SelectedCount + " 项 / 共 " + list.Files.Count + " 项", Fonts.Small, Theme.C("caption.text"),
                new RectangleF(Ui.S(23), Ui.S(466), Ui.S(250), Ui.S(18)), StringAlignment.Near, StringAlignment.Center);
            PaintKit.Text(g, "点文件夹进入 · 勾选后可下载", Fonts.Small, Theme.C("caption.text"),
                new RectangleF(Ui.S(300), Ui.S(466), Ui.S(197), Ui.S(18)), StringAlignment.Far, StringAlignment.Center);

            // bottom status + progress
            Color sc = Theme.C(statusToken);
            float pctW = progressPercent >= 0 ? Ui.S(54) : 0;
            PaintKit.Text(g, statusText, Fonts.Status, Draw.Blend(sc, Theme.C("title.text"), 0.28f),
                new RectangleF(Ui.S(21), Ui.S(546), W - Ui.S(42) - pctW, Ui.S(22)), StringAlignment.Near, StringAlignment.Center);
            if (progressPercent >= 0)
            {
                PaintKit.Text(g, progressPercent + "%", Fonts.Status, Theme.C("title.text"),
                    new RectangleF(W - Ui.S(20) - pctW, Ui.S(546), pctW, Ui.S(22)), StringAlignment.Far, StringAlignment.Center);
            }
            RectangleF bar = new RectangleF(Ui.S(20), Ui.S(574), W - Ui.S(40), Ui.S(10));
            Draw.FillRound(g, bar, Ui.S(5), Theme.C("seg.bg"));
            Draw.StrokeRound(g, new RectangleF(bar.X + 0.5f, bar.Y + 0.5f, bar.Width - 1, bar.Height - 1), Ui.S(5), Theme.C("seg.border"), 1f);
            if (progressPercent > 0)
            {
                float fillW = Math.Max(Ui.S(10), bar.Width * Math.Min(100, progressPercent) / 100f);
                Draw.FillRoundGradient(g, new RectangleF(bar.X, bar.Y, fillW, bar.Height), Ui.S(5), Theme.C("logo.1"), Theme.C("logo.2"), 0f);
            }
            PaintKit.Text(g, "提示：大文件建议 USB 直连 · 取消会结束当前 adb 传输进程", Fonts.Small, Theme.C("caption.text"),
                new RectangleF(Ui.S(21), Ui.S(592), W - Ui.S(42), Ui.S(16)), StringAlignment.Near, StringAlignment.Center);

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
