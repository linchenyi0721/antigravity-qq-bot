// Multi-Architecture Visual Skin Engine for Native Windows WPF (C# 5, .NET 4.x csc.exe).
// Provides 4 genuinely distinct UI design architectures (not mere color swaps!):
//   1. ModernGlass   (现代极简毛玻璃): 14px rounded cards, soft ambient blur shadows, iOS pill switches, clean sans-serif, aurora glow canvas
//   2. AnimeDiary    (二次元清新圆润手账): 18px sticker cards, full-capsule 999px candy pill buttons, polka-dot journal paper, dashed washi dividers
//   3. CyberTerminal (赛博机甲极客终端): 0px Mecha HUD frames with glowing [⌜ ⌟] corner brackets, tactical grid backdrop, 100% monospace terminal UI
//   4. PixelStage    (16-Bit 像素星港舞台): 0px stepped 9-slice JRPG frames with corner gems, 3D bevel keycaps, Bayer dither, pixel harbor skyline

using System;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Microsoft.Win32;

namespace AntigravityQQStudio
{
    public enum ThemeMode
    {
        Dark = 0,
        Light = 1,
        Auto = 2
    }

    public enum SkinStyleKind
    {
        ModernGlass = 0,
        AnimeDiary = 1,
        CyberTerminal = 2,
        PixelStage = 3
    }

    public static class BandColors
    {
        public static readonly Color Popipa = Hex("#FF6B9E");
        public static readonly Color Afterglow = Hex("#FF5A7A");
        public static readonly Color Pasupare = Hex("#83E9BD");
        public static readonly Color Roselia = Hex("#90A5FF");
        public static readonly Color Hhw = Hex("#FFD65C");
        public static readonly Color Morfonica = Hex("#65F8EE");
        public static readonly Color Ras = Hex("#38E8DF");
        public static readonly Color Mygo = Hex("#68B5F8");
        public static readonly Color Mujica = Hex("#C96DD8");

        public static readonly Color[] Palette = new Color[] { Popipa, Roselia, Pasupare, Hhw, Morfonica, Afterglow, Ras, Mujica };

        public static Color ForTab(string tab)
        {
            SkinStyleKind kind = ThemeManager.Current != null ? ThemeManager.Current.StyleKind : SkinStyleKind.ModernGlass;
            if (kind == SkinStyleKind.ModernGlass)
            {
                switch (tab)
                {
                    case "overview": return Hex("#5B8CFF");
                    case "qqlogin": return Hex("#6366F1");
                    case "traces": return Hex("#8B5CF6");
                    case "memory": return Hex("#10B981");
                    case "collections": return Hex("#14B88A");
                    case "persona": return Hex("#EC4899");
                    case "settings": return Hex("#38BDF8");
                    case "simulator": return Hex("#F59E0B");
                    default: return Hex("#5B8CFF");
                }
            }
            if (kind == SkinStyleKind.CyberTerminal)
            {
                switch (tab)
                {
                    case "overview": return Hex("#00F0FF");
                    case "qqlogin": return Hex("#00FF9D");
                    case "traces": return Hex("#38BDF8");
                    case "memory": return Hex("#00FF9D");
                    case "collections": return Hex("#00F0FF");
                    case "persona": return Hex("#FCEE0A");
                    case "settings": return Hex("#00F0FF");
                    case "simulator": return Hex("#FF2A85");
                    default: return Hex("#00F0FF");
                }
            }
            switch (tab)
            {
                case "overview": return Hhw;
                case "qqlogin": return Popipa;
                case "traces": return Roselia;
                case "memory": return Pasupare;
                case "collections": return Pasupare;
                case "persona": return Afterglow;
                case "settings": return Morfonica;
                case "simulator": return Mygo;
                default: return Popipa;
            }
        }

        public static string IconForTab(string tab)
        {
            switch (tab)
            {
                case "overview": return "overview";
                case "qqlogin": return "qqlogin";
                case "traces": return "traces";
                case "memory": return "memory";
                case "collections": return "collections";
                case "persona": return "persona";
                case "settings": return "settings";
                case "simulator": return "simulator";
                default: return "star";
            }
        }

        public static Color ForKey(string key)
        {
            uint h = 0;
            string s = key ?? "";
            for (int i = 0; i < s.Length; i++) h = unchecked(h * 31u + s[i]);
            return Palette[(int)(h % (uint)Palette.Length)];
        }

        public static Color Hex(string hex)
        {
            return (Color)ColorConverter.ConvertFromString(hex);
        }
    }

    public sealed class ThemeTokens
    {
        public SkinStyleKind StyleKind;
        public bool IsDark;
        public Color Bg, Bg2, Sidebar, Sidebar2, Card, Card2, Popover, Input;
        public Color Border, BorderStrong, CardEdge, Ink, Text, Muted;
        public Color Primary, Primary2, OnPrimary, PrimaryHi, PrimaryLo;
        public Color KeyBg, KeyHi, KeyLo, BarTrack, PipEmpty;
        public Color Star, Good, Warn, Bad, Info, Shadow, Code, CodeText, RoseliaText;
        public double CardRadius, WellRadius, BtnRadius, InputRadius, PillRadius, SwitchTrackRadius, SwitchKnobRadius;
        public bool UsePixelBevels;
        public bool UseHardShadow;
        public bool UseMonospaceUi;

        // 1. Modern Fluent Glass (Dark) — Win11 / Linear / macOS dark frosted slate
        public static ThemeTokens ModernGlassDark()
        {
            ThemeTokens t = new ThemeTokens();
            t.StyleKind = SkinStyleKind.ModernGlass;
            t.IsDark = true;
            t.Bg = BandColors.Hex("#0B0F17");
            t.Bg2 = BandColors.Hex("#101622");
            t.Sidebar = BandColors.Hex("#0F141F");
            t.Sidebar2 = BandColors.Hex("#161D2B");
            t.Card = BandColors.Hex("#151C28");
            t.Card2 = BandColors.Hex("#1B2433");
            t.Popover = BandColors.Hex("#1F293A");
            t.Input = BandColors.Hex("#0F1520");
            t.Border = BandColors.Hex("#263246");
            t.BorderStrong = BandColors.Hex("#3B4D6B");
            t.CardEdge = BandColors.Hex("#33435E");
            t.Ink = BandColors.Hex("#263246");
            t.Text = BandColors.Hex("#F1F5F9");
            t.Muted = BandColors.Hex("#94A3B8");
            t.Primary = BandColors.Hex("#4F7CFF");
            t.Primary2 = BandColors.Hex("#8B5CF6");
            t.OnPrimary = Colors.White;
            t.PrimaryHi = Colors.Transparent;
            t.PrimaryLo = Colors.Transparent;
            t.KeyBg = BandColors.Hex("#1E2838");
            t.KeyHi = Colors.Transparent;
            t.KeyLo = Colors.Transparent;
            t.BarTrack = BandColors.Hex("#0D121B");
            t.PipEmpty = Color.FromArgb(35, 148, 163, 184);
            t.Star = BandColors.Hex("#FBBF24");
            t.Good = BandColors.Hex("#34D399");
            t.Warn = BandColors.Hex("#FBBF24");
            t.Bad = BandColors.Hex("#F87171");
            t.Info = BandColors.Hex("#38BDF8");
            t.Shadow = Color.FromArgb(95, 2, 6, 16);
            t.Code = BandColors.Hex("#0A0E15");
            t.CodeText = BandColors.Hex("#E2E8F0");
            t.RoseliaText = BandColors.Hex("#818CF8");
            t.CardRadius = 14;
            t.WellRadius = 10;
            t.BtnRadius = 8;
            t.InputRadius = 8;
            t.PillRadius = 999;
            t.SwitchTrackRadius = 10;
            t.SwitchKnobRadius = 7;
            t.UsePixelBevels = false;
            t.UseHardShadow = false;
            t.UseMonospaceUi = false;
            return t;
        }

        // 1B. Modern Fluent Cloud (Light) — Clean Apple / Linear white workspace
        public static ThemeTokens ModernGlassLight()
        {
            ThemeTokens t = ModernGlassDark();
            t.IsDark = false;
            t.Bg = BandColors.Hex("#F3F6FB");
            t.Bg2 = BandColors.Hex("#ECF0F7");
            t.Sidebar = BandColors.Hex("#FAFBFD");
            t.Sidebar2 = BandColors.Hex("#EFF3F9");
            t.Card = Colors.White;
            t.Card2 = BandColors.Hex("#F7F9FC");
            t.Popover = Colors.White;
            t.Input = Colors.White;
            t.Border = BandColors.Hex("#E2E8F0");
            t.BorderStrong = BandColors.Hex("#CBD5E1");
            t.CardEdge = BandColors.Hex("#CBD5E1");
            t.Ink = BandColors.Hex("#CBD5E1");
            t.Text = BandColors.Hex("#0F172A");
            t.Muted = BandColors.Hex("#64748B");
            t.Primary = BandColors.Hex("#3B66F5");
            t.Primary2 = BandColors.Hex("#7C3AED");
            t.OnPrimary = Colors.White;
            t.KeyBg = BandColors.Hex("#F1F5F9");
            t.BarTrack = BandColors.Hex("#E9EEF5");
            t.PipEmpty = Color.FromArgb(40, 100, 116, 139);
            t.Star = BandColors.Hex("#D97706");
            t.Good = BandColors.Hex("#059669");
            t.Warn = BandColors.Hex("#D97706");
            t.Bad = BandColors.Hex("#DC2626");
            t.Info = BandColors.Hex("#0284C7");
            t.Shadow = Color.FromArgb(26, 15, 23, 42);
            t.Code = BandColors.Hex("#F8FAFC");
            t.CodeText = BandColors.Hex("#1E293B");
            t.RoseliaText = BandColors.Hex("#4F46E5");
            return t;
        }

        // 2. Pastel Anime Pop / Sticker Diary (二次元清新圆润手账风)
        public static ThemeTokens AnimeDiary()
        {
            ThemeTokens t = new ThemeTokens();
            t.StyleKind = SkinStyleKind.AnimeDiary;
            t.IsDark = false;
            t.Bg = BandColors.Hex("#FFF5F8");
            t.Bg2 = BandColors.Hex("#FFEBF2");
            t.Sidebar = BandColors.Hex("#FFFBFD");
            t.Sidebar2 = BandColors.Hex("#FFF0F5");
            t.Card = Colors.White;
            t.Card2 = BandColors.Hex("#FFF8FA");
            t.Popover = Colors.White;
            t.Input = BandColors.Hex("#FFFCFD");
            t.Border = BandColors.Hex("#F9C6D9");
            t.BorderStrong = BandColors.Hex("#FF8EB8");
            t.CardEdge = BandColors.Hex("#F4A4C2");
            t.Ink = BandColors.Hex("#F2A0BF");
            t.Text = BandColors.Hex("#472436");
            t.Muted = BandColors.Hex("#9B6B82");
            t.Primary = BandColors.Hex("#FF639B");
            t.Primary2 = BandColors.Hex("#73A8FF");
            t.OnPrimary = Colors.White;
            t.PrimaryHi = Colors.Transparent;
            t.PrimaryLo = Colors.Transparent;
            t.KeyBg = BandColors.Hex("#FFF0F6");
            t.KeyHi = Colors.Transparent;
            t.KeyLo = Colors.Transparent;
            t.BarTrack = BandColors.Hex("#FDE2EC");
            t.PipEmpty = Color.FromArgb(42, 255, 99, 155);
            t.Star = BandColors.Hex("#F59E0B");
            t.Good = BandColors.Hex("#14B88A");
            t.Warn = BandColors.Hex("#F59E0B");
            t.Bad = BandColors.Hex("#F43F6E");
            t.Info = BandColors.Hex("#3B9EFF");
            t.Shadow = Color.FromArgb(44, 236, 95, 148);
            t.Code = BandColors.Hex("#FFF9FB");
            t.CodeText = BandColors.Hex("#592A41");
            t.RoseliaText = BandColors.Hex("#7C5CE6");
            t.CardRadius = 18;
            t.WellRadius = 14;
            t.BtnRadius = 16; // Full candy capsule pill buttons!
            t.InputRadius = 12;
            t.PillRadius = 999;
            t.SwitchTrackRadius = 11;
            t.SwitchKnobRadius = 8;
            t.UsePixelBevels = false;
            t.UseHardShadow = false;
            t.UseMonospaceUi = false;
            return t;
        }

        // 3. Cyberpunk Mecha HUD / Geek Terminal (赛博机甲极客终端风)
        public static ThemeTokens CyberTerminal()
        {
            ThemeTokens t = new ThemeTokens();
            t.StyleKind = SkinStyleKind.CyberTerminal;
            t.IsDark = true;
            t.Bg = BandColors.Hex("#04080D");
            t.Bg2 = BandColors.Hex("#071018");
            t.Sidebar = BandColors.Hex("#050B11");
            t.Sidebar2 = BandColors.Hex("#091520");
            t.Card = BandColors.Hex("#08121B");
            t.Card2 = BandColors.Hex("#0B1926");
            t.Popover = BandColors.Hex("#0E2030");
            t.Input = BandColors.Hex("#050C13");
            t.Border = BandColors.Hex("#133B4D");
            t.BorderStrong = BandColors.Hex("#00F0FF");
            t.CardEdge = BandColors.Hex("#00B8D4");
            t.Ink = BandColors.Hex("#00F0FF");
            t.Text = BandColors.Hex("#D8F8FF");
            t.Muted = BandColors.Hex("#5E95A8");
            t.Primary = BandColors.Hex("#00F0FF");
            t.Primary2 = BandColors.Hex("#00FF9D");
            t.OnPrimary = BandColors.Hex("#031017");
            t.PrimaryHi = Colors.Transparent;
            t.PrimaryLo = Colors.Transparent;
            t.KeyBg = BandColors.Hex("#0A1A26");
            t.KeyHi = Colors.Transparent;
            t.KeyLo = Colors.Transparent;
            t.BarTrack = BandColors.Hex("#040A0F");
            t.PipEmpty = Color.FromArgb(36, 0, 240, 255);
            t.Star = BandColors.Hex("#FCEE0A");
            t.Good = BandColors.Hex("#00FF9D");
            t.Warn = BandColors.Hex("#FCEE0A");
            t.Bad = BandColors.Hex("#FF2A6D");
            t.Info = BandColors.Hex("#00F0FF");
            t.Shadow = Color.FromArgb(140, 0, 24, 38);
            t.Code = BandColors.Hex("#03070B");
            t.CodeText = BandColors.Hex("#7AF8FF");
            t.RoseliaText = BandColors.Hex("#00F0FF");
            t.CardRadius = 0;
            t.WellRadius = 0;
            t.BtnRadius = 0;
            t.InputRadius = 0;
            t.PillRadius = 0;
            t.SwitchTrackRadius = 0;
            t.SwitchKnobRadius = 0;
            t.UsePixelBevels = false;
            t.UseHardShadow = false;
            t.UseMonospaceUi = true;
            return t;
        }

        // 4. 16-Bit Starport Pixel Stage (16-Bit 像素舞台风)
        public static ThemeTokens PixelStage()
        {
            ThemeTokens t = new ThemeTokens();
            t.StyleKind = SkinStyleKind.PixelStage;
            t.IsDark = true;
            t.Bg = BandColors.Hex("#11132A");
            t.Bg2 = BandColors.Hex("#161936");
            t.Sidebar = BandColors.Hex("#15162E");
            t.Sidebar2 = BandColors.Hex("#191C36");
            t.Card = BandColors.Hex("#1D203E");
            t.Card2 = BandColors.Hex("#242747");
            t.Popover = BandColors.Hex("#262948");
            t.Input = BandColors.Hex("#131630");
            t.Border = BandColors.Hex("#41466B");
            t.BorderStrong = BandColors.Hex("#7D8EE8");
            t.CardEdge = BandColors.Hex("#6E79B3");
            t.Ink = BandColors.Hex("#090B1B");
            t.Text = BandColors.Hex("#F1F1FF");
            t.Muted = BandColors.Hex("#AEB4D5");
            t.Primary = BandColors.Hex("#FF6B9E");
            t.Primary2 = BandColors.Hex("#90A5FF");
            t.OnPrimary = BandColors.Hex("#0D1026");
            t.PrimaryHi = BandColors.Hex("#FFC4DA");
            t.PrimaryLo = BandColors.Hex("#9E2B5B");
            t.KeyBg = BandColors.Hex("#262948");
            t.KeyHi = BandColors.Hex("#464C7A");
            t.KeyLo = BandColors.Hex("#15172C");
            t.BarTrack = BandColors.Hex("#0D0F21");
            t.PipEmpty = Color.FromArgb(38, 144, 165, 255);
            t.Star = BandColors.Hex("#FFD65C");
            t.Good = BandColors.Hex("#83E9BD");
            t.Warn = BandColors.Hex("#FFD65C");
            t.Bad = BandColors.Hex("#FF7096");
            t.Info = BandColors.Hex("#65F8EE");
            t.Shadow = Color.FromArgb(205, 6, 6, 15);
            t.Code = BandColors.Hex("#0F1227");
            t.CodeText = BandColors.Hex("#E6ECFF");
            t.RoseliaText = BandColors.Hex("#9FB0FF");
            t.CardRadius = 0;
            t.WellRadius = 0;
            t.BtnRadius = 0;
            t.InputRadius = 0;
            t.PillRadius = 0;
            t.SwitchTrackRadius = 0;
            t.SwitchKnobRadius = 0;
            t.UsePixelBevels = true;
            t.UseHardShadow = true;
            t.UseMonospaceUi = false;
            return t;
        }
    }

    public sealed class SkinSpec
    {
        public string Id;
        public string ShortName;
        public string FullName;
        public string StyleSummary;
        public Color Swatch;
        public SkinSpec(string id, string shortName, string fullName, string summary, Color swatch)
        {
            Id = id;
            ShortName = shortName;
            FullName = fullName;
            StyleSummary = summary;
            Swatch = swatch;
        }
    }

    public static class ThemeManager
    {
        public const string StarGeometry = "M10,0 L12,0 L12,4 L14,4 L14,8 L22,8 L22,10 L16,10 L16,14 L18,14 L18,20 L14,20 L14,16 L8,16 L8,20 L4,20 L4,14 L6,14 L6,10 L0,10 L0,8 L8,8 L8,4 L10,4 Z";

        public static readonly SkinSpec[] Skins = new SkinSpec[]
        {
            new SkinSpec("modern-glass", "✦ 现代毛玻璃", "✦ 现代极简毛玻璃 (深色纯净)", "大圆角暗色卡片 · 柔和阴影 · 纯净无二次元小人", BandColors.Hex("#4F7CFF")),
            new SkinSpec("anime-diary", "🌸 萌喵手账", "🌸 软萌猫咪手账 (粉白贴纸)", "波点手账底纸 · 胶囊糖果按钮 · 软萌团子喵挂件", BandColors.Hex("#FF639B")),
            new SkinSpec("cyber-terminal", "⚡ 赛博机甲", "⚡ 赛博机甲终端 (战术雷达)", "战术准星切角框 · 蓝图扫描网格 · 动态战术雷达核心", BandColors.Hex("#00F0FF")),
            new SkinSpec("pixel-stage", "🎸 千早爱音舞台", "🎸 千早爱音 · 像素星港舞台 (MyGO专属)", "千早爱音8帧像素小人 · 星港舞台天际线 · 复古RPG宝石框", BandColors.Hex("#FF6B9E")),
            new SkinSpec("modern-light", "☀ 现代极简白", "☀ 现代极简云白 (护眼纯净)", "清爽纯白圆角卡片 · 现代桌面质感 · 纯净无小人", BandColors.Hex("#3B66F5"))
        };

        private static ThemeTokens _current = ThemeTokens.ModernGlassDark();
        private static ThemeMode _mode = ThemeMode.Dark;
        private static string _skinId = "modern-glass";
        private static bool _stylesInstalled;

        public static ThemeTokens Current { get { return _current; } }
        public static ThemeMode Mode { get { return _mode; } }
        public static string SkinId { get { return _skinId; } }

        public static event EventHandler ThemeChanged;

        public static SkinSpec GetSkinSpec(string id)
        {
            string norm = NormalizeSkinId(id);
            for (int i = 0; i < Skins.Length; i++)
            {
                if (Skins[i].Id == norm) return Skins[i];
            }
            return Skins[0];
        }

        public static string NormalizeSkinId(string raw)
        {
            string s = (raw ?? "").Trim().ToLowerInvariant();
            if (s == "" || s == "modern" || s == "glass" || s == "dark") return "modern-glass";
            if (s == "anon-starport" || s == "pixel" || s == "mygo-rain" || s == "roselia-abyss") return "pixel-stage";
            if (s == "sakura-milk" || s == "anime") return "anime-diary";
            if (s == "ave-mujica" || s == "cyber") return "cyber-terminal";
            if (s == "light" || s == "haneoka-day" || s == "auto") return "modern-light";
            for (int i = 0; i < Skins.Length; i++)
            {
                if (Skins[i].Id == s) return s;
            }
            return "modern-glass";
        }

        public static string ModeKey(ThemeMode m)
        {
            return _current != null && !_current.IsDark ? "light" : "dark";
        }

        public static string ModeLabel(ThemeMode m)
        {
            return GetSkinSpec(_skinId).ShortName;
        }

        public static string CurrentSkinLabel()
        {
            return GetSkinSpec(_skinId).ShortName;
        }

        public static string CurrentSkinFullName()
        {
            return GetSkinSpec(_skinId).FullName;
        }

        public static bool SystemPrefersDark()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (k != null)
                    {
                        object v = k.GetValue("AppsUseLightTheme");
                        if (v is int) return ((int)v) == 0;
                    }
                }
            }
            catch { }
            return true;
        }

        public static string LoadSavedSkinId()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\AntigravityQQAgent"))
                {
                    if (k != null)
                    {
                        string skin = k.GetValue("UiStyleSkinId") as string;
                        if (!string.IsNullOrEmpty(skin)) return NormalizeSkinId(skin);
                    }
                }
            }
            catch { }
            return "modern-glass";
        }

        public static ThemeMode LoadSavedMode()
        {
            string s = LoadSavedSkinId();
            return (s == "modern-light" || s == "anime-diary") ? ThemeMode.Light : ThemeMode.Dark;
        }

        public static bool LoadSavedSimpleMode()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\AntigravityQQAgent"))
                {
                    if (k != null)
                    {
                        string v = k.GetValue("UiSimpleMode") as string;
                        if (v == "0") return false;
                        if (v == "1") return true;
                    }
                }
            }
            catch { }
            return true;
        }

        public static void SaveSimpleMode(bool isSimple)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\AntigravityQQAgent"))
                {
                    if (k != null) k.SetValue("UiSimpleMode", isSimple ? "1" : "0");
                }
            }
            catch { }
        }

        private static void SaveSkinId(string skinId)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\AntigravityQQAgent"))
                {
                    if (k != null)
                    {
                        k.SetValue("UiStyleSkinId", skinId);
                        k.SetValue("PixelThemeMode", _current.IsDark ? "dark" : "light");
                    }
                }
            }
            catch { }
        }

        public static void InstallSkin(string skinId)
        {
            ResourceDictionary app = Application.Current.Resources;
            _skinId = NormalizeSkinId(skinId);
            _current = ResolveSkinTokens(_skinId);
            _mode = _current.IsDark ? ThemeMode.Dark : ThemeMode.Light;
            ApplyBrushes(app, _current);
            if (!_stylesInstalled)
            {
                ResourceDictionary styles = (ResourceDictionary)XamlReader.Parse(StylesXaml);
                app.MergedDictionaries.Add(styles);
                _stylesInstalled = true;
            }
        }

        public static void Install(ThemeMode mode)
        {
            InstallSkin(LoadSavedSkinId());
        }

        public static void SetSkin(string skinId)
        {
            _skinId = NormalizeSkinId(skinId);
            _current = ResolveSkinTokens(_skinId);
            _mode = _current.IsDark ? ThemeMode.Dark : ThemeMode.Light;
            SaveSkinId(_skinId);
            ApplyBrushes(Application.Current.Resources, _current);
            EventHandler h = ThemeChanged;
            if (h != null) h(null, EventArgs.Empty);
        }

        public static string NextSkinId(string currentId)
        {
            string norm = NormalizeSkinId(currentId);
            for (int i = 0; i < Skins.Length; i++)
            {
                if (Skins[i].Id == norm) return Skins[(i + 1) % Skins.Length].Id;
            }
            return Skins[0].Id;
        }

        public static void SetMode(ThemeMode mode)
        {
            SetSkin(mode == ThemeMode.Light ? "modern-light" : "modern-glass");
        }

        private static ThemeTokens ResolveSkinTokens(string skinId)
        {
            switch (NormalizeSkinId(skinId))
            {
                case "anime-diary": return ThemeTokens.AnimeDiary();
                case "cyber-terminal": return ThemeTokens.CyberTerminal();
                case "pixel-stage": return ThemeTokens.PixelStage();
                case "modern-light": return ThemeTokens.ModernGlassLight();
                default: return ThemeTokens.ModernGlassDark();
            }
        }

        public static SolidColorBrush Brush(Color c)
        {
            SolidColorBrush b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        public static Color WithAlpha(Color c, byte a)
        {
            return Color.FromArgb(a, c.R, c.G, c.B);
        }

        private static Brush BuildDividerBrush(ThemeTokens t)
        {
            if (t.StyleKind == SkinStyleKind.ModernGlass)
            {
                LinearGradientBrush lg = new LinearGradientBrush(
                    WithAlpha(t.Primary, (byte)(t.IsDark ? 110 : 75)),
                    WithAlpha(t.Border, 25),
                    new Point(0, 0.5),
                    new Point(1, 0.5));
                lg.Freeze();
                return lg;
            }
            if (t.StyleKind == SkinStyleKind.AnimeDiary)
            {
                // Cute dashed rose-candy notebook tape pattern
                DrawingGroup dg = new DrawingGroup();
                dg.Children.Add(new GeometryDrawing(Brush(Colors.Transparent), null, new RectangleGeometry(new Rect(0, 0, 12, 3))));
                dg.Children.Add(new GeometryDrawing(Brush(WithAlpha(t.Primary, 130)), null, new RectangleGeometry(new Rect(0, 0, 7, 2), 1, 1)));
                DrawingBrush db = new DrawingBrush(dg);
                db.TileMode = TileMode.Tile;
                db.Viewport = new Rect(0, 0, 12, 3);
                db.ViewportUnits = BrushMappingMode.Absolute;
                db.Freeze();
                return db;
            }
            if (t.StyleKind == SkinStyleKind.CyberTerminal)
            {
                LinearGradientBrush lg = new LinearGradientBrush(
                    t.Primary,
                    WithAlpha(t.Primary, 12),
                    new Point(0, 0.5),
                    new Point(1, 0.5));
                lg.Freeze();
                return lg;
            }
            // PixelStage: Bayer 4x4 pixel dither
            DrawingGroup pdg = new DrawingGroup();
            Color c1 = WithAlpha(t.Primary2, 115);
            Color c2 = WithAlpha(t.Info, 90);
            Color c3 = WithAlpha(t.Primary, 90);
            pdg.Children.Add(new GeometryDrawing(Brush(Colors.Transparent), null, new RectangleGeometry(new Rect(0, 0, 8, 4))));
            pdg.Children.Add(new GeometryDrawing(Brush(c1), null, new RectangleGeometry(new Rect(0, 0, 2, 2))));
            pdg.Children.Add(new GeometryDrawing(Brush(c2), null, new RectangleGeometry(new Rect(2, 2, 2, 2))));
            pdg.Children.Add(new GeometryDrawing(Brush(c1), null, new RectangleGeometry(new Rect(4, 0, 2, 2))));
            pdg.Children.Add(new GeometryDrawing(Brush(c3), null, new RectangleGeometry(new Rect(6, 2, 2, 2))));
            DrawingBrush pdb = new DrawingBrush(pdg);
            pdb.TileMode = TileMode.Tile;
            pdb.Viewport = new Rect(0, 0, 8, 4);
            pdb.ViewportUnits = BrushMappingMode.Absolute;
            pdb.Freeze();
            return pdb;
        }

        private static Brush BuildCanvasBackdropBrush(ThemeTokens t)
        {
            if (t.StyleKind == SkinStyleKind.ModernGlass)
            {
                // Smooth modern aurora gradient canvas (zero pixel dots!)
                LinearGradientBrush lg = new LinearGradientBrush();
                lg.StartPoint = new Point(0, 0);
                lg.EndPoint = new Point(1, 1);
                if (t.IsDark)
                {
                    lg.GradientStops.Add(new GradientStop(BandColors.Hex("#0B0F17"), 0.0));
                    lg.GradientStops.Add(new GradientStop(BandColors.Hex("#0E1525"), 0.52));
                    lg.GradientStops.Add(new GradientStop(BandColors.Hex("#111322"), 1.0));
                }
                else
                {
                    lg.GradientStops.Add(new GradientStop(BandColors.Hex("#F3F6FB"), 0.0));
                    lg.GradientStops.Add(new GradientStop(BandColors.Hex("#EEF3FA"), 0.55));
                    lg.GradientStops.Add(new GradientStop(BandColors.Hex("#F5F3FA"), 1.0));
                }
                lg.Freeze();
                return lg;
            }
            if (t.StyleKind == SkinStyleKind.AnimeDiary)
            {
                // Pastel polka-dot notebook stationery paper!
                DrawingGroup dg = new DrawingGroup();
                dg.Children.Add(new GeometryDrawing(Brush(t.Bg), null, new RectangleGeometry(new Rect(0, 0, 22, 22))));
                dg.Children.Add(new GeometryDrawing(Brush(WithAlpha(t.Primary, 36)), null, new EllipseGeometry(new Point(5, 5), 1.6, 1.6)));
                dg.Children.Add(new GeometryDrawing(Brush(WithAlpha(t.Primary2, 32)), null, new EllipseGeometry(new Point(16, 16), 1.5, 1.5)));
                DrawingBrush db = new DrawingBrush(dg);
                db.TileMode = TileMode.Tile;
                db.Viewport = new Rect(0, 0, 22, 22);
                db.ViewportUnits = BrushMappingMode.Absolute;
                db.Freeze();
                return db;
            }
            if (t.StyleKind == SkinStyleKind.CyberTerminal)
            {
                // 24x24 tactical engineering coordinate grid!
                DrawingGroup dg = new DrawingGroup();
                dg.Children.Add(new GeometryDrawing(Brush(t.Bg), null, new RectangleGeometry(new Rect(0, 0, 24, 24))));
                Color lineCol = WithAlpha(t.Primary, 20);
                dg.Children.Add(new GeometryDrawing(Brush(lineCol), null, new RectangleGeometry(new Rect(0, 0, 24, 1))));
                dg.Children.Add(new GeometryDrawing(Brush(lineCol), null, new RectangleGeometry(new Rect(0, 0, 1, 24))));
                dg.Children.Add(new GeometryDrawing(Brush(WithAlpha(t.Primary2, 45)), null, new RectangleGeometry(new Rect(0, 0, 2, 2))));
                DrawingBrush db = new DrawingBrush(dg);
                db.TileMode = TileMode.Tile;
                db.Viewport = new Rect(0, 0, 24, 24);
                db.ViewportUnits = BrushMappingMode.Absolute;
                db.Freeze();
                return db;
            }
            // PixelStage: 120x120 pixel cross-starfield
            DrawingGroup pdg = new DrawingGroup();
            byte a = 52;
            pdg.Children.Add(new GeometryDrawing(Brush(t.Bg), null, new RectangleGeometry(new Rect(0, 0, 120, 120))));
            pdg.Children.Add(new GeometryDrawing(Brush(WithAlpha(t.Primary2, a)), null, new RectangleGeometry(new Rect(18, 16, 2, 6))));
            pdg.Children.Add(new GeometryDrawing(Brush(WithAlpha(t.Primary2, a)), null, new RectangleGeometry(new Rect(16, 18, 6, 2))));
            pdg.Children.Add(new GeometryDrawing(Brush(WithAlpha(t.Info, a)), null, new RectangleGeometry(new Rect(84, 32, 2, 2))));
            pdg.Children.Add(new GeometryDrawing(Brush(WithAlpha(t.Primary, a)), null, new RectangleGeometry(new Rect(42, 74, 2, 2))));
            pdg.Children.Add(new GeometryDrawing(Brush(WithAlpha(t.Star, a)), null, new RectangleGeometry(new Rect(98, 92, 2, 6))));
            pdg.Children.Add(new GeometryDrawing(Brush(WithAlpha(t.Star, a)), null, new RectangleGeometry(new Rect(96, 94, 6, 2))));
            DrawingBrush pdb = new DrawingBrush(pdg);
            pdb.TileMode = TileMode.Tile;
            pdb.Viewport = new Rect(0, 0, 120, 120);
            pdb.ViewportUnits = BrushMappingMode.Absolute;
            pdb.Freeze();
            return pdb;
        }

        private static void ApplyBrushes(ResourceDictionary r, ThemeTokens t)
        {
            r["Bd.Bg"] = Brush(t.Bg);
            r["Bd.Bg2"] = Brush(t.Bg2);
            r["Bd.Sidebar"] = Brush(t.Sidebar);
            r["Bd.Sidebar2"] = Brush(t.Sidebar2);
            r["Bd.Card"] = Brush(t.Card);
            r["Bd.Card2"] = Brush(t.Card2);
            r["Bd.Popover"] = Brush(t.Popover);
            r["Bd.Input"] = Brush(t.Input);
            r["Bd.Border"] = Brush(t.Border);
            r["Bd.BorderStrong"] = Brush(t.BorderStrong);
            r["Bd.CardEdge"] = Brush(t.CardEdge);
            r["Bd.Ink"] = Brush(t.Ink);
            r["Bd.Text"] = Brush(t.Text);
            r["Bd.Muted"] = Brush(t.Muted);
            r["Bd.Primary"] = Brush(t.Primary);
            r["Bd.Primary2"] = Brush(t.Primary2);
            r["Bd.OnPrimary"] = Brush(t.OnPrimary);
            r["Bd.PrimaryHi"] = Brush(t.PrimaryHi);
            r["Bd.PrimaryLo"] = Brush(t.PrimaryLo);
            r["Bd.KeyBg"] = Brush(t.KeyBg);
            r["Bd.KeyHi"] = Brush(t.KeyHi);
            r["Bd.KeyLo"] = Brush(t.KeyLo);
            r["Bd.BarTrack"] = Brush(t.BarTrack);
            r["Bd.PipEmpty"] = Brush(t.PipEmpty);
            r["Bd.Star"] = Brush(t.Star);
            r["Bd.Good"] = Brush(t.Good);
            r["Bd.Warn"] = Brush(t.Warn);
            r["Bd.Bad"] = Brush(t.Bad);
            r["Bd.Info"] = Brush(t.Info);
            r["Bd.Code"] = Brush(t.Code);
            r["Bd.CodeText"] = Brush(t.CodeText);
            r["Bd.RoseliaText"] = Brush(t.RoseliaText);
            r["Bd.ShadowBrush"] = Brush(t.Shadow);
            r["Bd.PrimarySoft"] = Brush(WithAlpha(t.Primary, 44));
            r["Bd.DialogHdr"] = Brush(WithAlpha(t.Primary2, (byte)(t.IsDark ? 38 : 28)));
            r["Bd.BadSoft"] = Brush(t.IsDark ? BandColors.Hex("#351929") : BandColors.Hex("#FEE2E2"));
            r["Bd.BadHi"] = Brush(t.UsePixelBevels ? BandColors.Hex("#7A355D") : Colors.Transparent);
            r["Bd.BadLo"] = Brush(t.UsePixelBevels ? BandColors.Hex("#1F0D1E") : Colors.Transparent);
            r["Bd.Selection"] = Brush(WithAlpha(t.Primary, 96));
            r["Bd.DitherBrush"] = BuildDividerBrush(t);
            r["Bd.StarfieldBrush"] = BuildCanvasBackdropBrush(t);

            // Dynamic Structural Geometry Tokens (transforms all XAML ControlTemplates live!)
            r["Bd.BtnCorner"] = new CornerRadius(t.BtnRadius);
            r["Bd.NavCorner"] = new CornerRadius(t.StyleKind == SkinStyleKind.AnimeDiary ? 14 : (t.StyleKind == SkinStyleKind.ModernGlass ? 9 : 0));
            r["Bd.InputCorner"] = new CornerRadius(t.InputRadius);
            r["Bd.PopupCorner"] = new CornerRadius(t.CardRadius > 0 ? Math.Min(12, t.CardRadius) : 0);
            r["Bd.SwitchTrackCorner"] = new CornerRadius(t.SwitchTrackRadius);
            r["Bd.SwitchKnobCorner"] = new CornerRadius(t.SwitchKnobRadius);
            r["Bd.ScrollCorner"] = new CornerRadius(t.CardRadius > 0 ? 4 : 0);
            r["Bd.BevelHiThick"] = t.UsePixelBevels ? new Thickness(2, 2, 0, 0) : new Thickness(0);
            r["Bd.BevelLoThick"] = t.UsePixelBevels ? new Thickness(0, 0, 2, 2) : new Thickness(0);
            r["Bd.InputOuterThick"] = t.UsePixelBevels ? new Thickness(1) : new Thickness(0);
            r["Bd.InputBorderThick"] = (t.StyleKind == SkinStyleKind.ModernGlass || t.StyleKind == SkinStyleKind.CyberTerminal) ? new Thickness(1) : new Thickness(2);
            r["Bd.BtnBorderThick"] = t.StyleKind == SkinStyleKind.ModernGlass ? new Thickness(1) : (t.StyleKind == SkinStyleKind.AnimeDiary ? new Thickness(1.5) : (t.StyleKind == SkinStyleKind.CyberTerminal ? new Thickness(1) : new Thickness(2)));
            r["Bd.HardShadowVis"] = t.UseHardShadow ? Visibility.Visible : Visibility.Collapsed;
            r["Bd.SwitchKnobBrush"] = (t.StyleKind == SkinStyleKind.ModernGlass || t.StyleKind == SkinStyleKind.AnimeDiary)
                ? Brush(Colors.White)
                : Brush(t.Primary);
            r["Bd.SwitchCheckedTrack"] = (t.StyleKind == SkinStyleKind.ModernGlass || t.StyleKind == SkinStyleKind.AnimeDiary)
                ? Brush(t.Primary)
                : Brush(t.BarTrack);

            LinearGradientBrush grad = new LinearGradientBrush(t.Primary, t.Primary2, new Point(0, 0), new Point(1, 0));
            grad.Freeze();
            r["Bd.PrimaryGrad"] = grad;

            LinearGradientBrush fill = new LinearGradientBrush();
            fill.StartPoint = new Point(0, 0.5);
            fill.EndPoint = new Point(1, 0.5);
            if (t.StyleKind == SkinStyleKind.ModernGlass)
            {
                fill.GradientStops.Add(new GradientStop(t.Primary, 0));
                fill.GradientStops.Add(new GradientStop(t.Primary2, 1));
            }
            else if (t.StyleKind == SkinStyleKind.AnimeDiary)
            {
                fill.GradientStops.Add(new GradientStop(BandColors.Hex("#FF85B3"), 0));
                fill.GradientStops.Add(new GradientStop(BandColors.Hex("#FF5C97"), 0.6));
                fill.GradientStops.Add(new GradientStop(BandColors.Hex("#73A8FF"), 1));
            }
            else if (t.StyleKind == SkinStyleKind.CyberTerminal)
            {
                fill.GradientStops.Add(new GradientStop(BandColors.Hex("#00FF9D"), 0));
                fill.GradientStops.Add(new GradientStop(BandColors.Hex("#00F0FF"), 1));
            }
            else
            {
                fill.GradientStops.Add(new GradientStop(BandColors.Morfonica, 0));
                fill.GradientStops.Add(new GradientStop(BandColors.Roselia, 0.52));
                fill.GradientStops.Add(new GradientStop(BandColors.Popipa, 1));
            }
            fill.Freeze();
            r["Bd.PenlightGrad"] = fill;

            LinearGradientBrush strip = new LinearGradientBrush();
            strip.StartPoint = new Point(0, 0.5);
            strip.EndPoint = new Point(1, 0.5);
            if (t.StyleKind == SkinStyleKind.ModernGlass)
            {
                strip.GradientStops.Add(new GradientStop(t.Primary, 0));
                strip.GradientStops.Add(new GradientStop(t.Primary2, 0.5));
                strip.GradientStops.Add(new GradientStop(t.Info, 1));
            }
            else if (t.StyleKind == SkinStyleKind.AnimeDiary)
            {
                strip.GradientStops.Add(new GradientStop(BandColors.Hex("#FF7EB3"), 0));
                strip.GradientStops.Add(new GradientStop(BandColors.Hex("#FFD166"), 0.5));
                strip.GradientStops.Add(new GradientStop(BandColors.Hex("#73A8FF"), 1));
            }
            else if (t.StyleKind == SkinStyleKind.CyberTerminal)
            {
                strip.GradientStops.Add(new GradientStop(BandColors.Hex("#00F0FF"), 0));
                strip.GradientStops.Add(new GradientStop(BandColors.Hex("#00FF9D"), 0.5));
                strip.GradientStops.Add(new GradientStop(BandColors.Hex("#00F0FF"), 1));
            }
            else
            {
                Color[] seq = new Color[] { BandColors.Popipa, BandColors.Hhw, BandColors.Pasupare, BandColors.Morfonica, BandColors.Roselia, BandColors.Mujica, BandColors.Popipa };
                for (int i = 0; i < seq.Length; i++) strip.GradientStops.Add(new GradientStop(seq[i], (double)i / (seq.Length - 1)));
            }
            strip.Freeze();
            r["Bd.BandStrip"] = strip;
        }

        private const string StylesXaml = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                    xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>

  <!-- ===== Adaptive ScrollBars ===== -->
  <Style x:Key='Bd.ScrollThumb' TargetType='Thumb'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='IsTabStop' Value='False'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Thumb'>
          <Border x:Name='b' CornerRadius='{DynamicResource Bd.ScrollCorner}' Margin='1.5' Background='{DynamicResource Bd.CardEdge}' Opacity='0.72'/>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='b' Property='Background' Value='{DynamicResource Bd.Primary}'/>
              <Setter TargetName='b' Property='Opacity' Value='1'/>
            </Trigger>
            <Trigger Property='IsDragging' Value='True'>
              <Setter TargetName='b' Property='Background' Value='{DynamicResource Bd.Info}'/>
              <Setter TargetName='b' Property='Opacity' Value='1'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
  <Style TargetType='ScrollBar'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='SnapsToDevicePixels' Value='True'/>
    <Setter Property='Width' Value='9'/>
    <Setter Property='MinWidth' Value='9'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ScrollBar'>
          <Grid Background='Transparent'>
            <Track x:Name='PART_Track' IsDirectionReversed='True'>
              <Track.Thumb><Thumb Style='{StaticResource Bd.ScrollThumb}'/></Track.Thumb>
            </Track>
          </Grid>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
    <Style.Triggers>
      <Trigger Property='Orientation' Value='Horizontal'>
        <Setter Property='Width' Value='Auto'/>
        <Setter Property='MinWidth' Value='0'/>
        <Setter Property='Height' Value='9'/>
        <Setter Property='MinHeight' Value='9'/>
        <Setter Property='Template'>
          <Setter.Value>
            <ControlTemplate TargetType='ScrollBar'>
              <Grid Background='Transparent'>
                <Track x:Name='PART_Track' IsDirectionReversed='False'>
                  <Track.Thumb><Thumb Style='{StaticResource Bd.ScrollThumb}'/></Track.Thumb>
                </Track>
              </Grid>
            </ControlTemplate>
          </Setter.Value>
        </Setter>
      </Trigger>
    </Style.Triggers>
  </Style>

  <!-- ===== Adaptive Buttons (Modern Rounded / Anime Capsule Pill / Cyber HUD / Pixel Keycap) ===== -->
  <Style TargetType='Button'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='SnapsToDevicePixels' Value='True'/>
    <Setter Property='Foreground' Value='{DynamicResource Bd.Text}'/>
    <Setter Property='Background' Value='{DynamicResource Bd.KeyBg}'/>
    <Setter Property='BorderBrush' Value='{DynamicResource Bd.BorderStrong}'/>
    <Setter Property='BorderThickness' Value='{DynamicResource Bd.BtnBorderThick}'/>
    <Setter Property='Padding' Value='13,6'/>
    <Setter Property='FontWeight' Value='SemiBold'/>
    <Setter Property='FontSize' Value='12'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='HorizontalContentAlignment' Value='Center'/>
    <Setter Property='VerticalContentAlignment' Value='Center'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Button'>
          <Grid x:Name='root'>
            <Border x:Name='shadow' Visibility='{DynamicResource Bd.HardShadowVis}' CornerRadius='{DynamicResource Bd.BtnCorner}' Margin='2,2,-2,-2' Background='{DynamicResource Bd.ShadowBrush}'/>
            <Border x:Name='ink' CornerRadius='{DynamicResource Bd.BtnCorner}' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}'>
              <Grid>
                <Border BorderBrush='{DynamicResource Bd.KeyHi}' BorderThickness='{DynamicResource Bd.BevelHiThick}' IsHitTestVisible='False'/>
                <Border BorderBrush='{DynamicResource Bd.KeyLo}' BorderThickness='{DynamicResource Bd.BevelLoThick}' IsHitTestVisible='False'/>
                <ContentPresenter Margin='{TemplateBinding Padding}' HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='{TemplateBinding VerticalContentAlignment}' RecognizesAccessKey='False'/>
              </Grid>
            </Border>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='ink' Property='BorderBrush' Value='{DynamicResource Bd.Primary}'/>
              <Setter TargetName='ink' Property='Background' Value='{DynamicResource Bd.Popover}'/>
            </Trigger>
            <Trigger Property='IsPressed' Value='True'>
              <Setter TargetName='root' Property='RenderTransform'><Setter.Value><TranslateTransform Y='1'/></Setter.Value></Setter>
            </Trigger>
            <Trigger Property='IsEnabled' Value='False'><Setter TargetName='root' Property='Opacity' Value='0.5'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key='Bd.PrimaryButton' TargetType='Button'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='SnapsToDevicePixels' Value='True'/>
    <Setter Property='Background' Value='{DynamicResource Bd.Primary}'/>
    <Setter Property='Foreground' Value='{DynamicResource Bd.OnPrimary}'/>
    <Setter Property='BorderBrush' Value='{DynamicResource Bd.Ink}'/>
    <Setter Property='BorderThickness' Value='{DynamicResource Bd.BtnBorderThick}'/>
    <Setter Property='Padding' Value='14,6'/>
    <Setter Property='FontWeight' Value='Bold'/>
    <Setter Property='FontSize' Value='12'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Button'>
          <Grid x:Name='root'>
            <Border x:Name='shadow' Visibility='{DynamicResource Bd.HardShadowVis}' CornerRadius='{DynamicResource Bd.BtnCorner}' Margin='2,3,-2,-3' Background='{DynamicResource Bd.ShadowBrush}'/>
            <Border x:Name='ink' CornerRadius='{DynamicResource Bd.BtnCorner}' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}'>
              <Grid>
                <Border BorderBrush='{DynamicResource Bd.PrimaryHi}' BorderThickness='{DynamicResource Bd.BevelHiThick}' IsHitTestVisible='False'/>
                <Border BorderBrush='{DynamicResource Bd.PrimaryLo}' BorderThickness='{DynamicResource Bd.BevelLoThick}' IsHitTestVisible='False'/>
                <ContentPresenter Margin='{TemplateBinding Padding}' HorizontalAlignment='Center' VerticalAlignment='Center' RecognizesAccessKey='False'/>
              </Grid>
            </Border>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='root' Property='Opacity' Value='0.92'/>
              <Setter TargetName='ink' Property='BorderBrush' Value='{DynamicResource Bd.Info}'/>
            </Trigger>
            <Trigger Property='IsPressed' Value='True'>
              <Setter TargetName='root' Property='RenderTransform'><Setter.Value><TranslateTransform Y='1'/></Setter.Value></Setter>
            </Trigger>
            <Trigger Property='IsEnabled' Value='False'><Setter TargetName='root' Property='Opacity' Value='0.5'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key='Bd.DangerButton' TargetType='Button'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='SnapsToDevicePixels' Value='True'/>
    <Setter Property='Background' Value='{DynamicResource Bd.BadSoft}'/>
    <Setter Property='Foreground' Value='{DynamicResource Bd.Bad}'/>
    <Setter Property='BorderBrush' Value='{DynamicResource Bd.Bad}'/>
    <Setter Property='BorderThickness' Value='1'/>
    <Setter Property='Padding' Value='13,6'/>
    <Setter Property='FontWeight' Value='Bold'/>
    <Setter Property='FontSize' Value='12'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Button'>
          <Grid x:Name='root'>
            <Border x:Name='shadow' Visibility='{DynamicResource Bd.HardShadowVis}' CornerRadius='{DynamicResource Bd.BtnCorner}' Margin='2,2,-2,-2' Background='{DynamicResource Bd.ShadowBrush}'/>
            <Border x:Name='ink' CornerRadius='{DynamicResource Bd.BtnCorner}' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}'>
              <Grid>
                <Border BorderBrush='{DynamicResource Bd.BadHi}' BorderThickness='{DynamicResource Bd.BevelHiThick}' IsHitTestVisible='False'/>
                <Border BorderBrush='{DynamicResource Bd.BadLo}' BorderThickness='{DynamicResource Bd.BevelLoThick}' IsHitTestVisible='False'/>
                <ContentPresenter Margin='{TemplateBinding Padding}' HorizontalAlignment='Center' VerticalAlignment='Center' RecognizesAccessKey='False'/>
              </Grid>
            </Border>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='root' Property='Opacity' Value='0.88'/></Trigger>
            <Trigger Property='IsPressed' Value='True'>
              <Setter TargetName='root' Property='RenderTransform'><Setter.Value><TranslateTransform Y='1'/></Setter.Value></Setter>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- ===== Adaptive Sidebar Navigation Row ===== -->
  <Style x:Key='Bd.NavButton' TargetType='Button'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='SnapsToDevicePixels' Value='True'/>
    <Setter Property='Foreground' Value='{DynamicResource Bd.Text}'/>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='BorderBrush' Value='Transparent'/>
    <Setter Property='BorderThickness' Value='1'/>
    <Setter Property='Padding' Value='11,8'/>
    <Setter Property='FontWeight' Value='SemiBold'/>
    <Setter Property='FontSize' Value='12.5'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Tag' Value='idle'/>
    <Setter Property='HorizontalContentAlignment' Value='Stretch'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Button'>
          <Grid x:Name='root' Margin='0,2'>
            <Border x:Name='shadow' Visibility='{DynamicResource Bd.HardShadowVis}' CornerRadius='{DynamicResource Bd.NavCorner}' Margin='2,2,-2,-2' Background='{DynamicResource Bd.ShadowBrush}'/>
            <Border x:Name='bd' CornerRadius='{DynamicResource Bd.NavCorner}' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}'>
              <ContentPresenter Margin='{TemplateBinding Padding}' HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Center' RecognizesAccessKey='False'/>
            </Border>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property='Tag' Value='active'>
              <Setter TargetName='bd' Property='Background' Value='{DynamicResource Bd.Popover}'/>
              <Setter TargetName='bd' Property='BorderBrush' Value='{DynamicResource Bd.CardEdge}'/>
              <Setter Property='FontWeight' Value='Bold'/>
            </Trigger>
            <MultiTrigger>
              <MultiTrigger.Conditions>
                <Condition Property='IsMouseOver' Value='True'/>
                <Condition Property='Tag' Value='idle'/>
              </MultiTrigger.Conditions>
              <Setter TargetName='bd' Property='Background' Value='{DynamicResource Bd.Sidebar2}'/>
              <Setter TargetName='bd' Property='BorderBrush' Value='{DynamicResource Bd.Border}'/>
            </MultiTrigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key='Bd.SubTab' TargetType='Button'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='SnapsToDevicePixels' Value='True'/>
    <Setter Property='Foreground' Value='{DynamicResource Bd.Muted}'/>
    <Setter Property='Background' Value='{DynamicResource Bd.KeyBg}'/>
    <Setter Property='Padding' Value='13,5'/>
    <Setter Property='FontWeight' Value='Bold'/>
    <Setter Property='FontSize' Value='12'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Tag' Value='idle'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Button'>
          <Border x:Name='bd' CornerRadius='{DynamicResource Bd.BtnCorner}' Background='{TemplateBinding Background}' BorderBrush='{DynamicResource Bd.Border}' BorderThickness='1' Margin='2'>
            <ContentPresenter Margin='{TemplateBinding Padding}' HorizontalAlignment='Center' VerticalAlignment='Center' RecognizesAccessKey='False'/>
          </Border>
          <ControlTemplate.Triggers>
            <MultiTrigger>
              <MultiTrigger.Conditions>
                <Condition Property='IsMouseOver' Value='True'/>
                <Condition Property='Tag' Value='idle'/>
              </MultiTrigger.Conditions>
              <Setter Property='Foreground' Value='{DynamicResource Bd.Text}'/>
              <Setter TargetName='bd' Property='BorderBrush' Value='{DynamicResource Bd.Primary}'/>
            </MultiTrigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- ===== Adaptive TextBox ===== -->
  <Style TargetType='TextBox'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='SnapsToDevicePixels' Value='True'/>
    <Setter Property='Foreground' Value='{DynamicResource Bd.Text}'/>
    <Setter Property='Background' Value='{DynamicResource Bd.Input}'/>
    <Setter Property='BorderBrush' Value='{DynamicResource Bd.Border}'/>
    <Setter Property='CaretBrush' Value='{DynamicResource Bd.Primary}'/>
    <Setter Property='SelectionBrush' Value='{DynamicResource Bd.Selection}'/>
    <Setter Property='BorderThickness' Value='{DynamicResource Bd.InputBorderThick}'/>
    <Setter Property='Padding' Value='9,6'/>
    <Setter Property='FontSize' Value='12.5'/>
    <Setter Property='KeyboardNavigation.TabNavigation' Value='None'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='AllowDrop' Value='True'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='TextBox'>
          <Border BorderBrush='{DynamicResource Bd.Ink}' BorderThickness='{DynamicResource Bd.InputOuterThick}' CornerRadius='{DynamicResource Bd.InputCorner}'>
            <Border x:Name='bd' CornerRadius='{DynamicResource Bd.InputCorner}' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}'>
              <ScrollViewer x:Name='PART_ContentHost' Focusable='False' HorizontalScrollBarVisibility='Hidden' VerticalScrollBarVisibility='{TemplateBinding VerticalScrollBarVisibility}'/>
            </Border>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='bd' Property='BorderBrush' Value='{DynamicResource Bd.CardEdge}'/></Trigger>
            <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='bd' Property='BorderBrush' Value='{DynamicResource Bd.Primary}'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key='Bd.ComboEditBox' TargetType='TextBox'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='Foreground' Value='{DynamicResource Bd.Text}'/>
    <Setter Property='CaretBrush' Value='{DynamicResource Bd.Primary}'/>
    <Setter Property='SelectionBrush' Value='{DynamicResource Bd.Selection}'/>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='TextBox'>
          <ScrollViewer x:Name='PART_ContentHost' Focusable='False' HorizontalScrollBarVisibility='Hidden' VerticalScrollBarVisibility='Hidden' Background='Transparent'/>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- ===== Adaptive ComboBox ===== -->
  <ControlTemplate x:Key='Bd.ComboToggle' TargetType='ToggleButton'>
    <Border BorderBrush='{DynamicResource Bd.Ink}' BorderThickness='{DynamicResource Bd.InputOuterThick}' CornerRadius='{DynamicResource Bd.InputCorner}'>
      <Border x:Name='bd' CornerRadius='{DynamicResource Bd.InputCorner}' Background='{DynamicResource Bd.Input}' BorderBrush='{DynamicResource Bd.Border}' BorderThickness='{DynamicResource Bd.InputBorderThick}'>
        <Border HorizontalAlignment='Right' Width='26' Background='Transparent'>
          <Path HorizontalAlignment='Center' VerticalAlignment='Center' Data='M0,0 L4,4 L8,0 Z' Fill='{DynamicResource Bd.Muted}'/>
        </Border>
      </Border>
    </Border>
    <ControlTemplate.Triggers>
      <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='bd' Property='BorderBrush' Value='{DynamicResource Bd.CardEdge}'/></Trigger>
      <Trigger Property='IsChecked' Value='True'><Setter TargetName='bd' Property='BorderBrush' Value='{DynamicResource Bd.Primary}'/></Trigger>
    </ControlTemplate.Triggers>
  </ControlTemplate>
  <Style TargetType='ComboBox'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='Foreground' Value='{DynamicResource Bd.Text}'/>
    <Setter Property='FontSize' Value='12.5'/>
    <Setter Property='MinHeight' Value='32'/>
    <Setter Property='Padding' Value='10,5,30,5'/>
    <Setter Property='SnapsToDevicePixels' Value='True'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='ScrollViewer.CanContentScroll' Value='True'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ComboBox'>
          <Grid>
            <ToggleButton x:Name='toggle' Template='{StaticResource Bd.ComboToggle}' Focusable='False' ClickMode='Press'
                          IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'/>
            <ContentPresenter x:Name='content' IsHitTestVisible='False' Margin='{TemplateBinding Padding}' VerticalAlignment='Center' HorizontalAlignment='Left'
                              Content='{TemplateBinding SelectionBoxItem}' ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}'
                              ContentTemplateSelector='{TemplateBinding ItemTemplateSelector}'/>
            <TextBox x:Name='PART_EditableTextBox' Style='{StaticResource Bd.ComboEditBox}' Visibility='Hidden' Margin='10,0,30,0'
                     VerticalAlignment='Center' IsReadOnly='{TemplateBinding IsReadOnly}'/>
            <Popup x:Name='PART_Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}' AllowsTransparency='True' Focusable='False' PopupAnimation='Fade'>
              <Border Margin='0,4,4,6' MinWidth='{Binding ActualWidth, RelativeSource={RelativeSource TemplatedParent}}'
                      MaxHeight='{TemplateBinding MaxDropDownHeight}' CornerRadius='{DynamicResource Bd.PopupCorner}' Background='{DynamicResource Bd.Popover}'
                      BorderBrush='{DynamicResource Bd.CardEdge}' BorderThickness='1.5' Padding='3'>
                <ScrollViewer SnapsToDevicePixels='True'>
                  <StackPanel IsItemsHost='True' KeyboardNavigation.DirectionalNavigation='Contained'/>
                </ScrollViewer>
              </Border>
            </Popup>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property='IsEditable' Value='True'>
              <Setter TargetName='PART_EditableTextBox' Property='Visibility' Value='Visible'/>
              <Setter TargetName='content' Property='Visibility' Value='Hidden'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
  <Style TargetType='ComboBoxItem'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='Foreground' Value='{DynamicResource Bd.Text}'/>
    <Setter Property='Padding' Value='10,6'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ComboBoxItem'>
          <Border x:Name='bd' CornerRadius='{DynamicResource Bd.InputCorner}' Background='Transparent' Padding='{TemplateBinding Padding}' Margin='1'>
            <ContentPresenter/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='bd' Property='Background' Value='{DynamicResource Bd.Card2}'/></Trigger>
            <Trigger Property='IsSelected' Value='True'>
              <Setter TargetName='bd' Property='Background' Value='{DynamicResource Bd.PrimarySoft}'/>
              <Setter Property='FontWeight' Value='Bold'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- ===== Adaptive Toggle Switch (Pill Switch in Modern/Anime vs Block Switch in Cyber/Pixel) ===== -->
  <Style TargetType='CheckBox'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='SnapsToDevicePixels' Value='True'/>
    <Setter Property='Foreground' Value='{DynamicResource Bd.Text}'/>
    <Setter Property='FontWeight' Value='SemiBold'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Margin' Value='0,4'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='CheckBox'>
          <Grid Background='Transparent'>
            <Grid.ColumnDefinitions><ColumnDefinition Width='Auto'/><ColumnDefinition Width='*'/></Grid.ColumnDefinitions>
            <Border x:Name='track' Width='38' Height='20' CornerRadius='{DynamicResource Bd.SwitchTrackCorner}' Background='{DynamicResource Bd.BarTrack}' BorderBrush='{DynamicResource Bd.CardEdge}' BorderThickness='1.5' VerticalAlignment='Center'>
              <Border x:Name='knob' Width='14' Height='14' CornerRadius='{DynamicResource Bd.SwitchKnobCorner}' Background='{DynamicResource Bd.Muted}' HorizontalAlignment='Left' Margin='2,0,0,0'/>
            </Border>
            <ContentPresenter Grid.Column='1' Margin='10,0,0,0' VerticalAlignment='Center' RecognizesAccessKey='False'/>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property='IsChecked' Value='True'>
              <Setter TargetName='track' Property='Background' Value='{DynamicResource Bd.SwitchCheckedTrack}'/>
              <Setter TargetName='track' Property='BorderBrush' Value='{DynamicResource Bd.Primary}'/>
              <Setter TargetName='knob' Property='Background' Value='{DynamicResource Bd.SwitchKnobBrush}'/>
              <Setter TargetName='knob' Property='HorizontalAlignment' Value='Right'/>
              <Setter TargetName='knob' Property='Margin' Value='0,0,2,0'/>
            </Trigger>
            <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.5'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- ===== Adaptive Slider ===== -->
  <Style x:Key='Bd.SliderFill' TargetType='RepeatButton'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='Focusable' Value='False'/>
    <Setter Property='IsTabStop' Value='False'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='RepeatButton'>
          <Border Height='6' CornerRadius='{DynamicResource Bd.ScrollCorner}' Background='{DynamicResource Bd.PenlightGrad}'/>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
  <Style x:Key='Bd.SliderBlank' TargetType='RepeatButton'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='Focusable' Value='False'/>
    <Setter Property='IsTabStop' Value='False'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='RepeatButton'><Border Background='Transparent'/></ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
  <Style x:Key='Bd.SliderThumb' TargetType='Thumb'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Thumb'>
          <Border Width='16' Height='16' CornerRadius='{DynamicResource Bd.SwitchKnobCorner}' Background='{DynamicResource Bd.Primary}' BorderBrush='{DynamicResource Bd.Popover}' BorderThickness='2'/>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
  <Style TargetType='Slider'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='SnapsToDevicePixels' Value='True'/>
    <Setter Property='Height' Value='22'/>
    <Setter Property='IsMoveToPointEnabled' Value='True'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Slider'>
          <Grid>
            <Border Height='6' CornerRadius='{DynamicResource Bd.ScrollCorner}' Background='{DynamicResource Bd.BarTrack}' BorderBrush='{DynamicResource Bd.Border}' BorderThickness='1' VerticalAlignment='Center'/>
            <Track x:Name='PART_Track'>
              <Track.DecreaseRepeatButton><RepeatButton Style='{StaticResource Bd.SliderFill}' Command='{x:Static Slider.DecreaseLarge}'/></Track.DecreaseRepeatButton>
              <Track.IncreaseRepeatButton><RepeatButton Style='{StaticResource Bd.SliderBlank}' Command='{x:Static Slider.IncreaseLarge}'/></Track.IncreaseRepeatButton>
              <Track.Thumb><Thumb Style='{StaticResource Bd.SliderThumb}'/></Track.Thumb>
            </Track>
          </Grid>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- ===== Adaptive ListBox ===== -->
  <Style TargetType='ListBox'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='BorderThickness' Value='0'/>
    <Setter Property='ScrollViewer.HorizontalScrollBarVisibility' Value='Disabled'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ListBox'>
          <ScrollViewer Focusable='False' Padding='{TemplateBinding Padding}' HorizontalScrollBarVisibility='Disabled'>
            <ItemsPresenter/>
          </ScrollViewer>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
  <Style TargetType='ListBoxItem'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='SnapsToDevicePixels' Value='True'/>
    <Setter Property='Foreground' Value='{DynamicResource Bd.Text}'/>
    <Setter Property='HorizontalContentAlignment' Value='Stretch'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ListBoxItem'>
          <Border x:Name='bd' Margin='0,0,0,6' Padding='11,9' CornerRadius='{DynamicResource Bd.InputCorner}' Background='{DynamicResource Bd.Card2}' BorderBrush='{DynamicResource Bd.Border}' BorderThickness='1.5'>
            <ContentPresenter/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='bd' Property='BorderBrush' Value='{DynamicResource Bd.CardEdge}'/></Trigger>
            <Trigger Property='IsSelected' Value='True'>
              <Setter TargetName='bd' Property='BorderBrush' Value='{DynamicResource Bd.Primary}'/>
              <Setter TargetName='bd' Property='Background' Value='{DynamicResource Bd.Popover}'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- ===== Adaptive ToolTip ===== -->
  <Style TargetType='ToolTip'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='Foreground' Value='{DynamicResource Bd.Text}'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ToolTip'>
          <Border CornerRadius='{DynamicResource Bd.InputCorner}' Background='{DynamicResource Bd.Popover}' BorderBrush='{DynamicResource Bd.CardEdge}' BorderThickness='1.5' Padding='10,5'>
            <ContentPresenter/>
          </Border>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
</ResourceDictionary>";
    }
}
