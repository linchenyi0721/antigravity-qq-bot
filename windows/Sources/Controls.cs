// Multi-Architecture WPF Building Blocks (C# 5).
// Dynamically constructs cards, KPI tiles, page headers, badges, avatars, dividers, wells,
// progress bars, and chat bubbles according to the active SkinStyleKind:
//   - ModernGlass:   14px smooth frosted cards, soft ambient DropShadowEffect, pill badges, smooth bars
//   - AnimeDiary:    18px pastel sticker cards, candy pill badges, dashed rose dividers, cute accents
//   - CyberTerminal: 0px Mecha HUD frames with glowing [⌜ ⌟] corner reticles, pure monospace readouts
//   - PixelStage:    12x12 stepped 9-slice JRPG frames with corner pixel gems & Bayer dither dividers

using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace AntigravityQQStudio
{
    internal static class Ui
    {
        public static readonly FontFamily MonoFont = new FontFamily("Cascadia Mono, Consolas, Microsoft YaHei UI");
        public static readonly FontFamily SansFont = new FontFamily("Microsoft YaHei UI, Segoe UI");

        public static SkinStyleKind CurrentKind
        {
            get { return ThemeManager.Current != null ? ThemeManager.Current.StyleKind : SkinStyleKind.ModernGlass; }
        }

        public static T Res<T>(T el, DependencyProperty dp, string key) where T : FrameworkElement
        {
            el.SetResourceReference(dp, key);
            return el;
        }

        public static Style StyleOf(string key)
        {
            return Application.Current.TryFindResource(key) as Style;
        }

        public static TextBlock Text(string text, double size, FontWeight weight, string brushKey)
        {
            TextBlock tb = new TextBlock();
            tb.Text = text ?? "";
            tb.FontSize = size;
            tb.FontWeight = weight;
            if (CurrentKind == SkinStyleKind.CyberTerminal) tb.FontFamily = MonoFont;
            tb.TextWrapping = TextWrapping.Wrap;
            tb.VerticalAlignment = VerticalAlignment.Center;
            tb.SetResourceReference(TextBlock.ForegroundProperty, brushKey ?? "Bd.Text");
            return tb;
        }

        public static TextBlock Muted(string text)
        {
            return Text(text, 12, CurrentKind == SkinStyleKind.ModernGlass ? FontWeights.Normal : FontWeights.SemiBold, "Bd.Muted");
        }

        public static Border DitherDivider(Thickness margin)
        {
            Border b = new Border();
            SkinStyleKind k = CurrentKind;
            b.Height = k == SkinStyleKind.ModernGlass ? 1 : (k == SkinStyleKind.CyberTerminal ? 1 : (k == SkinStyleKind.AnimeDiary ? 2 : 4));
            b.Margin = margin;
            b.SnapsToDevicePixels = true;
            b.SetResourceReference(Border.BackgroundProperty, "Bd.DitherBrush");
            return b;
        }

        public static Path Star(double size, Brush fill)
        {
            Path p = new Path();
            p.Data = Geometry.Parse(ThemeManager.StarGeometry);
            p.Stretch = Stretch.Uniform;
            p.Width = size;
            p.Height = size;
            p.Fill = fill;
            p.SnapsToDevicePixels = true;
            p.IsHitTestVisible = false;
            return p;
        }

        public static Path StarRes(double size, string brushKey)
        {
            Path p = Star(size, null);
            p.SetResourceReference(Shape.FillProperty, brushKey);
            return p;
        }

        public static Button Btn(string text, string kind)
        {
            Button b = new Button();
            b.Content = text;
            if (kind == "primary") b.Style = StyleOf("Bd.PrimaryButton");
            else if (kind == "danger") b.Style = StyleOf("Bd.DangerButton");
            if (CurrentKind == SkinStyleKind.CyberTerminal) b.FontFamily = MonoFont;
            b.Margin = new Thickness(0, 0, 8, 0);
            return b;
        }

        public static Button IconBtn(string iconKey, string text, string kind)
        {
            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal };
            if (CurrentKind == SkinStyleKind.PixelStage)
            {
                Image ico = PixelArt.Icon(iconKey, 14, 14);
                ico.Margin = new Thickness(0, 0, 6, 0);
                ico.VerticalAlignment = VerticalAlignment.Center;
                sp.Children.Add(ico);
            }
            else
            {
                TextBlock glyph = new TextBlock
                {
                    Text = GlyphForIcon(iconKey),
                    FontSize = 12,
                    Margin = new Thickness(0, 0, 5, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                sp.Children.Add(glyph);
            }
            TextBlock tb = new TextBlock { Text = text ?? "", VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(tb);
            Button b = Btn("", kind);
            b.Content = sp;
            return b;
        }

        public static string GlyphForIcon(string iconKey)
        {
            if (CurrentKind == SkinStyleKind.CyberTerminal)
            {
                switch (iconKey)
                {
                    case "overview": return "[01]";
                    case "qqlogin": return "[02]";
                    case "traces": return "[03]";
                    case "memory": return "[04]";
                    case "collections": return "[05]";
                    case "persona": return "[06]";
                    case "settings": return "[07]";
                    case "simulator": return "[08]";
                    case "refresh": return "↻";
                    case "shield": return "◈";
                    case "mute": return "⊘";
                    case "moon": return "☾";
                    case "star": return "✦";
                    case "globe": return "⊞";
                    case "pen": return "✎";
                    default: return "▸";
                }
            }
            if (CurrentKind == SkinStyleKind.AnimeDiary)
            {
                switch (iconKey)
                {
                    case "overview": return "✿";
                    case "qqlogin": return "♡";
                    case "traces": return "✦";
                    case "memory": return "♪";
                    case "collections": return "▤";
                    case "persona": return "★";
                    case "settings": return "❀";
                    case "simulator": return "◈";
                    case "refresh": return "↻";
                    case "shield": return "♡";
                    case "mute": return "♪";
                    case "moon": return "☾";
                    case "star": return "★";
                    case "globe": return "✦";
                    case "pen": return "✎";
                    default: return "✿";
                }
            }
            switch (iconKey)
            {
                case "overview": return "◉";
                case "qqlogin": return "◈";
                case "traces": return "◇";
                case "memory": return "❖";
                case "collections": return "▤";
                case "persona": return "✦";
                case "settings": return "⚙";
                case "simulator": return "▷";
                case "refresh": return "↻";
                case "shield": return "✓";
                case "mute": return "♪";
                case "moon": return "☾";
                case "star": return "✦";
                case "globe": return "↗";
                case "pen": return "✎";
                default: return "•";
            }
        }

        public static Button SmallBtn(string text, string kind)
        {
            Button b = Btn(text, kind);
            b.Padding = new Thickness(10, 4, 10, 4);
            b.FontSize = 11.5;
            return b;
        }

        // Wraps content inside the active architecture's signature frame:
        // - ModernGlass:   14px smooth frosted border + soft ambient blur shadow
        // - AnimeDiary:    18px pastel sticker frame + warm rose drop shadow
        // - CyberTerminal: 0px Mecha HUD wireframe + 4 glowing L-shaped tactical corner brackets [⌜ ⌟]
        // - PixelStage:    12x12 stepped 9-slice RPG pixel window frame with 4 corner pixel gems
        public static Grid PixelFrame(UIElement innerContent, Color rimColor, Color gemColor, string fillBrushKey, Thickness padding)
        {
            SkinStyleKind k = CurrentKind;
            ThemeTokens tok = ThemeManager.Current;

            if (k == SkinStyleKind.ModernGlass)
            {
                Grid host = new Grid();
                Border card = new Border
                {
                    CornerRadius = new CornerRadius(tok.CardRadius),
                    BorderThickness = new Thickness(1),
                    Padding = padding,
                    Child = innerContent,
                    Effect = new DropShadowEffect
                    {
                        Color = tok.IsDark ? Colors.Black : BandColors.Hex("#0F172A"),
                        BlurRadius = tok.IsDark ? 22 : 18,
                        ShadowDepth = 4,
                        Direction = 270,
                        Opacity = tok.IsDark ? 0.34 : 0.08
                    }
                };
                card.SetResourceReference(Border.BackgroundProperty, fillBrushKey ?? "Bd.Card");
                card.SetResourceReference(Border.BorderBrushProperty, "Bd.Border");
                host.Children.Add(card);
                return host;
            }

            if (k == SkinStyleKind.AnimeDiary)
            {
                Grid host = new Grid();
                Border card = new Border
                {
                    CornerRadius = new CornerRadius(tok.CardRadius),
                    BorderThickness = new Thickness(2),
                    BorderBrush = ThemeManager.Brush(ThemeManager.WithAlpha(gemColor, 130)),
                    Padding = padding,
                    Child = innerContent,
                    Effect = new DropShadowEffect
                    {
                        Color = BandColors.Hex("#EC5F94"),
                        BlurRadius = 16,
                        ShadowDepth = 3,
                        Direction = 280,
                        Opacity = 0.16
                    }
                };
                card.SetResourceReference(Border.BackgroundProperty, fillBrushKey ?? "Bd.Card");
                host.Children.Add(card);
                return host;
            }

            if (k == SkinStyleKind.CyberTerminal)
            {
                Grid host = new Grid { SnapsToDevicePixels = true };
                Border baseBox = new Border
                {
                    BorderThickness = new Thickness(1),
                    Padding = padding,
                    Child = innerContent
                };
                baseBox.SetResourceReference(Border.BackgroundProperty, fillBrushKey ?? "Bd.Card");
                baseBox.SetResourceReference(Border.BorderBrushProperty, "Bd.Border");
                host.Children.Add(baseBox);

                // Top glowing laser accent segment
                Border topLaser = new Border
                {
                    Height = 2,
                    Width = 56,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top,
                    Background = ThemeManager.Brush(gemColor),
                    IsHitTestVisible = false
                };
                host.Children.Add(topLaser);

                // 4 Glowing Mecha HUD Corner Reticles (⌜ ⌝ ⌞ ⌟)
                Brush br = ThemeManager.Brush(tok.Primary);
                host.Children.Add(MakeHudBracket(br, true, true));
                host.Children.Add(MakeHudBracket(br, false, true));
                host.Children.Add(MakeHudBracket(br, true, false));
                host.Children.Add(MakeHudBracket(br, false, false));
                return host;
            }

            // PixelStage: Authentic 12x12 stepped 9-slice RPG pixel window frame
            Grid outer = new Grid { SnapsToDevicePixels = true };
            Border shadow = new Border { Margin = new Thickness(4, 5, -4, -5) };
            shadow.SetResourceReference(Border.BackgroundProperty, "Bd.ShadowBrush");
            outer.Children.Add(shadow);

            Border ink = new Border { BorderThickness = new Thickness(2) };
            ink.SetResourceReference(Border.BorderBrushProperty, "Bd.Ink");

            Border rim = new Border
            {
                BorderThickness = new Thickness(2),
                BorderBrush = ThemeManager.Brush(rimColor)
            };
            rim.SetResourceReference(Border.BackgroundProperty, fillBrushKey ?? "Bd.Card");

            Grid bodyHost = new Grid();
            Border hiBevel = new Border { BorderThickness = new Thickness(2, 2, 0, 0), IsHitTestVisible = false, Opacity = 0.7 };
            hiBevel.SetResourceReference(Border.BorderBrushProperty, "Bd.KeyHi");
            bodyHost.Children.Add(hiBevel);
            Border loBevel = new Border { BorderThickness = new Thickness(0, 0, 2, 2), IsHitTestVisible = false, Opacity = 0.85 };
            loBevel.SetResourceReference(Border.BorderBrushProperty, "Bd.KeyLo");
            bodyHost.Children.Add(loBevel);

            Border pad = new Border { Padding = padding, Child = innerContent };
            bodyHost.Children.Add(pad);

            Brush gemB = ThemeManager.Brush(gemColor);
            bodyHost.Children.Add(MakeCornerGem(gemB, HorizontalAlignment.Left, VerticalAlignment.Top));
            bodyHost.Children.Add(MakeCornerGem(gemB, HorizontalAlignment.Right, VerticalAlignment.Top));
            bodyHost.Children.Add(MakeCornerGem(gemB, HorizontalAlignment.Left, VerticalAlignment.Bottom));
            bodyHost.Children.Add(MakeCornerGem(gemB, HorizontalAlignment.Right, VerticalAlignment.Bottom));

            rim.Child = bodyHost;
            ink.Child = rim;
            outer.Children.Add(ink);
            return outer;
        }

        private static Border MakeHudBracket(Brush stroke, bool left, bool top)
        {
            Border b = new Border
            {
                Width = 10,
                Height = 10,
                BorderBrush = stroke,
                BorderThickness = new Thickness(left ? 2 : 0, top ? 2 : 0, left ? 0 : 2, top ? 0 : 2),
                HorizontalAlignment = left ? HorizontalAlignment.Left : HorizontalAlignment.Right,
                VerticalAlignment = top ? VerticalAlignment.Top : VerticalAlignment.Bottom,
                IsHitTestVisible = false
            };
            return b;
        }

        private static Border MakeCornerGem(Brush fill, HorizontalAlignment ha, VerticalAlignment va)
        {
            return new Border
            {
                Width = 4,
                Height = 4,
                Background = fill,
                HorizontalAlignment = ha,
                VerticalAlignment = va,
                IsHitTestVisible = false
            };
        }

        public static FrameworkElement Card(string title, Color band, UIElement body, UIElement headerRight)
        {
            TextBlock unused;
            return CardOut(out unused, title, band, body, headerRight);
        }

        public static FrameworkElement CardOut(out TextBlock titleBlock, string title, Color band, UIElement body, UIElement headerRight)
        {
            titleBlock = null;
            SkinStyleKind k = CurrentKind;
            StackPanel sp = new StackPanel();
            if (!string.IsNullOrEmpty(title) || headerRight != null)
            {
                StackPanel hdrWrap = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                DockPanel hdr = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 0, 0, 8) };
                if (headerRight != null)
                {
                    FrameworkElement hr = headerRight as FrameworkElement;
                    if (hr != null) hr.Margin = new Thickness(8, 0, 0, 0);
                    DockPanel.SetDock(headerRight, Dock.Right);
                    hdr.Children.Add(headerRight);
                }
                StackPanel left = new StackPanel { Orientation = Orientation.Horizontal };
                if (k == SkinStyleKind.ModernGlass)
                {
                    Border pillDot = new Border
                    {
                        Width = 8,
                        Height = 8,
                        CornerRadius = new CornerRadius(4),
                        Background = ThemeManager.Brush(band),
                        Margin = new Thickness(0, 0, 9, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    left.Children.Add(pillDot);
                }
                else if (k == SkinStyleKind.AnimeDiary)
                {
                    Border candy = new Border
                    {
                        CornerRadius = new CornerRadius(8),
                        Background = ThemeManager.Brush(ThemeManager.WithAlpha(band, 45)),
                        Padding = new Thickness(6, 1, 6, 1),
                        Margin = new Thickness(0, 0, 8, 0),
                        VerticalAlignment = VerticalAlignment.Center,
                        Child = new TextBlock { Text = "✿", FontSize = 11, Foreground = ThemeManager.Brush(ThemeManager.Current.Primary), FontWeight = FontWeights.Bold }
                    };
                    left.Children.Add(candy);
                }
                else if (k == SkinStyleKind.CyberTerminal)
                {
                    TextBlock tag = new TextBlock
                    {
                        Text = "//",
                        FontFamily = MonoFont,
                        FontWeight = FontWeights.Black,
                        Foreground = ThemeManager.Brush(band),
                        Margin = new Thickness(0, 0, 7, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    left.Children.Add(tag);
                }
                else
                {
                    Image starIco = PixelArt.Icon("star", 13, 13);
                    starIco.Margin = new Thickness(0, 0, 7, 0);
                    starIco.VerticalAlignment = VerticalAlignment.Center;
                    left.Children.Add(starIco);
                    Border pip = new Border { Width = 4, Height = 14, Background = ThemeManager.Brush(band), Margin = new Thickness(0, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center };
                    left.Children.Add(pip);
                }

                TextBlock t = Text(title ?? "", k == SkinStyleKind.ModernGlass ? 14 : 13.5, k == SkinStyleKind.ModernGlass ? FontWeights.Bold : FontWeights.Black, "Bd.Text");
                t.TextWrapping = TextWrapping.Wrap;
                t.MaxWidth = 880;
                titleBlock = t;
                left.Children.Add(t);
                hdr.Children.Add(left);
                hdrWrap.Children.Add(hdr);

                hdrWrap.Children.Add(DitherDivider(new Thickness(0)));
                sp.Children.Add(hdrWrap);
            }
            sp.Children.Add(body);

            Color rim = ThemeManager.Current.BorderStrong;
            Thickness pad = k == SkinStyleKind.ModernGlass ? new Thickness(18, 15, 18, 16)
                : (k == SkinStyleKind.AnimeDiary ? new Thickness(18, 14, 18, 16) : new Thickness(14, 12, 14, 14));
            Grid framed = PixelFrame(sp, rim, band, "Bd.Card", pad);
            framed.Margin = new Thickness(0, 0, 4, 16);
            return framed;
        }

        public static FrameworkElement Ticket(out TextBlock valueBlock, string label, Color band)
        {
            TextBlock unusedLbl;
            return TicketOut(out valueBlock, out unusedLbl, label, band);
        }

        public static FrameworkElement TicketOut(out TextBlock valueBlock, out TextBlock labelBlock, string label, Color band)
        {
            SkinStyleKind k = CurrentKind;
            Grid inner = new Grid();
            if (k == SkinStyleKind.PixelStage || k == SkinStyleKind.CyberTerminal)
            {
                inner.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(3) });
                inner.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                inner.Children.Add(new Border { Background = ThemeManager.Brush(band) });
            }

            StackPanel txt = new StackPanel { Margin = new Thickness(12, 9, 12, 9) };
            valueBlock = Text("-", 22, FontWeights.Black, "Bd.Text");
            if (k == SkinStyleKind.PixelStage || k == SkinStyleKind.CyberTerminal) valueBlock.FontFamily = MonoFont;
            valueBlock.TextWrapping = TextWrapping.NoWrap;
            valueBlock.TextTrimming = TextTrimming.CharacterEllipsis;
            txt.Children.Add(valueBlock);

            StackPanel lblRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 7) };
            if (k == SkinStyleKind.PixelStage)
            {
                Image st = PixelArt.Icon("star", 10, 10);
                st.Margin = new Thickness(0, 0, 5, 0);
                lblRow.Children.Add(st);
            }
            else if (k == SkinStyleKind.AnimeDiary)
            {
                lblRow.Children.Add(new TextBlock { Text = "♡ ", FontSize = 11, Foreground = ThemeManager.Brush(band), VerticalAlignment = VerticalAlignment.Center });
            }
            labelBlock = Text(label, 11.5, FontWeights.SemiBold, "Bd.Muted");
            labelBlock.TextWrapping = TextWrapping.NoWrap;
            labelBlock.TextTrimming = TextTrimming.CharacterEllipsis;
            lblRow.Children.Add(labelBlock);
            txt.Children.Add(lblRow);

            if (k == SkinStyleKind.ModernGlass || k == SkinStyleKind.AnimeDiary)
            {
                // Smooth rounded modern progress pill
                Border track = new Border
                {
                    Height = 5,
                    CornerRadius = new CornerRadius(3),
                    HorizontalAlignment = HorizontalAlignment.Stretch
                };
                track.SetResourceReference(Border.BackgroundProperty, "Bd.BarTrack");
                Border bar = new Border
                {
                    Height = 5,
                    CornerRadius = new CornerRadius(3),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Width = 96,
                    Background = ThemeManager.Brush(band)
                };
                track.Child = bar;
                txt.Children.Add(track);
            }
            else
            {
                // 10-pip discrete gauge for CyberTerminal & PixelStage
                Grid mini = new Grid { Height = 5 };
                for (int i = 0; i < 10; i++)
                {
                    mini.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    Border pip = new Border
                    {
                        Margin = new Thickness(0, 0, i == 9 ? 0 : 2, 0),
                        Background = ThemeManager.Brush(i < 7 ? band : ThemeManager.WithAlpha(band, 65))
                    };
                    Grid.SetColumn(pip, i);
                    mini.Children.Add(pip);
                }
                txt.Children.Add(mini);
            }

            if (inner.ColumnDefinitions.Count > 1) Grid.SetColumn(txt, 1);
            inner.Children.Add(txt);

            Grid framed = PixelFrame(inner, ThemeManager.Current.BorderStrong, band, "Bd.Card", new Thickness(2));
            framed.Margin = new Thickness(0, 0, 12, 12);
            return framed;
        }

        public static Border Chip(string text, Color c)
        {
            SkinStyleKind k = CurrentKind;
            Color fg = c;
            if (!ThemeManager.Current.IsDark)
            {
                int lum = (c.R * 299 + c.G * 587 + c.B * 114) / 1000;
                if (lum > 145)
                {
                    fg = Color.FromRgb((byte)(c.R * 0.55), (byte)(c.G * 0.48), (byte)(c.B * 0.58));
                }
            }
            Border b = new Border();
            b.CornerRadius = new CornerRadius(k == SkinStyleKind.ModernGlass ? 6 : (k == SkinStyleKind.AnimeDiary ? 10 : 0));
            b.Padding = new Thickness(8, 2, 8, 2);
            b.Margin = new Thickness(0, 0, 6, 4);
            b.BorderThickness = new Thickness(1);
            if (k == SkinStyleKind.ModernGlass || k == SkinStyleKind.AnimeDiary)
            {
                b.Background = ThemeManager.Brush(ThemeManager.WithAlpha(fg, (byte)(ThemeManager.Current.IsDark ? 32 : 24)));
                b.BorderBrush = ThemeManager.Brush(ThemeManager.WithAlpha(fg, 95));
            }
            else
            {
                b.SetResourceReference(Border.BackgroundProperty, "Bd.BarTrack");
                b.BorderBrush = ThemeManager.Brush(fg);
            }
            b.SnapsToDevicePixels = true;
            b.VerticalAlignment = VerticalAlignment.Center;
            TextBlock t = new TextBlock();
            t.Text = text ?? "";
            if (k == SkinStyleKind.PixelStage || k == SkinStyleKind.CyberTerminal) t.FontFamily = MonoFont;
            t.FontSize = 10.5;
            t.FontWeight = FontWeights.Bold;
            t.Foreground = ThemeManager.Brush(fg);
            b.Child = t;
            return b;
        }

        public static Color Tone(string tone)
        {
            ThemeTokens t = ThemeManager.Current;
            switch (tone)
            {
                case "good": return t.Good;
                case "warn": return t.Warn;
                case "bad": return t.Bad;
                case "info": return t.Info;
                case "star": return t.Star;
                case "muted": return t.Muted;
                case "roselia": return t.RoseliaText;
                default: return t.Primary;
            }
        }

        public static Border ToneChip(string text, string tone)
        {
            return Chip(text, Tone(tone));
        }

        public static Border Avatar(string text, Color c, double size)
        {
            SkinStyleKind k = CurrentKind;
            Border b = new Border();
            b.Width = size;
            b.Height = size;
            b.CornerRadius = new CornerRadius(k == SkinStyleKind.AnimeDiary ? size / 2.0 : (k == SkinStyleKind.ModernGlass ? 8 : 0));
            b.Background = ThemeManager.Brush(c);
            b.BorderThickness = new Thickness(k == SkinStyleKind.PixelStage ? 2 : 1);
            b.SetResourceReference(Border.BorderBrushProperty, k == SkinStyleKind.PixelStage ? "Bd.Ink" : "Bd.Border");
            b.Margin = new Thickness(0, 0, 9, 0);
            b.SnapsToDevicePixels = true;
            b.VerticalAlignment = VerticalAlignment.Center;
            TextBlock t = new TextBlock();
            t.Text = string.IsNullOrEmpty(text) ? "?" : text.Substring(0, 1);
            t.Foreground = ThemeManager.Brush(BandColors.Hex("#0B1020"));
            if (k == SkinStyleKind.PixelStage || k == SkinStyleKind.CyberTerminal) t.FontFamily = MonoFont;
            t.FontWeight = FontWeights.Black;
            t.FontSize = size * 0.44;
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.VerticalAlignment = VerticalAlignment.Center;
            b.Child = t;
            return b;
        }

        public static TextBlock Stars(double score)
        {
            int n = (int)Math.Max(0, Math.Min(5, Math.Round(score / 20.0)));
            TextBlock tb = new TextBlock();
            tb.FontFamily = MonoFont;
            tb.FontSize = 12.5;
            System.Windows.Documents.Run on = new System.Windows.Documents.Run(new string('★', n));
            on.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "Bd.Star");
            System.Windows.Documents.Run off = new System.Windows.Documents.Run(new string('★', 5 - n));
            off.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "Bd.Border");
            tb.Inlines.Add(on);
            tb.Inlines.Add(off);
            return tb;
        }

        public static Border Lamp(Color c, double size)
        {
            SkinStyleKind k = CurrentKind;
            Border b = new Border
            {
                Width = size,
                Height = size,
                CornerRadius = new CornerRadius((k == SkinStyleKind.ModernGlass || k == SkinStyleKind.AnimeDiary) ? size / 2.0 : 0),
                Background = ThemeManager.Brush(c),
                BorderThickness = new Thickness(k == SkinStyleKind.PixelStage ? 1 : 0),
                SnapsToDevicePixels = true,
                VerticalAlignment = VerticalAlignment.Center
            };
            if (k == SkinStyleKind.PixelStage) b.SetResourceReference(Border.BorderBrushProperty, "Bd.Ink");
            return b;
        }

        public static Ellipse Dot(Color c, double size)
        {
            Ellipse e = new Ellipse();
            e.Width = size;
            e.Height = size;
            e.Fill = ThemeManager.Brush(c);
            e.VerticalAlignment = VerticalAlignment.Center;
            return e;
        }

        public static FrameworkElement Field(string label, UIElement input)
        {
            TextBlock unused;
            return FieldOut(out unused, label, input);
        }

        public static FrameworkElement FieldOut(out TextBlock labelBlock, string label, UIElement input)
        {
            StackPanel sp = new StackPanel();
            sp.Margin = new Thickness(0, 0, 12, 10);
            labelBlock = Muted(label);
            labelBlock.Margin = new Thickness(0, 0, 0, 5);
            sp.Children.Add(labelBlock);
            sp.Children.Add(input);
            return sp;
        }

        public static TextBox Input(string initial, double width)
        {
            TextBox tb = new TextBox();
            tb.Text = initial ?? "";
            if (CurrentKind == SkinStyleKind.CyberTerminal) tb.FontFamily = MonoFont;
            if (width > 0) tb.Width = width;
            return tb;
        }

        public static TextBox Mono(double minHeight, bool readOnly)
        {
            TextBox tb = new TextBox();
            tb.MinHeight = minHeight;
            tb.AcceptsReturn = true;
            tb.TextWrapping = TextWrapping.Wrap;
            tb.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            tb.IsReadOnly = readOnly;
            tb.FontFamily = MonoFont;
            tb.FontSize = 12;
            tb.Padding = new Thickness(10, 8, 10, 8);
            if (readOnly)
            {
                tb.SetResourceReference(TextBox.BackgroundProperty, "Bd.Code");
                tb.SetResourceReference(TextBox.ForegroundProperty, "Bd.CodeText");
            }
            return tb;
        }

        public static ComboBox Combo(double width, bool editable, string[] items)
        {
            ComboBox cb = new ComboBox();
            if (width > 0) cb.Width = width;
            cb.IsEditable = editable;
            if (CurrentKind == SkinStyleKind.CyberTerminal) cb.FontFamily = MonoFont;
            if (items != null)
            {
                for (int i = 0; i < items.Length; i++) cb.Items.Add(items[i]);
            }
            return cb;
        }

        public static WrapPanel Row()
        {
            return new WrapPanel { Orientation = Orientation.Horizontal };
        }

        public static Grid Columns(UIElement left, UIElement right, double leftStar, double rightStar)
        {
            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(leftStar, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(rightStar, GridUnitType.Star) });
            Grid.SetColumn(left, 0);
            Grid.SetColumn(right, 2);
            g.Children.Add(left);
            g.Children.Add(right);
            return g;
        }

        public static ScrollViewer Scroll(UIElement content)
        {
            ScrollViewer sv = new ScrollViewer();
            sv.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            sv.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            sv.Padding = new Thickness(0, 0, 8, 0);
            sv.Content = content;
            return sv;
        }

        public static FrameworkElement PageTitle(string title, string sub, Color band, string iconKey = null)
        {
            TextBlock unused;
            return PageTitleOut(out unused, title, sub, band, iconKey);
        }

        public static FrameworkElement PageTitleOut(out TextBlock titleBlock, string title, string sub, Color band, string iconKey = null)
        {
            SkinStyleKind k = CurrentKind;
            StackPanel wrap = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };

            if (k == SkinStyleKind.PixelStage)
            {
                Image ico = PixelArt.Icon(string.IsNullOrEmpty(iconKey) ? "star" : iconKey, 20, 20);
                ico.Margin = new Thickness(0, 0, 9, 0);
                ico.VerticalAlignment = VerticalAlignment.Center;
                sp.Children.Add(ico);
            }
            else if (k == SkinStyleKind.ModernGlass)
            {
                Border bar = new Border
                {
                    Width = 4,
                    Height = 18,
                    CornerRadius = new CornerRadius(2),
                    Background = ThemeManager.Brush(band),
                    Margin = new Thickness(0, 0, 10, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                sp.Children.Add(bar);
            }
            else if (k == SkinStyleKind.AnimeDiary)
            {
                Border badge = new Border
                {
                    CornerRadius = new CornerRadius(10),
                    Background = ThemeManager.Brush(ThemeManager.WithAlpha(band, 45)),
                    Padding = new Thickness(8, 2, 8, 2),
                    Margin = new Thickness(0, 0, 9, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = new TextBlock { Text = GlyphForIcon(iconKey), FontSize = 13, Foreground = ThemeManager.Brush(ThemeManager.Current.Primary), FontWeight = FontWeights.Bold }
                };
                sp.Children.Add(badge);
            }
            else
            {
                TextBlock pfx = new TextBlock
                {
                    Text = ">>",
                    FontFamily = MonoFont,
                    FontSize = 16,
                    FontWeight = FontWeights.Black,
                    Foreground = ThemeManager.Brush(band),
                    Margin = new Thickness(0, 0, 9, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                sp.Children.Add(pfx);
            }

            titleBlock = Text(title, k == SkinStyleKind.ModernGlass ? 18 : 17.5, k == SkinStyleKind.ModernGlass ? FontWeights.Bold : FontWeights.Black, "Bd.Text");
            titleBlock.TextWrapping = TextWrapping.NoWrap;
            titleBlock.VerticalAlignment = VerticalAlignment.Center;
            sp.Children.Add(titleBlock);

            if (k == SkinStyleKind.PixelStage || k == SkinStyleKind.CyberTerminal)
            {
                string tagText;
                if (k == SkinStyleKind.CyberTerminal)
                {
                    tagText = "// " + CyberSubForIcon(iconKey, sub);
                }
                else
                {
                    tagText = (sub ?? "").ToUpperInvariant();
                }
                Border subPlate = Chip(tagText, band);
                subPlate.Margin = new Thickness(12, 0, 0, 0);
                sp.Children.Add(subPlate);
            }

            wrap.Children.Add(sp);
            wrap.Children.Add(DitherDivider(new Thickness(0)));
            return wrap;
        }

        private static string CyberSubForIcon(string iconKey, string fallback)
        {
            switch (iconKey)
            {
                case "overview": return "SYS.TELEMETRY";
                case "qqlogin": return "AUTH.GATEWAY";
                case "traces": return "NEURAL.TRACES";
                case "memory": return "MEM.MATRIX";
                case "persona": return "PERSONA.CORE";
                case "settings": return "NODE.CONFIG";
                case "simulator": return "CTX.SANDBOX";
                default: return (fallback ?? "ONLINE").ToUpperInvariant();
            }
        }

        public static Border Well(UIElement child)
        {
            SkinStyleKind k = CurrentKind;
            Border b = new Border();
            b.CornerRadius = new CornerRadius(ThemeManager.Current.WellRadius);
            b.BorderThickness = new Thickness(k == SkinStyleKind.ModernGlass || k == SkinStyleKind.CyberTerminal ? 1 : 1.5);
            b.Padding = new Thickness(12, 9, 12, 9);
            b.Margin = new Thickness(0, 0, 0, 8);
            b.SnapsToDevicePixels = true;
            b.SetResourceReference(Border.BackgroundProperty, "Bd.Card2");
            b.SetResourceReference(Border.BorderBrushProperty, "Bd.Border");
            b.Child = child;
            return b;
        }

        public static Border Collapsible(string title, string meta, Color dot, string body, bool expanded)
        {
            StackPanel sp = new StackPanel();
            DockPanel head = new DockPanel { Background = Brushes.Transparent, Cursor = Cursors.Hand };
            TextBlock m = Muted(meta ?? "");
            m.FontFamily = MonoFont;
            DockPanel.SetDock(m, Dock.Right);
            head.Children.Add(m);
            StackPanel left = new StackPanel { Orientation = Orientation.Horizontal };
            Border pip = Lamp(dot, 8);
            pip.Margin = new Thickness(0, 0, 7, 0);
            left.Children.Add(pip);
            TextBlock tt = Text(title, 12, FontWeights.Bold, "Bd.Text");
            tt.FontFamily = MonoFont;
            left.Children.Add(tt);
            head.Children.Add(left);
            sp.Children.Add(head);

            TextBox content = Mono(0, true);
            content.Text = body ?? "";
            content.MaxHeight = 320;
            content.Margin = new Thickness(0, 8, 0, 0);
            content.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
            sp.Children.Add(content);
            head.MouseLeftButtonUp += delegate
            {
                content.Visibility = content.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
            };
            return Well(sp);
        }

        public static FrameworkElement Bubble(string who, string text, bool outgoing)
        {
            SkinStyleKind k = CurrentKind;
            StackPanel inner = new StackPanel();
            DockPanel hdr = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            if (k == SkinStyleKind.PixelStage)
            {
                Image plate = PixelArt.Icon(outgoing ? "badgeLv999" : "badgeStage", 74, 13);
                DockPanel.SetDock(plate, Dock.Right);
                hdr.Children.Add(plate);
            }
            TextBlock w = Text(who ?? "", 11.5, FontWeights.Bold, "Bd.Text");
            if (k == SkinStyleKind.PixelStage || k == SkinStyleKind.CyberTerminal) w.FontFamily = MonoFont;
            hdr.Children.Add(w);

            Border hdrBox = new Border
            {
                Padding = new Thickness(10, 5, 10, 5),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Child = hdr
            };
            hdrBox.SetResourceReference(Border.BackgroundProperty, "Bd.DialogHdr");
            hdrBox.SetResourceReference(Border.BorderBrushProperty, "Bd.Border");
            inner.Children.Add(hdrBox);

            TextBlock t = Text(text ?? "", 12.5, FontWeights.Normal, "Bd.Text");
            t.Margin = new Thickness(11, 8, 11, 10);
            inner.Children.Add(t);

            Color rim = outgoing ? ThemeManager.Current.Primary : ThemeManager.Current.Primary2;
            Grid framed = PixelFrame(inner, rim, rim, "Bd.Card2", new Thickness(0));

            StackPanel wrap = new StackPanel
            {
                Margin = new Thickness(outgoing ? 70 : 0, 0, outgoing ? 0 : 70, 10),
                HorizontalAlignment = outgoing ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                MinWidth = 240
            };
            wrap.Children.Add(framed);
            if (outgoing && k == SkinStyleKind.PixelStage)
            {
                Image tail = PixelArt.Icon("tail", 20, 12);
                tail.HorizontalAlignment = HorizontalAlignment.Right;
                tail.Margin = new Thickness(0, -2, 18, 0);
                wrap.Children.Add(tail);
            }
            return wrap;
        }
    }

    // Adaptive Progress / Voltage Bar: smooth rounded bar in Modern/Anime, 20-segment discrete bar in Cyber/Pixel!
    internal sealed class PenlightBar : Border
    {
        private readonly Border[] _pips = new Border[20];
        private readonly Border _smoothFill;
        private readonly bool _isSegmented;
        private double _pct;

        public PenlightBar()
        {
            SkinStyleKind k = Ui.CurrentKind;
            _isSegmented = (k == SkinStyleKind.PixelStage || k == SkinStyleKind.CyberTerminal);
            Height = _isSegmented ? 16 : 9;
            CornerRadius = new CornerRadius(_isSegmented ? 0 : 5);
            BorderThickness = new Thickness(_isSegmented ? 1.5 : 1);
            Padding = new Thickness(_isSegmented ? 2 : 0);
            Margin = new Thickness(0, 6, 0, 10);
            SnapsToDevicePixels = true;
            SetResourceReference(BackgroundProperty, "Bd.BarTrack");
            SetResourceReference(BorderBrushProperty, _isSegmented ? "Bd.CardEdge" : "Bd.Border");

            if (_isSegmented)
            {
                Grid g = new Grid();
                for (int i = 0; i < 20; i++)
                {
                    g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    Border pip = new Border { Margin = new Thickness(0, 0, i == 19 ? 0 : 2, 0), SnapsToDevicePixels = true };
                    Grid.SetColumn(pip, i);
                    g.Children.Add(pip);
                    _pips[i] = pip;
                }
                Child = g;
            }
            else
            {
                Grid g = new Grid();
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100, GridUnitType.Star) });
                _smoothFill = new Border { CornerRadius = new CornerRadius(4) };
                _smoothFill.SetResourceReference(BackgroundProperty, "Bd.PenlightGrad");
                Grid.SetColumn(_smoothFill, 0);
                g.Children.Add(_smoothFill);
                Child = g;
            }
            SetPercent(0);
        }

        public void SetPercent(double pct)
        {
            _pct = Math.Max(0, Math.Min(100, pct));
            if (_isSegmented)
            {
                int filled = (int)Math.Round(_pct / 5.0);
                for (int i = 0; i < 20; i++)
                {
                    if (i < filled)
                    {
                        Color c = Ui.CurrentKind == SkinStyleKind.CyberTerminal
                            ? (i < 14 ? ThemeManager.Current.Primary2 : ThemeManager.Current.Primary)
                            : (i < 7 ? BandColors.Morfonica : (i < 14 ? BandColors.Roselia : BandColors.Popipa));
                        _pips[i].Background = ThemeManager.Brush(c);
                    }
                    else
                    {
                        _pips[i].SetResourceReference(BackgroundProperty, "Bd.PipEmpty");
                    }
                }
            }
            else
            {
                Grid g = Child as Grid;
                if (g != null && g.ColumnDefinitions.Count == 2)
                {
                    g.ColumnDefinitions[0].Width = new GridLength(_pct, GridUnitType.Star);
                    g.ColumnDefinitions[1].Width = new GridLength(Math.Max(0.01, 100.0 - _pct), GridUnitType.Star);
                }
            }
        }
    }

    internal sealed class UniformGridCompat : Grid
    {
        private readonly int _cols;
        private int _count;

        public UniformGridCompat(int cols)
        {
            _cols = Math.Max(1, cols);
            for (int i = 0; i < _cols; i++)
            {
                ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            }
        }

        public void AddChild(UIElement el)
        {
            int row = _count / _cols;
            int col = _count % _cols;
            while (RowDefinitions.Count <= row)
            {
                RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            }
            SetRow(el, row);
            SetColumn(el, col);
            Children.Add(el);
            _count++;
        }

        public void ClearAll()
        {
            Children.Clear();
            RowDefinitions.Clear();
            _count = 0;
        }
    }
}
