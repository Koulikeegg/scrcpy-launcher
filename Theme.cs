using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;

namespace ScrcpyLauncher
{
    public static class Ui
    {
        public static float Dpi = 96f;
        public static float Scale = 1f;
        public static int S(float v) { return (int)Math.Round(v * Scale); }
    }

    public class ThemePreset
    {
        public string Key;
        public string Name;
        public string Accent1, Accent2, Bg1, Bg2, Panel, PanelHover, Border, Text, SubText, Field, Track;
    }

    public class PartDef
    {
        public string Key;
        public string Group;
        public string Label;
    }

    public class ThemeSnapshot
    {
        public string PresetKey, PresetName;
        public Color Accent1, Accent2, Bg1, Bg2, Panel, PanelHover, Border, Text, SubText, Field, Track, Success, Danger, Warn;
        public Dictionary<string, Color> Values;
        public List<string> Overrides;
        public string BackgroundImagePath;
        public int BackgroundDim, SurfaceOpacity;
    }

    public static class Theme
    {
        public static readonly ThemePreset[] Presets = new ThemePreset[]
        {
            new ThemePreset {
                Key = "midnight", Name = "蓝夜",
                Accent1 = "#5B8CFF", Accent2 = "#8B5CF6",
                Bg1 = "#111629", Bg2 = "#080B14",
                Panel = "#171E31", PanelHover = "#1F2942",
                Border = "#2A3552", Text = "#F3F6FF", SubText = "#8E9BB8",
                Field = "#0E1322", Track = "#2A3350"
            },
            new ThemePreset {
                Key = "aurora", Name = "极光青",
                Accent1 = "#22D3EE", Accent2 = "#10B981",
                Bg1 = "#0A1A20", Bg2 = "#040D12",
                Panel = "#10232B", PanelHover = "#16303A",
                Border = "#1F3C47", Text = "#ECFEFF", SubText = "#84AEB8",
                Field = "#0A171C", Track = "#1B3742"
            },
            new ThemePreset {
                Key = "sunset", Name = "落日橙",
                Accent1 = "#FF9F5A", Accent2 = "#FF5C7A",
                Bg1 = "#22130F", Bg2 = "#0D0706",
                Panel = "#2A1A16", PanelHover = "#35221C",
                Border = "#4A3028", Text = "#FFF6F0", SubText = "#C4A69C",
                Field = "#1A0F0C", Track = "#3D2A24"
            },
            new ThemePreset {
                Key = "sakura", Name = "绯樱粉",
                Accent1 = "#FF7EB6", Accent2 = "#C084FC",
                Bg1 = "#1F1321", Bg2 = "#0D0711",
                Panel = "#2A1A2E", PanelHover = "#35213A",
                Border = "#4A2E52", Text = "#FFF1FA", SubText = "#C3A3C2",
                Field = "#180E1B", Track = "#3B2540"
            }
        };

        public static string PresetKey = "midnight";
        public static string PresetName = "蓝夜";
        public static Color Accent1, Accent2, Bg1, Bg2, Panel, PanelHover, Border, Text, SubText, Field, Track;
        public static Color Success = Color.FromArgb(52, 211, 153);
        public static Color Danger = Color.FromArgb(248, 113, 113);
        public static Color Warn = Color.FromArgb(251, 191, 36);

        // background image + surface opacity
        public static string BackgroundImagePath = "";
        public static int BackgroundDim = 45;      // 0..80 percent dark veil over picture
        public static int SurfaceOpacity = 76;     // 20..100 percent when a background picture is active
        public static Image BackgroundBitmap = null;

        public static readonly List<PartDef> PartDefs = BuildPartDefs();
        static Dictionary<string, Color> defaults = new Dictionary<string, Color>();
        static Dictionary<string, Color> values = new Dictionary<string, Color>();
        static HashSet<string> overrides = new HashSet<string>();

        static void AddDef(List<PartDef> list, string group, string key, string label)
        {
            PartDef d = new PartDef();
            d.Group = group; d.Key = key; d.Label = label;
            list.Add(d);
        }

        static List<PartDef> BuildPartDefs()
        {
            List<PartDef> l = new List<PartDef>();
            string g = "窗口与顶部";
            AddDef(l, g, "window.bg1", "窗口背景 渐变起");
            AddDef(l, g, "window.bg2", "窗口背景 渐变止");
            AddDef(l, g, "window.border", "窗口外边框");
            AddDef(l, g, "logo.1", "Logo 渐变起");
            AddDef(l, g, "logo.2", "Logo 渐变止");
            AddDef(l, g, "logo.mark", "Logo 图标");
            AddDef(l, g, "title.text", "标题文字");
            AddDef(l, g, "subtitle.text", "副标题 / 主题名");
            AddDef(l, g, "caption.text", "小标题 / 说明文字");
            AddDef(l, g, "section.text", "分区标题");
            AddDef(l, g, "hint.text", "画质提示文字");
            AddDef(l, g, "footer.text", "页脚文字");
            AddDef(l, g, "footer.toast", "主题切换提示");
            g = "顶部图标";
            AddDef(l, g, "icon.color", "图标默认色");
            AddDef(l, g, "icon.hover_bg", "图标悬停底色");
            AddDef(l, g, "close.hover_bg", "关闭按钮悬停底色");
            AddDef(l, g, "close.hover_icon", "关闭按钮悬停图标");
            g = "连接方式分段条";
            AddDef(l, g, "seg.bg", "底色");
            AddDef(l, g, "seg.border", "边框");
            AddDef(l, g, "seg.sel1", "选中渐变起");
            AddDef(l, g, "seg.sel2", "选中渐变止");
            AddDef(l, g, "seg.sel_text", "选中文字");
            AddDef(l, g, "seg.text", "未选中文字");
            g = "地址输入框";
            AddDef(l, g, "field.bg", "输入框底色");
            AddDef(l, g, "field.border", "输入框边框");
            AddDef(l, g, "field.focus_border", "聚焦边框");
            AddDef(l, g, "field.text", "输入文字");
            AddDef(l, g, "field.placeholder", "占位文字");
            g = "按钮";
            AddDef(l, g, "btn.primary.1", "连接按钮渐变起");
            AddDef(l, g, "btn.primary.2", "连接按钮渐变止");
            AddDef(l, g, "btn.primary.text", "连接按钮文字");
            AddDef(l, g, "btn.ghost.bg", "探测按钮底色");
            AddDef(l, g, "btn.ghost.border", "探测按钮边框");
            AddDef(l, g, "btn.ghost.text", "探测按钮文字");
            AddDef(l, g, "launch.1", "开始投屏渐变起");
            AddDef(l, g, "launch.2", "开始投屏渐变止");
            AddDef(l, g, "launch.text", "开始投屏文字");
            AddDef(l, g, "stop.1", "停止投屏渐变起");
            AddDef(l, g, "stop.2", "停止投屏渐变止");
            AddDef(l, g, "stop.text", "停止投屏文字");
            g = "投屏选项与开关";
            AddDef(l, g, "chip.bg", "芯片底色");
            AddDef(l, g, "chip.on_bg", "选中底色");
            AddDef(l, g, "chip.border", "芯片边框");
            AddDef(l, g, "chip.on_border", "选中边框");
            AddDef(l, g, "chip.text", "芯片文字");
            AddDef(l, g, "chip.on_text", "选中文字");
            AddDef(l, g, "switch.on", "开关打开色");
            AddDef(l, g, "switch.off", "开关关闭轨道");
            AddDef(l, g, "switch.knob", "开关圆点");
            g = "画质条";
            AddDef(l, g, "quality.bg", "底色");
            AddDef(l, g, "quality.border", "边框");
            AddDef(l, g, "quality.sel1", "选中渐变起");
            AddDef(l, g, "quality.sel2", "选中渐变止");
            AddDef(l, g, "quality.sel_text", "选中文字");
            AddDef(l, g, "quality.text", "未选中文字");
            g = "状态栏";
            AddDef(l, g, "status.neutral", "普通");
            AddDef(l, g, "status.info", "进行中 / 强调");
            AddDef(l, g, "status.success", "成功");
            AddDef(l, g, "status.warn", "警告");
            AddDef(l, g, "status.error", "错误");
            return l;
        }

        static void D(string key, Color c) { defaults[key] = c; }

        public static ThemePreset Find(string key)
        {
            foreach (ThemePreset p in Presets) if (p.Key == key) return p;
            return Presets[0];
        }

        public static void ApplyPreset(string key)
        {
            ThemePreset p = Find(key);
            PresetKey = p.Key;
            PresetName = p.Name;
            Accent1 = Hex(p.Accent1, Color.FromArgb(91, 140, 255));
            Accent2 = Hex(p.Accent2, Color.FromArgb(139, 92, 246));
            Bg1 = Hex(p.Bg1, Color.FromArgb(17, 22, 41));
            Bg2 = Hex(p.Bg2, Color.FromArgb(8, 11, 20));
            Panel = Hex(p.Panel, Color.FromArgb(23, 30, 49));
            PanelHover = Hex(p.PanelHover, Color.FromArgb(31, 41, 66));
            Border = Hex(p.Border, Color.FromArgb(42, 53, 82));
            Text = Hex(p.Text, Color.FromArgb(243, 246, 255));
            SubText = Hex(p.SubText, Color.FromArgb(142, 155, 184));
            Field = Hex(p.Field, Color.FromArgb(14, 19, 34));
            Track = Hex(p.Track, Color.FromArgb(42, 51, 80));
            RebuildDefaults();
            ClearOverrides();
        }

        public static void RebuildDefaults()
        {
            defaults.Clear();
            D("window.bg1", Bg1);
            D("window.bg2", Bg2);
            D("window.border", Draw.Blend(Border, Bg2, 0.45f));
            D("logo.1", Accent1);
            D("logo.2", Accent2);
            D("logo.mark", Color.White);
            D("title.text", Text);
            D("subtitle.text", SubText);
            D("caption.text", SubText);
            D("section.text", Draw.Blend(SubText, Text, 0.25f));
            D("hint.text", Draw.Blend(SubText, Text, 0.12f));
            D("footer.text", SubText);
            D("footer.toast", Accent1);
            D("icon.color", SubText);
            D("icon.hover_bg", Draw.Blend(Bg1, Text, 0.12f));
            D("close.hover_bg", Color.FromArgb(232, 72, 77));
            D("close.hover_icon", Color.White);
            D("seg.bg", Field);
            D("seg.border", Border);
            D("seg.sel1", Accent1);
            D("seg.sel2", Accent2);
            D("seg.sel_text", Color.White);
            D("seg.text", SubText);
            D("seg.hover_text", Text);
            D("field.bg", Field);
            D("field.border", Border);
            D("field.focus_border", Draw.Blend(Accent1, Field, 0.2f));
            D("field.text", Text);
            D("field.placeholder", Draw.Blend(SubText, Field, 0.45f));
            D("btn.primary.1", Accent1);
            D("btn.primary.2", Accent2);
            D("btn.primary.text", Color.White);
            D("btn.ghost.bg", Panel);
            D("btn.ghost.hover_bg", PanelHover);
            D("btn.ghost.border", Border);
            D("btn.ghost.hover_border", Draw.Blend(Accent1, Border, 0.35f));
            D("btn.ghost.text", Draw.Blend(Text, SubText, 0.25f));
            D("btn.ghost.disabled_bg", Draw.Blend(Bg1, Panel, 0.5f));
            D("btn.ghost.disabled_text", SubText);
            D("launch.1", Accent1);
            D("launch.2", Accent2);
            D("launch.text", Color.White);
            D("stop.1", Color.FromArgb(244, 63, 94));
            D("stop.2", Color.FromArgb(190, 30, 70));
            D("stop.text", Color.White);
            D("chip.bg", Panel);
            D("chip.bg_hover", PanelHover);
            D("chip.on_bg", Draw.Blend(Panel, Accent1, 0.16f));
            D("chip.on_bg_hover", Draw.Blend(PanelHover, Accent1, 0.18f));
            D("chip.border", Border);
            D("chip.on_border", Draw.Blend(Accent1, Panel, 0.25f));
            D("chip.text", Draw.Blend(Text, SubText, 0.35f));
            D("chip.on_text", Text);
            D("switch.on", Accent1);
            D("switch.off", Track);
            D("switch.knob", Color.White);
            D("quality.bg", Field);
            D("quality.border", Border);
            D("quality.sel1", Accent1);
            D("quality.sel2", Accent2);
            D("quality.sel_text", Color.White);
            D("quality.text", SubText);
            D("quality.hover_text", Text);
            D("status.neutral", SubText);
            D("status.info", Accent1);
            D("status.success", Success);
            D("status.warn", Warn);
            D("status.error", Danger);
            values = new Dictionary<string, Color>(defaults);
        }

        public static void ClearOverrides()
        {
            overrides.Clear();
            values = new Dictionary<string, Color>(defaults);
        }

        public static void LoadOverridesFromConfig()
        {
            overrides.Clear();
            foreach (PartDef d in PartDefs)
            {
                string s = Config.Get("parts", d.Key, "");
                Color c;
                if (TryHex(s, out c))
                {
                    values[d.Key] = c;
                    overrides.Add(d.Key);
                }
            }
        }

        public static Color C(string key)
        {
            Color c;
            if (values.TryGetValue(key, out c)) return c;
            if (defaults.TryGetValue(key, out c)) return c;
            return Color.Magenta;
        }

        public static Color DefaultOf(string key)
        {
            Color c;
            if (defaults.TryGetValue(key, out c)) return c;
            return Color.Magenta;
        }

        public static void SetPart(string key, Color c)
        {
            values[key] = c;
            overrides.Add(key);
        }

        public static bool IsOverridden(string key) { return overrides.Contains(key); }

        public static string OverrideHex(string key)
        {
            Color c;
            if (overrides.Contains(key) && values.TryGetValue(key, out c)) return ToHex(c);
            return null;
        }

        public static void ResetPart(string key)
        {
            Color c;
            if (defaults.TryGetValue(key, out c)) values[key] = c;
            overrides.Remove(key);
        }

        public static Color Surface(Color c)
        {
            if (BackgroundBitmap == null) return c;
            int a = Math.Max(0, Math.Min(255, SurfaceOpacity * 255 / 100));
            return Color.FromArgb(a, c.R, c.G, c.B);
        }

        public static void SetBackground(string path, int dim, int surfOpacity, bool load)
        {
            BackgroundImagePath = path ?? "";
            BackgroundDim = Math.Max(0, Math.Min(80, dim));
            SurfaceOpacity = Math.Max(20, Math.Min(100, surfOpacity));
            if (load) LoadBackgroundImage();
        }

        public static void LoadBackgroundImage()
        {
            if (BackgroundBitmap != null) { try { BackgroundBitmap.Dispose(); } catch { } BackgroundBitmap = null; }
            if (string.IsNullOrEmpty(BackgroundImagePath)) return;
            if (!File.Exists(BackgroundImagePath)) return;
            try
            {
                byte[] bytes = File.ReadAllBytes(BackgroundImagePath);
                using (MemoryStream ms = new MemoryStream(bytes))
                using (Image img = Image.FromStream(ms))
                {
                    BackgroundBitmap = new Bitmap(img);
                }
            }
            catch { BackgroundBitmap = null; }
        }

        public static ThemeSnapshot Snapshot()
        {
            ThemeSnapshot s = new ThemeSnapshot();
            s.PresetKey = PresetKey; s.PresetName = PresetName;
            s.Accent1 = Accent1; s.Accent2 = Accent2; s.Bg1 = Bg1; s.Bg2 = Bg2;
            s.Panel = Panel; s.PanelHover = PanelHover; s.Border = Border;
            s.Text = Text; s.SubText = SubText; s.Field = Field; s.Track = Track;
            s.Success = Success; s.Danger = Danger; s.Warn = Warn;
            s.Values = new Dictionary<string, Color>(values);
            s.Overrides = new List<string>(overrides);
            s.BackgroundImagePath = BackgroundImagePath;
            s.BackgroundDim = BackgroundDim;
            s.SurfaceOpacity = SurfaceOpacity;
            return s;
        }

        public static void Restore(ThemeSnapshot s)
        {
            PresetKey = s.PresetKey; PresetName = s.PresetName;
            Accent1 = s.Accent1; Accent2 = s.Accent2; Bg1 = s.Bg1; Bg2 = s.Bg2;
            Panel = s.Panel; PanelHover = s.PanelHover; Border = s.Border;
            Text = s.Text; SubText = s.SubText; Field = s.Field; Track = s.Track;
            Success = s.Success; Danger = s.Danger; Warn = s.Warn;
            values = new Dictionary<string, Color>(s.Values);
            overrides = new HashSet<string>(s.Overrides);
            BackgroundImagePath = s.BackgroundImagePath;
            BackgroundDim = s.BackgroundDim;
            SurfaceOpacity = s.SurfaceOpacity;
            LoadBackgroundImage();
        }

        public static Color Hex(string s, Color fallback)
        {
            Color c;
            if (TryHex(s, out c)) return c;
            return fallback;
        }

        public static bool TryHex(string s, out Color c)
        {
            c = Color.Black;
            if (string.IsNullOrEmpty(s)) return false;
            s = s.Trim();
            if (s.StartsWith("#")) s = s.Substring(1);
            try
            {
                if (s.Length == 3)
                    s = new string(new char[] { s[0], s[0], s[1], s[1], s[2], s[2] });
                if (s.Length != 6) return false;
                int r = Convert.ToInt32(s.Substring(0, 2), 16);
                int g = Convert.ToInt32(s.Substring(2, 2), 16);
                int b = Convert.ToInt32(s.Substring(4, 2), 16);
                c = Color.FromArgb(255, r, g, b);
                return true;
            }
            catch { return false; }
        }

        public static string ToHex(Color c)
        {
            return string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B);
        }
    }

    public static class Draw
    {
        public static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            float d = radius * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            if (d <= 0.01f) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRound(Graphics g, RectangleF r, float radius, Color c)
        {
            using (GraphicsPath p = RoundRect(r, radius))
            using (SolidBrush b = new SolidBrush(c))
                g.FillPath(b, p);
        }

        public static void FillRoundGradient(Graphics g, RectangleF r, float radius, Color c1, Color c2, float angle)
        {
            using (GraphicsPath p = RoundRect(r, radius))
            using (LinearGradientBrush b = new LinearGradientBrush(r, c1, c2, angle))
                g.FillPath(b, p);
        }

        public static void StrokeRound(Graphics g, RectangleF r, float radius, Color c, float width)
        {
            using (GraphicsPath p = RoundRect(r, radius))
            using (Pen pen = new Pen(c, width))
            {
                pen.LineJoin = LineJoin.Round;
                g.DrawPath(pen, p);
            }
        }

        public static Color Blend(Color a, Color b, float t)
        {
            if (t < 0) t = 0; if (t > 1) t = 1;
            return Color.FromArgb(
                (int)Math.Round(a.A + (b.A - a.A) * t),
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t));
        }

        public static Color Alpha(Color c, int alpha)
        {
            return Color.FromArgb(Math.Max(0, Math.Min(255, alpha)), c.R, c.G, c.B);
        }

        public static void Glow(Graphics g, Point center, int radius, Color color, int alpha)
        {
            if (radius <= 0) return;
            RectangleF r = new RectangleF(center.X - radius, center.Y - radius, radius * 2, radius * 2);
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(r);
                using (PathGradientBrush pg = new PathGradientBrush(p))
                {
                    pg.CenterColor = Color.FromArgb(alpha, color.R, color.G, color.B);
                    pg.SurroundColors = new Color[] { Color.FromArgb(0, color.R, color.G, color.B) };
                    g.FillPath(pg, p);
                }
            }
        }
    }

    public static class Config
    {
        public static string FilePath = "";
        static Dictionary<string, Dictionary<string, string>> data =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        public static void Load(string path)
        {
            FilePath = path;
            data = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            if (!File.Exists(path)) return;
            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            string section = "general";
            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("#")) continue;
                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    section = line.Substring(1, line.Length - 2).Trim();
                    continue;
                }
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string k = line.Substring(0, eq).Trim();
                string v = line.Substring(eq + 1).Trim();
                if (!data.ContainsKey(section)) data[section] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                data[section][k] = v;
            }
        }

        public static string Get(string section, string key, string fallback)
        {
            Dictionary<string, string> sec;
            if (data.TryGetValue(section, out sec))
            {
                string v;
                if (sec.TryGetValue(key, out v)) return v;
            }
            return fallback;
        }

        public static bool GetBool(string section, string key, bool fallback)
        {
            string v = Get(section, key, fallback ? "1" : "0").Trim().ToLowerInvariant();
            return v == "1" || v == "true" || v == "yes" || v == "on";
        }

        public static void Set(string section, string key, string value)
        {
            if (!data.ContainsKey(section)) data[section] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            data[section][key] = value;
        }

        public static void ClearSection(string section)
        {
            if (data.ContainsKey(section)) data.Remove(section);
        }

        public static void Save()
        {
            if (string.IsNullOrEmpty(FilePath)) return;
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("; scrcpy 控制台配置，可直接改十六进制色码换配色 / 换默认地址");
            sb.AppendLine("[general]");
            WriteKey(sb, "mode", Get("general", "mode", "wifi"));
            WriteKey(sb, "scrcpy_dir", Get("general", "scrcpy_dir", ""));
            WriteKey(sb, "address", Get("general", "address", ""));
            WriteKey(sb, "turn_screen_off", Get("general", "turn_screen_off", "1"));
            WriteKey(sb, "stay_awake", Get("general", "stay_awake", "1"));
            WriteKey(sb, "always_on_top", Get("general", "always_on_top", "0"));
            WriteKey(sb, "no_control", Get("general", "no_control", "0"));
            WriteKey(sb, "keyboard_uhid", Get("general", "keyboard_uhid", "0"));
            WriteKey(sb, "quality", Get("general", "quality", "1"));
            sb.AppendLine();
            sb.AppendLine("; 主题预设: midnight / aurora / sunset / sakura；[parts] 里是逐部件自定义色（没写的自动用预设推导）");
            sb.AppendLine("[theme]");
            WriteKey(sb, "preset", Theme.PresetKey);
            WriteKey(sb, "accent1", Theme.ToHex(Theme.Accent1));
            WriteKey(sb, "accent2", Theme.ToHex(Theme.Accent2));
            WriteKey(sb, "bg1", Theme.ToHex(Theme.Bg1));
            WriteKey(sb, "bg2", Theme.ToHex(Theme.Bg2));
            WriteKey(sb, "panel", Theme.ToHex(Theme.Panel));
            WriteKey(sb, "panel_hover", Theme.ToHex(Theme.PanelHover));
            WriteKey(sb, "border", Theme.ToHex(Theme.Border));
            WriteKey(sb, "text", Theme.ToHex(Theme.Text));
            WriteKey(sb, "subtext", Theme.ToHex(Theme.SubText));
            WriteKey(sb, "field", Theme.ToHex(Theme.Field));
            WriteKey(sb, "track", Theme.ToHex(Theme.Track));
            WriteKey(sb, "background_image", Theme.BackgroundImagePath);
            WriteKey(sb, "background_dim", Theme.BackgroundDim.ToString());
            WriteKey(sb, "surface_opacity", Theme.SurfaceOpacity.ToString());
            sb.AppendLine();
            sb.AppendLine("[parts]");
            foreach (PartDef d in Theme.PartDefs)
            {
                string hx = Theme.OverrideHex(d.Key);
                if (hx != null) WriteKey(sb, d.Key, hx);
            }
            try { File.WriteAllText(FilePath, sb.ToString(), new UTF8Encoding(false)); } catch { }
        }

        static void WriteKey(StringBuilder sb, string key, string value)
        {
            sb.Append(key).Append('=').AppendLine(value ?? "");
        }
    }
}
