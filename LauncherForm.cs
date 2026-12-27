using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ScrcpyLauncher
{
    public class LauncherForm : Form
    {
        const int LogicalW = 440;
        const int LogicalH = 618;
        const int WM_NCLBUTTONDOWN = 0xA1;
        const int HTCAPTION = 0x2;

        [DllImport("user32.dll")]
        static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        int W, H;
        string configPath, pidPath;
        string mode = "wifi";
        bool initTurnScreenOff = true, initStayAwake = true, initAlwaysOnTop = false, initNoControl = false, initKeyboardUhid = false;
        int initQuality = 1;
        string initAddress = "";

        ToggleChip chipScreenOff, chipAwake, chipTop, chipReadOnly, chipKeyboard;
        SegmentedControl segConnect, segQuality;
        PillButton btnProbe, btnConnect;
        AccentButton btnLaunch;
        IconButton btnPalette, btnFiles, btnMin, btnClose;
        TextBox addressBox;
        ToolTip tips;
        Timer toastTimer;

        string statusText = "正在检查连接…";
        string statusToken = "status.neutral";
        Color StatusColor { get { return Theme.C(statusToken); } }
        string footerOverride = null;
        string footerNote = "免费开源项目 · 倡导不收费传播或售卖";
        int statusGen = 0;

        bool busy = false;
        bool launching = false;
        bool stopping = false;
        Process mirrorProc = null;
        StringBuilder currentErr = null;

        public LauncherForm()
        {
            W = Ui.S(LogicalW);
            H = Ui.S(LogicalH);
            Text = "scrcpy 控制台 · 安卓手机投屏";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(W, H);
            MinimumSize = new Size(W, H);
            MaximumSize = new Size(W, H);
            ShowInTaskbar = true;
            KeyPreview = true;
            BackColor = Color.Black;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.ResizeRedraw, true);
            configPath = Path.Combine(Application.StartupPath, "config.ini");
            pidPath = Path.Combine(Application.StartupPath, "mirror.pid");
            LoadSettings();
            BackColor = Theme.C("window.bg2");
            using (GraphicsPath p = Draw.RoundRect(new RectangleF(0, 0, W, H), Ui.S(20)))
                Region = new Region(p);
            BuildControls();
            TryAdoptExisting();
            Shown += OnShownAsync;
            FormClosing += delegate (object s, FormClosingEventArgs e) { SaveSettings(); };
            FormClosed += delegate (object s, FormClosedEventArgs e) { Fonts.DisposeAll(); };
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

        void LoadSettings()
        {
            bool exists = File.Exists(configPath);
            Config.Load(configPath);
            PhoneOps.UseScrcpyDir(Config.Get("general", "scrcpy_dir", ""));
            if (exists)
            {
                mode = Config.Get("general", "mode", "wifi");
                if (mode != "usb") mode = "wifi";
                initAddress = Config.Get("general", "address", "");
                initTurnScreenOff = Config.GetBool("general", "turn_screen_off", true);
                initStayAwake = Config.GetBool("general", "stay_awake", true);
                initAlwaysOnTop = Config.GetBool("general", "always_on_top", false);
                initNoControl = Config.GetBool("general", "no_control", false);
                initKeyboardUhid = Config.GetBool("general", "keyboard_uhid", false);
                int q;
                if (int.TryParse(Config.Get("general", "quality", "1"), out q)) initQuality = Math.Max(0, Math.Min(3, q));
                string preset = Config.Get("theme", "preset", "midnight");
                Theme.ApplyPreset(preset);
                // allow hand-edited hex colours in config.ini
                Theme.Accent1 = Theme.Hex(Config.Get("theme", "accent1", ""), Theme.Accent1);
                Theme.Accent2 = Theme.Hex(Config.Get("theme", "accent2", ""), Theme.Accent2);
                Theme.Bg1 = Theme.Hex(Config.Get("theme", "bg1", ""), Theme.Bg1);
                Theme.Bg2 = Theme.Hex(Config.Get("theme", "bg2", ""), Theme.Bg2);
                Theme.Panel = Theme.Hex(Config.Get("theme", "panel", ""), Theme.Panel);
                Theme.PanelHover = Theme.Hex(Config.Get("theme", "panel_hover", ""), Theme.PanelHover);
                Theme.Border = Theme.Hex(Config.Get("theme", "border", ""), Theme.Border);
                Theme.Text = Theme.Hex(Config.Get("theme", "text", ""), Theme.Text);
                Theme.SubText = Theme.Hex(Config.Get("theme", "subtext", ""), Theme.SubText);
                Theme.Field = Theme.Hex(Config.Get("theme", "field", ""), Theme.Field);
                Theme.Track = Theme.Hex(Config.Get("theme", "track", ""), Theme.Track);
                Theme.RebuildDefaults();
                Theme.LoadOverridesFromConfig();
                int bgDim = 45, surfOpacity = 76;
                int.TryParse(Config.Get("theme", "background_dim", "45"), out bgDim);
                int.TryParse(Config.Get("theme", "surface_opacity", "76"), out surfOpacity);
                Theme.SetBackground(Config.Get("theme", "background_image", ""), bgDim, surfOpacity, true);
            }
            else
            {
                Theme.ApplyPreset("midnight");
                Theme.SetBackground("", 45, 76, true);
                mode = "wifi";
                initAddress = PhoneOps.FirstDeviceSerial();
            }
        }

        void BuildControls()
        {
            int L = Ui.S(24);
            int CW = Ui.S(392);

            // header icon buttons
            int bs = Ui.S(32);
            int bx = W - Ui.S(24) - bs;
            btnClose = new IconButton("close");
            btnClose.Bounds = new Rectangle(bx, Ui.S(22), bs, bs);
            btnClose.Click += delegate { Close(); };
            Controls.Add(btnClose);
            bx -= bs + Ui.S(4);
            btnMin = new IconButton("min");
            btnMin.Bounds = new Rectangle(bx, Ui.S(22), bs, bs);
            btnMin.Click += delegate { WindowState = FormWindowState.Minimized; };
            Controls.Add(btnMin);
            bx -= bs + Ui.S(4);
            btnPalette = new IconButton("palette");
            btnPalette.Bounds = new Rectangle(bx, Ui.S(22), bs, bs);
            btnPalette.Click += delegate { OpenThemeEditor(); };
            Controls.Add(btnPalette);
            bx -= bs + Ui.S(4);
            btnFiles = new IconButton("files");
            btnFiles.Bounds = new Rectangle(bx, Ui.S(22), bs, bs);
            btnFiles.Click += delegate { OpenFileTransfer(); };
            Controls.Add(btnFiles);

            // connection mode
            segConnect = new SegmentedControl(new string[] { "无线调试", "USB 直连" });
            segConnect.Bounds = new Rectangle(L, Ui.S(92), CW, Ui.S(36));
            segConnect.SelectedIndex = mode == "usb" ? 1 : 0;
            segConnect.SelectedChanged += OnConnectModeChanged;
            Controls.Add(segConnect);

            // address box
            addressBox = new TextBox();
            addressBox.BorderStyle = BorderStyle.None;
            addressBox.Font = Fonts.Mono;
            addressBox.BackColor = Theme.C("field.bg");
            addressBox.ForeColor = Theme.C("field.text");
            addressBox.Text = initAddress;
            addressBox.ShortcutsEnabled = true;
            int ah = addressBox.PreferredHeight;
            int fieldH = Ui.S(42);
            addressBox.Bounds = new Rectangle(L + Ui.S(14), Ui.S(154) + (fieldH - ah) / 2, Ui.S(244 - 28), ah);
            addressBox.Enter += delegate { Invalidate(); };
            addressBox.Leave += delegate { Invalidate(); };
            addressBox.KeyDown += delegate (object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    if (!busy) { var t = ConnectWifiAsync(); }
                }
            };
            Controls.Add(addressBox);

            btnProbe = new PillButton("探测", false);
            btnProbe.Bounds = new Rectangle(Ui.S(276), Ui.S(154), Ui.S(56), Ui.S(42));
            btnProbe.Click += async delegate { await ProbeAsync(); };
            Controls.Add(btnProbe);

            btnConnect = new PillButton("连接", true);
            btnConnect.Bounds = new Rectangle(Ui.S(338), Ui.S(154), Ui.S(78), Ui.S(42));
            btnConnect.Click += async delegate { await ConnectWifiAsync(); };
            Controls.Add(btnConnect);

            // chips
            int gap = Ui.S(10);
            int chipW = (CW - gap) / 2;
            int chipH = Ui.S(40);
            chipScreenOff = new ToggleChip("息屏投屏");
            chipScreenOff.Bounds = new Rectangle(L, Ui.S(264), chipW, chipH);
            chipScreenOff.Checked = initTurnScreenOff;
            chipScreenOff.CheckedChanged += delegate { SaveSettings(); };
            Controls.Add(chipScreenOff);
            chipAwake = new ToggleChip("保持唤醒");
            chipAwake.Bounds = new Rectangle(L + chipW + gap, Ui.S(264), chipW, chipH);
            chipAwake.Checked = initStayAwake;
            chipAwake.CheckedChanged += delegate { SaveSettings(); };
            Controls.Add(chipAwake);
            chipTop = new ToggleChip("窗口置顶");
            chipTop.Bounds = new Rectangle(L, Ui.S(312), chipW, chipH);
            chipTop.Checked = initAlwaysOnTop;
            chipTop.CheckedChanged += delegate { SaveSettings(); };
            Controls.Add(chipTop);
            chipReadOnly = new ToggleChip("只读模式");
            chipReadOnly.Bounds = new Rectangle(L + chipW + gap, Ui.S(312), chipW, chipH);
            chipReadOnly.Checked = initNoControl;
            chipReadOnly.CheckedChanged += delegate { SaveSettings(); };
            Controls.Add(chipReadOnly);
            chipKeyboard = new ToggleChip("电脑键盘直输");
            chipKeyboard.Bounds = new Rectangle(L, Ui.S(360), CW, chipH);
            chipKeyboard.Checked = initKeyboardUhid;
            chipKeyboard.CheckedChanged += delegate { SaveSettings(); };
            Controls.Add(chipKeyboard);

            // quality
            segQuality = new SegmentedControl(new string[] { "流畅", "均衡", "高清", "原画" });
            segQuality.PartPrefix = "quality";
            segQuality.Bounds = new Rectangle(L, Ui.S(432), CW, Ui.S(36));
            segQuality.SelectedIndex = initQuality;
            segQuality.SelectedChanged += delegate { SaveSettings(); Invalidate(); };
            Controls.Add(segQuality);

            // launch button
            btnLaunch = new AccentButton();
            btnLaunch.Bounds = new Rectangle(L, Ui.S(506), CW, Ui.S(52));
            btnLaunch.Click += async delegate { await LaunchClickedAsync(); };
            Controls.Add(btnLaunch);

            tips = new ToolTip();
            tips.AutoPopDelay = 7000;
            tips.InitialDelay = 260;
            tips.ReshowDelay = 120;
            tips.SetToolTip(btnPalette, "打开主题编辑：逐部件颜色 + 自定义背景图片");
            tips.SetToolTip(btnFiles, "文件传输：发送文件到手机 Download，或从手机取回文件");
            tips.SetToolTip(btnMin, "最小化");
            tips.SetToolTip(btnClose, "退出启动器（正在运行的投屏窗口会保留）");
            tips.SetToolTip(chipScreenOff, "启动后立刻熄灭手机屏幕，电脑继续显示并可控（--turn-screen-off）");
            tips.SetToolTip(chipAwake, "投屏期间保持手机唤醒（--stay-awake）");
            tips.SetToolTip(chipTop, "投屏窗口始终显示在最前面（--always-on-top）");
            tips.SetToolTip(chipReadOnly, "只看不控：鼠标键盘不会操作手机（--no-control）");
            tips.SetToolTip(chipKeyboard, "电脑键盘模拟实体 HID 键盘直接输入，手机不弹软键盘（--keyboard=uhid）；首次需在手机「实体键盘」里配置布局");
            tips.SetToolTip(btnProbe, "扫描手机端口，自动找出无线调试的新端口并连接");
            tips.SetToolTip(btnConnect, "连接或重连当前填写的无线调试地址");
            tips.SetToolTip(btnLaunch, "启动 scrcpy 投屏窗口；运行中再次点击可停止");
            tips.SetToolTip(addressBox, "手机上「开发者选项 → 无线调试」页面显示的 IP 地址和端口");

            ApplyModeUi();
        }

        void OnConnectModeChanged(object sender, EventArgs e)
        {
            mode = segConnect.SelectedIndex == 1 ? "usb" : "wifi";
            ApplyModeUi();
            SaveSettings();
            var t = RefreshStatusAsync();
        }

        void ApplyModeUi()
        {
            bool wifi = mode == "wifi";
            if (addressBox != null) addressBox.Visible = wifi;
            if (btnProbe != null) btnProbe.Visible = wifi;
            if (btnConnect != null) btnConnect.Visible = wifi;
            Invalidate();
        }

        public void SaveSettings()
        {
            try
            {
                Config.Set("general", "mode", mode);
                Config.Set("general", "scrcpy_dir", PhoneOps.ScrcpyDir);
                Config.Set("general", "address", addressBox != null ? addressBox.Text.Trim() : initAddress);
                Config.Set("general", "turn_screen_off", chipScreenOff != null && chipScreenOff.Checked ? "1" : "0");
                Config.Set("general", "stay_awake", chipAwake != null && chipAwake.Checked ? "1" : "0");
                Config.Set("general", "always_on_top", chipTop != null && chipTop.Checked ? "1" : "0");
                Config.Set("general", "no_control", chipReadOnly != null && chipReadOnly.Checked ? "1" : "0");
                Config.Set("general", "keyboard_uhid", chipKeyboard != null && chipKeyboard.Checked ? "1" : "0");
                Config.Set("general", "quality", segQuality != null ? segQuality.SelectedIndex.ToString() : "1");
                Config.Set("theme", "preset", Theme.PresetKey);
                Config.Set("theme", "accent1", Theme.ToHex(Theme.Accent1));
                Config.Set("theme", "accent2", Theme.ToHex(Theme.Accent2));
                Config.Set("theme", "bg1", Theme.ToHex(Theme.Bg1));
                Config.Set("theme", "bg2", Theme.ToHex(Theme.Bg2));
                Config.Set("theme", "panel", Theme.ToHex(Theme.Panel));
                Config.Set("theme", "panel_hover", Theme.ToHex(Theme.PanelHover));
                Config.Set("theme", "border", Theme.ToHex(Theme.Border));
                Config.Set("theme", "text", Theme.ToHex(Theme.Text));
                Config.Set("theme", "subtext", Theme.ToHex(Theme.SubText));
                Config.Set("theme", "field", Theme.ToHex(Theme.Field));
                Config.Set("theme", "track", Theme.ToHex(Theme.Track));
                Config.Set("theme", "background_image", Theme.BackgroundImagePath);
                Config.Set("theme", "background_dim", Theme.BackgroundDim.ToString());
                Config.Set("theme", "surface_opacity", Theme.SurfaceOpacity.ToString());
                Config.ClearSection("parts");
                Config.Save();
            }
            catch { }
        }

        void CycleTheme()
        {
            int idx = 0;
            for (int i = 0; i < Theme.Presets.Length; i++)
                if (Theme.Presets[i].Key == Theme.PresetKey) { idx = i; break; }
            ThemePreset next = Theme.Presets[(idx + 1) % Theme.Presets.Length];
            Theme.ApplyPreset(next.Key);
            ApplyTheme();
            SaveSettings();
            footerOverride = "已切换主题：" + Theme.PresetName;
            if (toastTimer == null)
            {
                toastTimer = new Timer();
                toastTimer.Interval = 2200;
                toastTimer.Tick += delegate
                {
                    toastTimer.Stop();
                    footerOverride = null;
                    InvalidateFooter();
                };
            }
            toastTimer.Stop();
            toastTimer.Start();
            InvalidateFooter();
        }

        void ApplyTheme()
        {
            BackColor = Theme.C("window.bg2");
            if (addressBox != null)
            {
                addressBox.BackColor = Theme.C("field.bg");
                addressBox.ForeColor = Theme.C("field.text");
            }
            foreach (Control c in Controls) c.Invalidate();
            Invalidate(true);
        }

        public void PreviewTheme()
        {
            ApplyTheme();
        }

        public void OpenThemeEditor()
        {
            ThemeEditorForm dlg = new ThemeEditorForm(this);
            dlg.ShowDialog(this);
            if (IsDisposed) return;
            ApplyTheme();
            SaveSettings();
        }

        public void OpenFileTransfer()
        {
            FileTransferForm dlg = new FileTransferForm(this);
            dlg.ShowDialog(this);
            if (IsDisposed) return;
            ApplyTheme();
        }

        public string GetPreferredSerial()
        {
            try
            {
                if (mode == "usb")
                {
                    string usb = PhoneOps.FindUsbSerial();
                    if (!string.IsNullOrEmpty(usb)) return usb;
                }
                string addr = PhoneOps.NormalizeAddress(addressBox != null ? addressBox.Text : "");
                if (addr.Length > 0 && PhoneOps.IsDevice(addr)) return addr;
                string first = PhoneOps.FirstDeviceSerial();
                return first ?? "";
            }
            catch { return ""; }
        }

        void InvalidateFooter()
        {
            if (!IsHandleCreated) return;
            Invalidate(new Rectangle(0, Ui.S(566), W, Ui.S(38)));
        }

        void SetStatus(string text, string colorKey)
        {
            statusText = text;
            statusToken = colorKey;
            if (IsHandleCreated && !IsDisposed)
                Invalidate(new Rectangle(Ui.S(18), Ui.S(200), W - Ui.S(36), Ui.S(30)));
        }

        void SetBusy(bool b)
        {
            busy = b;
            if (btnProbe != null) btnProbe.Enabled = !b;
            if (btnConnect != null) btnConnect.Enabled = !b;
            if (btnLaunch != null) btnLaunch.Enabled = !b;
            if (btnProbe != null) btnProbe.Invalidate();
            if (btnConnect != null) btnConnect.Invalidate();
            if (btnLaunch != null) btnLaunch.Invalidate();
        }

        bool MirrorAlive()
        {
            try { return mirrorProc != null && !mirrorProc.HasExited; }
            catch { return false; }
        }

        // ---------------- ADB / scrcpy logic ----------------

        async void OnShownAsync(object sender, EventArgs e)
        {
            if (addressBox != null) addressBox.Select(addressBox.Text.Length, 0);
            await RefreshStatusAsync();
            if (IsDisposed) return;
            if (mode == "wifi" && !busy)
            {
                string addr = PhoneOps.NormalizeAddress(addressBox.Text);
                if (addr.Length > 0)
                {
                    bool ready = await Task.Run(() => PhoneOps.IsDevice(addr));
                    if (!ready && !IsDisposed && !busy) await ConnectWifiAsync(false);
                }
            }
        }

        async Task RefreshStatusAsync()
        {
            int gen = ++statusGen;
            SetStatus("正在检查连接…", "status.neutral");
            List<AdbDevice> devs;
            try { devs = await Task.Run(() => PhoneOps.Devices()); }
            catch { devs = new List<AdbDevice>(); }
            if (gen != statusGen || IsDisposed) return;
            if (mode == "wifi")
            {
                string addr = PhoneOps.NormalizeAddress(addressBox.Text);
                AdbDevice match = null;
                foreach (AdbDevice d in devs)
                    if (d.Serial == addr && d.State == "device") match = d;
                if (match == null)
                {
                    string host = PhoneOps.ExtractHost(addr);
                    if (host != null)
                    {
                        foreach (AdbDevice d in devs)
                        {
                            if (d.State == "device" && d.IsWireless && PhoneOps.ExtractHost(d.Serial) == host)
                            {
                                addressBox.Text = d.Serial;
                                SaveSettings();
                                match = d;
                                break;
                            }
                        }
                    }
                }
                if (match != null)
                {
                    if (MirrorAlive()) SetStatus("投屏运行中 · " + match.Serial, "status.success");
                    else SetStatus("已连接 · " + match.Serial, "status.success");
                    return;
                }
                AdbDevice off = null;
                foreach (AdbDevice d in devs) if (d.Serial == addr) off = d;
                if (off != null && off.State == "offline")
                    SetStatus("设备离线 · 端口可能已变，点「探测」或填入新端口", "status.warn");
                else
                    SetStatus("未连接 · 填入手机上「无线调试」里的地址后点「连接」", "status.neutral");
            }
            else
            {
                AdbDevice usb = null;
                foreach (AdbDevice d in devs)
                    if (d.State == "device" && !d.IsWireless) { usb = d; break; }
                if (usb != null)
                {
                    if (MirrorAlive()) SetStatus("投屏运行中 · " + usb.Serial, "status.success");
                    else SetStatus("已通过 USB 连接 · " + usb.Serial, "status.success");
                }
                else SetStatus("未检测到 USB 设备 · 插好数据线并允许 USB 调试", "status.error");
            }
        }

        async Task<bool> ConnectWifiAsync(bool interactive = true)
        {
            if (busy) return false;
            string addr = PhoneOps.NormalizeAddress(addressBox.Text);
            string host = PhoneOps.ExtractHost(addr);
            string portStr = PhoneOps.ExtractPort(addr);
            int port;
            if (host == null || portStr.Length == 0 || !int.TryParse(portStr, out port) || port < 1 || port > 65535)
            {
                SetStatus("地址格式应为 IP:端口，例如 172.30.135.92:36459", "status.error");
                return false;
            }
            addressBox.Text = addr;
            SetBusy(true);
            SetStatus("正在连接 " + addr + " …", "status.info");
            bool ok = false;
            string reason = "";
            try
            {
                AdbResult r = await Task.Run(() => PhoneOps.Connect(addr, 2500, 5000));
                ok = r.Ok;
                if (!ok) reason = "端口可能已失效";
            }
            catch (Exception ex) { reason = ex.Message; }
            if (IsDisposed) return false;
            if (ok)
            {
                SetBusy(false);
                SetStatus("已连接 · " + addr, "status.success");
                SaveSettings();
                return true;
            }
            SetStatus("连接失败，正在自检电脑/手机网络…", "status.info");
            NetworkDiagnosis diag = null;
            try { diag = await Task.Run(() => PhoneOps.DiagnoseWifiNetwork(addr)); }
            catch { }
            if (IsDisposed) return false;
            SetBusy(false);
            if (diag != null && !string.IsNullOrEmpty(diag.ShortHint))
            {
                SetStatus(diag.ShortHint, diag.Kind == "network_ok" ? "status.warn" : "status.error");
                if (interactive) ShowNetworkDiag(diag);
            }
            else
            {
                SetStatus("连接失败：" + reason + "，点「探测」自动找新端口", "status.error");
            }
            return false;
        }

        async Task ProbeAsync()
        {
            if (busy) return;
            string addr = PhoneOps.NormalizeAddress(addressBox.Text);
            string host = PhoneOps.ExtractHost(addr);
            if (host == null)
            {
                SetStatus("请先在地址框填对 IP（例如 172.30.135.92:36459）再点探测", "status.error");
                return;
            }
            SetBusy(true);
            statusGen++;
            SetStatus("正在探测 " + host + " 的端口（约 5–20 秒）…", "status.info");
            DiscoverResult dr = null;
            string err = null;
            try { dr = await PhoneOps.DiscoverAsync(host, 30000, 61000); }
            catch (Exception ex) { err = ex.Message; }
            if (IsDisposed) return;
            if (dr != null && dr.Ok)
            {
                SetBusy(false);
                addressBox.Text = dr.Serial;
                SaveSettings();
                SetStatus("已找到并连接 · " + dr.Serial, "status.success");
            }
            else
            {
                SetStatus("没探到端口，正在自检电脑/手机网络…", "status.info");
                NetworkDiagnosis diag = null;
                try { diag = await Task.Run(() => PhoneOps.DiagnoseWifiNetwork(addr)); }
                catch { }
                if (IsDisposed) return;
                SetBusy(false);
                if (diag != null && !string.IsNullOrEmpty(diag.ShortHint))
                {
                    SetStatus(diag.ShortHint, diag.Kind == "network_ok" ? "status.warn" : "status.error");
                    ShowNetworkDiag(diag);
                }
                else
                {
                    SetStatus("没探到端口 · 请确认手机「无线调试」已开且与电脑同一 Wi-Fi", "status.error");
                }
            }
        }

        public void ShowNetworkDiag(NetworkDiagnosis diag)
        {
            if (diag == null || IsDisposed) return;
            try
            {
                NetworkDiagForm dlg = new NetworkDiagForm(this, diag);
                dlg.ShowDialog(this);
                if (IsDisposed) return;
                ApplyTheme();
            }
            catch { }
        }

        static string QuoteArg(string a)
        {
            if (a == null) return "\"\"";
            if (a.Length == 0 || a.IndexOf(' ') >= 0 || a.IndexOf('"') >= 0)
                return "\"" + a.Replace("\"", "\\\"") + "\"";
            return a;
        }

        static string QualityArgs(int q)
        {
            switch (q)
            {
                case 0: return "--max-size=720 --max-fps=30 --video-bit-rate=2M ";
                case 1: return "--max-size=1080 --max-fps=60 --video-bit-rate=8M ";
                case 2: return "--max-size=1600 --max-fps=60 --video-bit-rate=12M ";
                default: return "--video-bit-rate=20M ";
            }
        }

        string BuildScrcpyArgs(string serial)
        {
            StringBuilder sb = new StringBuilder();
            if (mode == "usb") sb.Append("-d ");
            else sb.Append("-s ").Append(QuoteArg(serial)).Append(' ');
            sb.Append("--no-audio ");
            if (chipScreenOff.Checked) sb.Append("--turn-screen-off ");
            if (chipAwake.Checked) sb.Append("--stay-awake ");
            if (chipTop.Checked) sb.Append("--always-on-top ");
            if (chipReadOnly.Checked) sb.Append("--no-control ");
            if (chipKeyboard.Checked) sb.Append("--keyboard=uhid ");
            sb.Append(QualityArgs(segQuality.SelectedIndex));
            sb.Append("--window-title ").Append(QuoteArg("安卓手机投屏"));
            return sb.ToString();
        }

        string MapScrcpyError(string err)
        {
            if (string.IsNullOrEmpty(err)) return "投屏启动失败，请检查手机连接";
            string e = err;
            if (e.IndexOf("Could not find any ADB device", StringComparison.OrdinalIgnoreCase) >= 0)
                return "找不到 ADB 设备 · 无线端口可能变了，点「探测」更新";
            if (e.IndexOf("state=offline", StringComparison.OrdinalIgnoreCase) >= 0 ||
                e.IndexOf("Device could not be connected", StringComparison.OrdinalIgnoreCase) >= 0)
                return "设备离线 · 无线调试端口可能变了，请更新地址后重试";
            if (e.IndexOf("Connection refused", StringComparison.OrdinalIgnoreCase) >= 0)
                return "连接被拒绝 · 无线调试端口可能已变化";
            foreach (string raw in e.Replace("\r", "").Split('\n'))
            {
                string line = raw.Trim();
                if (line.StartsWith("ERROR:", StringComparison.OrdinalIgnoreCase))
                {
                    string s = line.Substring(6).Trim();
                    if (s.Length > 70) s = s.Substring(0, 70) + "…";
                    return "scrcpy 启动失败：" + s;
                }
            }
            return "投屏启动失败，请检查手机连接和设置";
        }

        void TryAdoptExisting()
        {
            try
            {
                if (!File.Exists(pidPath)) return;
                string txt = File.ReadAllText(pidPath).Trim();
                int pid;
                if (!int.TryParse(txt, out pid)) { File.Delete(pidPath); return; }
                Process p = null;
                try { p = Process.GetProcessById(pid); }
                catch { File.Delete(pidPath); return; }
                if (p == null || p.HasExited || !string.Equals(p.ProcessName, "scrcpy", StringComparison.OrdinalIgnoreCase))
                {
                    try { File.Delete(pidPath); } catch { }
                    return;
                }
                mirrorProc = p;
                btnLaunch.Running = true;
                btnLaunch.Invalidate();
                currentErr = null;
                p.EnableRaisingEvents = true;
                p.Exited += delegate (object s, EventArgs e)
                {
                    try { BeginInvoke(new Action<Process>(OnMirrorExited), p); } catch { }
                };
            }
            catch { }
        }

        async Task LaunchClickedAsync()
        {
            if (launching) return;
            if (mirrorProc != null && !mirrorProc.HasExited)
            {
                await StopMirrorAsync();
                return;
            }
            launching = true;
            SetBusy(true);
            try
            {
                string serial = null;
                if (mode == "wifi")
                {
                    string addr = PhoneOps.NormalizeAddress(addressBox.Text);
                    if (addr.Length == 0 || PhoneOps.ExtractHost(addr) == null)
                    {
                        SetStatus("请先填好无线调试地址，再开始投屏", "status.error");
                        return;
                    }
                    bool ready = await Task.Run(() => PhoneOps.IsDevice(addr));
                    if (!ready)
                    {
                        SetBusy(false);
                        bool ok = await ConnectWifiAsync();
                        if (!ok) return;
                        SetBusy(true);
                    }
                    serial = addr;
                }
                else
                {
                    serial = await Task.Run(() => PhoneOps.FindUsbSerial());
                    if (serial == null)
                    {
                        SetStatus("未检测到 USB 设备 · 请插好数据线并允许 USB 调试", "status.error");
                        return;
                    }
                }
                await StartMirrorAsync(serial);
            }
            catch (Exception ex)
            {
                SetStatus("启动失败：" + ex.Message, "status.error");
            }
            finally
            {
                launching = false;
                if (!IsDisposed) SetBusy(false);
            }
        }

        async Task StartMirrorAsync(string serial)
        {
            StringBuilder errBuf = new StringBuilder();
            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = PhoneOps.ScrcpyExe;
            psi.Arguments = BuildScrcpyArgs(serial);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardError = true;
            psi.RedirectStandardOutput = true;
            psi.WorkingDirectory = PhoneOps.ScrcpyDir;
            Process p = new Process();
            p.StartInfo = psi;
            p.ErrorDataReceived += delegate (object s, DataReceivedEventArgs e)
            {
                if (e.Data != null) { lock (errBuf) { if (errBuf.Length < 8000) errBuf.AppendLine(e.Data); } }
            };
            p.OutputDataReceived += delegate (object s, DataReceivedEventArgs e)
            {
                if (e.Data != null) { lock (errBuf) { if (errBuf.Length < 8000) errBuf.AppendLine(e.Data); } }
            };
            try { p.Start(); }
            catch (Exception ex) { SetStatus("无法启动 scrcpy：" + ex.Message, "status.error"); return; }
            p.BeginErrorReadLine();
            p.BeginOutputReadLine();
            mirrorProc = p;
            currentErr = errBuf;
            stopping = false;
            try { File.WriteAllText(pidPath, p.Id.ToString()); } catch { }
            SetStatus("正在启动投屏窗口…", "status.info");
            await Task.Delay(1300);
            if (IsDisposed) return;
            if (p.HasExited)
            {
                string err = errBuf.ToString();
                mirrorProc = null;
                currentErr = null;
                try { if (File.Exists(pidPath)) File.Delete(pidPath); } catch { }
                btnLaunch.Running = false;
                btnLaunch.Invalidate();
                SetStatus(MapScrcpyError(err), "status.error");
                return;
            }
            btnLaunch.Running = true;
            btnLaunch.Invalidate();
            p.EnableRaisingEvents = true;
            p.Exited += delegate (object s, EventArgs e)
            {
                try { BeginInvoke(new Action<Process>(OnMirrorExited), p); } catch { }
            };
            SetStatus("投屏运行中 · " + serial, "status.success");
            SaveSettings();
        }

        async Task StopMirrorAsync()
        {
            Process p = mirrorProc;
            if (p == null) { btnLaunch.Running = false; btnLaunch.Invalidate(); return; }
            stopping = true;
            SetStatus("正在停止投屏…", "status.info");
            await Task.Run(delegate
            {
                try
                {
                    if (!p.HasExited)
                    {
                        bool sent = p.CloseMainWindow();
                        if (!sent || !p.WaitForExit(1500))
                        {
                            try { p.Kill(); } catch { }
                            try { p.WaitForExit(2000); } catch { }
                        }
                    }
                }
                catch { try { p.Kill(); } catch { } }
            });
            if (!IsDisposed) OnMirrorExited(p);
        }

        void OnMirrorExited(Process p)
        {
            if (IsDisposed) return;
            if (p != null && mirrorProc != p) return;
            string err = currentErr != null ? currentErr.ToString() : "";
            mirrorProc = null;
            currentErr = null;
            try { if (File.Exists(pidPath)) File.Delete(pidPath); } catch { }
            btnLaunch.Running = false;
            btnLaunch.Invalidate();
            if (stopping)
            {
                stopping = false;
                SetStatus("已停止投屏", "status.neutral");
                return;
            }
            if (!string.IsNullOrEmpty(err) && err.IndexOf("ERROR:", StringComparison.OrdinalIgnoreCase) >= 0)
                SetStatus(MapScrcpyError(err), "status.error");
            else
                SetStatus("投屏已结束 · 点「开始投屏」可再次启动", "status.neutral");
        }

        // ---------------- painting ----------------

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Theme.BackgroundBitmap != null)
            {
                Image img = Theme.BackgroundBitmap;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                float scale = Math.Max((float)W / img.Width, (float)H / img.Height);
                float sw = W / scale, sh = H / scale;
                float sx = (img.Width - sw) / 2f, sy = (img.Height - sh) / 2f;
                g.DrawImage(img, new RectangleF(0, 0, W, H), new RectangleF(sx, sy, sw, sh), GraphicsUnit.Pixel);
                int dimAlpha = (int)Math.Round(255.0 * Theme.BackgroundDim / 100.0);
                if (dimAlpha > 0)
                {
                    using (SolidBrush veil = new SolidBrush(Color.FromArgb(dimAlpha, 0, 0, 0)))
                        g.FillRectangle(veil, ClientRectangle);
                }
            }
            else
            {
                using (LinearGradientBrush bg = new LinearGradientBrush(new Rectangle(0, 0, W, H), Theme.C("window.bg1"), Theme.C("window.bg2"), 90f))
                    g.FillRectangle(bg, ClientRectangle);
                Draw.Glow(g, new Point(W - Ui.S(20), Ui.S(24)), Ui.S(230), Theme.C("logo.2"), 52);
                Draw.Glow(g, new Point(Ui.S(20), H - Ui.S(10)), Ui.S(200), Theme.C("logo.1"), 30);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            PaintKit.Prep(g);

            // header logo
            RectangleF gr = new RectangleF(Ui.S(24), Ui.S(22), Ui.S(36), Ui.S(36));
            Draw.Glow(g, new Point((int)(gr.X + gr.Width / 2), (int)(gr.Y + gr.Height / 2)), Ui.S(36), Theme.C("logo.1"), 70);
            Draw.FillRoundGradient(g, gr, Ui.S(11), Theme.C("logo.1"), Theme.C("logo.2"), 35f);
            // phone glyph in the logo tile
            float pw = Ui.S(13), ph = Ui.S(22);
            RectangleF phone = new RectangleF(gr.X + (gr.Width - pw) / 2f, gr.Y + (gr.Height - ph) / 2f, pw, ph);
            using (Pen wp = new Pen(Theme.C("logo.mark"), Ui.S(1.9f)))
            {
                wp.LineJoin = LineJoin.Round;
                using (GraphicsPath pp = Draw.RoundRect(phone, Ui.S(3.5f)))
                    g.DrawPath(wp, pp);
            }
            float cx = gr.X + gr.Width / 2f, cy = gr.Y + gr.Height / 2f;
            float phoneDot = Ui.S(2.6f);
            using (SolidBrush wb = new SolidBrush(Theme.C("logo.mark")))
                g.FillEllipse(wb, cx - phoneDot / 2f, gr.Y + gr.Height - Ui.S(8.2f), phoneDot, phoneDot);

            PaintKit.Text(g, "安卓手机投屏", Fonts.Title, Theme.C("title.text"),
                new RectangleF(Ui.S(72), Ui.S(16), Ui.S(238), Ui.S(26)), StringAlignment.Near, StringAlignment.Center);
            PaintKit.Text(g, "scrcpy 5.1 · " + Theme.PresetName + "主题", Fonts.Sub, Theme.C("subtitle.text"),
                new RectangleF(Ui.S(73), Ui.S(42), Ui.S(230), Ui.S(16)), StringAlignment.Near, StringAlignment.Center);

            // section: connection
            Color sectionColor = Theme.C("section.text");
            PaintKit.Text(g, "连接方式", Fonts.Section, sectionColor,
                new RectangleF(Ui.S(25), Ui.S(74), Ui.S(200), Ui.S(16)), StringAlignment.Near, StringAlignment.Center);
            bool wifi = mode == "wifi";
            if (wifi)
            {
                PaintKit.Text(g, "无线调试地址（手机上「无线调试」页面的 IP:端口）", Fonts.Small, Theme.C("caption.text"),
                    new RectangleF(Ui.S(26), Ui.S(135), Ui.S(390), Ui.S(16)), StringAlignment.Near, StringAlignment.Center);
                RectangleF fr = new RectangleF(Ui.S(24), Ui.S(154), Ui.S(244), Ui.S(42));
                Draw.FillRound(g, fr, Ui.S(11), Theme.C("field.bg"));
                bool focused = addressBox != null && addressBox.Focused;
                Draw.StrokeRound(g, new RectangleF(fr.X + 0.5f, fr.Y + 0.5f, fr.Width - 1, fr.Height - 1), Ui.S(11),
                    focused ? Theme.C("field.focus_border") : Theme.C("field.border"), focused ? Ui.S(1.4f) : 1f);
                if (addressBox != null && addressBox.Text.Length == 0 && !focused)
                    PaintKit.Text(g, "IP:端口", Fonts.Mono, Theme.C("field.placeholder"),
                        new RectangleF(Ui.S(38), Ui.S(154), Ui.S(210), Ui.S(42)), StringAlignment.Near, StringAlignment.Center);
            }
            else
            {
                PaintKit.Text(g, "USB 直连", Fonts.Small, Theme.C("caption.text"),
                    new RectangleF(Ui.S(26), Ui.S(135), Ui.S(390), Ui.S(16)), StringAlignment.Near, StringAlignment.Center);
                RectangleF fr = new RectangleF(Ui.S(24), Ui.S(154), Ui.S(392), Ui.S(42));
                Draw.FillRound(g, fr, Ui.S(11), Theme.C("field.bg"));
                Draw.StrokeRound(g, new RectangleF(fr.X + 0.5f, fr.Y + 0.5f, fr.Width - 1, fr.Height - 1), Ui.S(11), Theme.C("field.border"), 1f);
                PaintKit.Text(g, "已切换为 USB 直连 · 将自动使用数据线连接的设备", Fonts.Chip, Draw.Blend(Theme.C("title.text"), Theme.C("caption.text"), 0.25f),
                    new RectangleF(Ui.S(38), Ui.S(154), Ui.S(366), Ui.S(42)), StringAlignment.Near, StringAlignment.Center);
            }

            // status row
            float sx = Ui.S(29), sy = Ui.S(213);
            Color sc = StatusColor;
            using (SolidBrush halo = new SolidBrush(Draw.Alpha(sc, 48)))
                g.FillEllipse(halo, sx - Ui.S(6.2f), sy - Ui.S(6.2f), Ui.S(12.4f), Ui.S(12.4f));
            using (SolidBrush dot = new SolidBrush(sc))
                g.FillEllipse(dot, sx - Ui.S(3.2f), sy - Ui.S(3.2f), Ui.S(6.4f), Ui.S(6.4f));
            PaintKit.Text(g, statusText, Fonts.Status, Draw.Blend(sc, Theme.C("title.text"), 0.28f),
                new RectangleF(Ui.S(41), Ui.S(201), Ui.S(376), Ui.S(24)), StringAlignment.Near, StringAlignment.Center);

            // divider
            using (Pen pen = new Pen(Draw.Alpha(Theme.C("window.border"), 170), 1f))
                g.DrawLine(pen, Ui.S(24), Ui.S(235), W - Ui.S(24), Ui.S(235));

            // section: options
            PaintKit.Text(g, "投屏选项", Fonts.Section, sectionColor,
                new RectangleF(Ui.S(25), Ui.S(243), Ui.S(200), Ui.S(16)), StringAlignment.Near, StringAlignment.Center);
            PaintKit.Text(g, "画质", Fonts.Section, sectionColor,
                new RectangleF(Ui.S(25), Ui.S(413), Ui.S(100), Ui.S(16)), StringAlignment.Near, StringAlignment.Center);

            // quality hint
            string[] qHints = new string[] {
                "流畅 · 720p / 30fps / 2 Mbps",
                "均衡 · 1080p / 60fps / 8 Mbps",
                "高清 · 1600p / 60fps / 12 Mbps",
                "原画 · 原生分辨率 / 20 Mbps"
            };
            int qi = segQuality != null ? segQuality.SelectedIndex : 1;
            if (qi < 0 || qi >= qHints.Length) qi = 1;
            PaintKit.Text(g, qHints[qi], Fonts.Small, Theme.C("hint.text"),
                new RectangleF(Ui.S(26), Ui.S(476), Ui.S(392), Ui.S(16)), StringAlignment.Near, StringAlignment.Center);

            // footer
            string ft = footerOverride != null ? footerOverride : footerNote;
            Color fc = footerOverride != null ? Theme.C("footer.toast") : Theme.C("footer.text");
            PaintKit.Text(g, ft, Fonts.Footer, fc,
                new RectangleF(0, Ui.S(571), W, Ui.S(18)), StringAlignment.Center, StringAlignment.Center);

            // outer border
            using (Pen pen = new Pen(Theme.C("window.border"), 1f))
            using (GraphicsPath bp = Draw.RoundRect(new RectangleF(0.5f, 0.5f, W - 1, H - 1), Ui.S(20)))
                g.DrawPath(pen, bp);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && e.Y <= Ui.S(74) && e.X < W - Ui.S(132))
            {
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
            }
            base.OnMouseDown(e);
        }
    }
}
