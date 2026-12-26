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

    // Lite edition: four presets and 11 base colours only. No per-part palette, no background image.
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

        static Dictionary<string, Color> colors = new Dictionary<string, Color>();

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
            RebuildColors();
        }

        // Recompute the named colour tokens from the 11 base colours.
        public static void RebuildColors()
        {
            Dictionary<string, Color> d = new Dictionary<string, Color>();
            d["window.bg1"] = Bg1;
            d["window.bg2"] = Bg2;
            d["window.border"] = Draw.Blend(Border, Bg2, 0.45f);
            d["logo.1"] = Accent1;
            d["logo.2"] = Accent2;
            d["logo.mark"] = Color.White;
            d["title.text"] = Text;
            d["subtitle.text"] = SubText;
            d["caption.text"] = SubText;
            d["section.text"] = Draw.Blend(SubText, Text, 0.25f);
            d["hint.text"] = Draw.Blend(SubText, Text, 0.12f);
            d["footer.text"] = SubText;
            d["footer.toast"] = Accent1;
            d["icon.color"] = SubText;
            d["icon.hover_bg"] = Draw.Blend(Bg1, Text, 0.12f);
            d["close.hover_bg"] = Color.FromArgb(232, 72, 77);
            d["close.hover_icon"] = Color.White;
            d["seg.bg"] = Field;
            d["seg.border"] = Border;
            d["seg.sel1"] = Accent1;
            d["seg.sel2"] = Accent2;
            d["seg.sel_text"] = Color.White;
            d["seg.text"] = SubText;
            d["seg.hover_text"] = Text;
            d["field.bg"] = Field;
            d["field.border"] = Border;
            d["field.focus_border"] = Draw.Blend(Accent1, Field, 0.2f);
            d["field.text"] = Text;
            d["field.placeholder"] = Draw.Blend(SubText, Field, 0.45f);
            d["btn.primary.1"] = Accent1;
            d["btn.primary.2"] = Accent2;
            d["btn.primary.text"] = Color.White;
            d["btn.ghost.bg"] = Panel;
            d["btn.ghost.hover_bg"] = PanelHover;
            d["btn.ghost.border"] = Border;
            d["btn.ghost.hover_border"] = Draw.Blend(Accent1, Border, 0.35f);
            d["btn.ghost.text"] = Draw.Blend(Text, SubText, 0.25f);
            d["btn.ghost.disabled_bg"] = Draw.Blend(Bg1, Panel, 0.5f);
            d["btn.ghost.disabled_text"] = SubText;
            d["launch.1"] = Accent1;
            d["launch.2"] = Accent2;
            d["launch.text"] = Color.White;
            d["stop.1"] = Color.FromArgb(244, 63, 94);
            d["stop.2"] = Color.FromArgb(190, 30, 70);
            d["stop.text"] = Color.White;
            d["chip.bg"] = Panel;
            d["chip.bg_hover"] = PanelHover;
            d["chip.on_bg"] = Draw.Blend(Panel, Accent1, 0.16f);
            d["chip.on_bg_hover"] = Draw.Blend(PanelHover, Accent1, 0.18f);
            d["chip.border"] = Border;
            d["chip.on_border"] = Draw.Blend(Accent1, Panel, 0.25f);
            d["chip.text"] = Draw.Blend(Text, SubText, 0.35f);
            d["chip.on_text"] = Text;
            d["switch.on"] = Accent1;
            d["switch.off"] = Track;
            d["switch.knob"] = Color.White;
            d["quality.bg"] = Field;
            d["quality.border"] = Border;
            d["quality.sel1"] = Accent1;
            d["quality.sel2"] = Accent2;
            d["quality.sel_text"] = Color.White;
            d["quality.text"] = SubText;
            d["quality.hover_text"] = Text;
            d["status.neutral"] = SubText;
            d["status.info"] = Accent1;
            d["status.success"] = Success;
            d["status.warn"] = Warn;
            d["status.error"] = Danger;
            colors = d;
        }

        public static Color C(string key)
        {
            if (colors.Count == 0) RebuildColors();
            Color c;
            if (colors.TryGetValue(key, out c)) return c;
            return Color.Magenta;
        }

        public static Color Surface(Color c) { return c; }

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

        public static void Save()
        {
            if (string.IsNullOrEmpty(FilePath)) return;
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("; scrcpy 控制台 Lite 配置，可直接改十六进制色码换配色 / 换默认地址");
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
            sb.AppendLine("; 主题预设: midnight / aurora / sunset / sakura，也可以直接改下面的 11 个色值");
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
            try { File.WriteAllText(FilePath, sb.ToString(), new UTF8Encoding(false)); } catch { }
        }

        static void WriteKey(StringBuilder sb, string key, string value)
        {
            sb.Append(key).Append('=').AppendLine(value ?? "");
        }
    }
}
