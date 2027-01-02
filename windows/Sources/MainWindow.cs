// Native Windows WPF "BanG Dream! Kira Kira Live Studio" main window + System Tray controller
// (AntigravityQQAgent.exe). Split into partial classes:
//   MainWindow.cs            shell, sidebar, topbar, tray, toast, confirm modal, theme switching
//   MainWindow.Overview.cs   KPI tickets, 5-layer self-check matrix, live event feed, diagnostics
//   MainWindow.QqLogin.cs    QR stage, quick-login account pills, joined-group whitelist, kernel logs
//   MainWindow.Traces.cs     trace list + structured thinking / prompt sections / tool calls
//   MainWindow.Memory.cs     5 memory sub-panels (core, facts, members, affinity, slang) + recall
//   MainWindow.Persona.cs    persona.md studio + backup rollback
//   MainWindow.Settings.cs   whitelist / models / social sliders / CUA toggles
//   MainWindow.Simulator.cs  0-token context sandbox with chat bubbles
// Compiles with Windows built-in .NET Framework 4.x csc.exe (C# 5, zero SDK / NuGet).

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using Path = System.Windows.Shapes.Path;

namespace AntigravityQQStudio
{
    public sealed partial class MainWindow : Window
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private static readonly string[] TabOrder = new string[] { "overview", "qqlogin", "traces", "memory", "collections", "persona", "settings", "simulator" };

        private readonly BackendClient _client;
        private readonly DispatcherTimer _pollTimer;
        private int _pollTick;
        private Forms.NotifyIcon _trayIcon;
        private Forms.ToolStripMenuItem _trayQqLine;
        private Forms.ToolStripMenuItem _trayModelLine;
        private Forms.ToolStripMenuItem _trayMuteBtn;
        private Forms.ToolStripMenuItem _trayCuaBtn;
        private Forms.ToolStripMenuItem _trayKeepAwakeBtn;
        private Forms.ToolStripMenuItem _trayUiModeBtn;
        private Forms.ToolStripMenuItem _trayThemeBtn;
        private bool _allowRealExit;

        // Simple / Detailed (简洁 / 详细) one-click UI mode state & registries
        private bool _isSimpleMode = true;
        private sealed class DualTextEntry
        {
            public TextBlock Block;
            public string Simple;
            public string Pro;
        }
        private readonly List<UIElement> _proOnlyViews = new List<UIElement>();
        private readonly List<UIElement> _simpleOnlyViews = new List<UIElement>();
        private readonly List<DualTextEntry> _dualTexts = new List<DualTextEntry>();
        private Button _uiModeBtn;
        private Image _uiModeIcon;
        private TextBlock _uiModeGlyph;
        private TextBlock _uiModeLabel;
        private ColumnDefinition _overviewGapCol;
        private ColumnDefinition _overviewDiagCol;
        private ColumnDefinition _personaGapCol;
        private ColumnDefinition _personaRightCol;
        private int _anonQuoteIdx;
        private static readonly string[] AnonQuotes = new string[]
        {
            "★ ANON TOKYO 运营中！今天也是 MyGO!!!!! 的 C 位吉他手千早爱音 ♪",
            "正在演奏《迷星叫》♪ 我的浅薄荷绿 ESP ULTRATONE Anon 超帅吧 ☆",
            "觉得参数太多看不懂的话，点右上角「简洁模式 / 详细模式」就能一键切换哦 ☆",
            "扫码登录再把群加进白名单，在群里 @我 就能随时聊天、看图、听语音啦 ♪",
            "有什么问题尽管交给爱音酱吧 ♪"
        };
        private static readonly string[] DiaryQuotes = new string[]
        {
            "喵呜～今天的手账页也贴好可爱贴纸啦 ✿",
            "咕噜咕噜…摸摸头好舒服喵 ♡",
            "右上角可以一键切换「简洁模式 / 详细模式」哦 ✿",
            "群里有新消息的时候，团子喵会乖乖帮你盯着哒 ♡"
        };
        private static readonly string[] CyberQuotes = new string[]
        {
            "[SYS.PING] 本地神经链路延迟 < 1ms · 战术矩阵全绿",
            "[RADAR] 正在监听 OneBot 逆向信道与四层认知记忆库...",
            "[HUD] 右上角可一键切换 SIMPLE / PRO 战术遥测视图",
            "[CORE] 零云端签名依赖 · 本地 NTQQ 内核直连稳定运行中"
        };

        private string _activeTab = "overview";
        private readonly Dictionary<string, Button> _navButtons = new Dictionary<string, Button>();
        private readonly Dictionary<string, TextBlock> _navLabels = new Dictionary<string, TextBlock>();
        private readonly Dictionary<string, Path> _navStars = new Dictionary<string, Path>();
        private readonly Dictionary<string, UIElement> _tabViews = new Dictionary<string, UIElement>();

        // Topbar & sidebar status widgets
        private ComboBox _chatKeyBox;
        private bool _suppressChatKeyChange;
        private Ellipse _dotQq;
        private TextBlock _lblQq;
        private Ellipse _dotWs;
        private TextBlock _lblWs;
        private Ellipse _dotModel;
        private TextBlock _lblModel;
        private Button _themeBtn;
        private Button _topMuteBtn;
        private Border _toastBanner;
        private TextBlock _toastText;
        private DispatcherTimer _toastTimer;

        // Confirm modal
        private Grid _modalLayer;
        private TextBlock _modalTitle;
        private TextBlock _modalMsg;
        private Button _modalOk;
        private TaskCompletionSource<bool> _modalTcs;

        // Animated companions & stage lights (each skin owns its own companion or pure clean chrome!)
        private readonly DispatcherTimer _spriteTimer;
        private int _spriteFrame;
        private Image _chibiSpriteImg;
        private TranslateTransform _mochiBobTransform;
        private Border _mochiEyeL;
        private Border _mochiEyeR;
        private RotateTransform _cyberRadarRotate;
        private Ellipse _cyberBlipDot;
        private Border _stageSkylineLayer;
        private Border _stageLightsLayer;
        private readonly Dictionary<string, TextBlock> _navArrows = new Dictionary<string, TextBlock>();
        private TextBlock _navTaskBadge;

        // Cached state flags for tray
        private bool _isGlobalMuted;
        private bool _isCuaEnabled;
        private bool _isKeepAwakeEnabled;
        private bool _wasQqOnlineOnce;
        private bool _autoLoginSwitchDone;
        private long _lastOfflineAlertMs;

        public MainWindow(BackendClient client, bool startMinimized)
        {
            _client = client;
            _isSimpleMode = ThemeManager.LoadSavedSimpleMode();
            ThemeManager.Install(ThemeManager.LoadSavedMode());

            Title = GetWindowTitleForSkin();
            Width = 1280;
            Height = 820;
            MinWidth = 1080;
            MinHeight = 660;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            SetResourceReference(BackgroundProperty, "Bd.Bg");
            SetResourceReference(ForegroundProperty, "Bd.Text");
            FontFamily = ThemeManager.Current.UseMonospaceUi ? Ui.MonoFont : Ui.SansFont;
            FontSize = 13;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;

            TryLoadWindowIcon();
            Content = BuildRootShell();
            InitSystemTray();
            UpdateWindowChromeForSkin();

            SourceInitialized += OnWindowSourceInitialized;
            Closing += OnWindowClosing;
            ThemeManager.ThemeChanged += OnThemeChanged;
            Microsoft.Win32.SystemEvents.UserPreferenceChanged += OnSystemPreferenceChanged;

            _pollTimer = new DispatcherTimer();
            _pollTimer.Interval = TimeSpan.FromSeconds(4);
            _pollTimer.Tick += async delegate
            {
                _pollTick++;
                await RefreshLiveStatusAsync(false);
                if (_activeTab == "traces" && _pollTick % 2 == 0) await LoadTracesAsync();
                else if (_activeTab == "memory" && _pollTick % 5 == 0) await LoadMemoryOverviewAsync(true);
                else if (_activeTab == "collections" && _pollTick % 6 == 0) await LoadCollectionsTabAsync();
            };

            Loaded += async delegate
            {
                if (startMinimized)
                {
                    Hide();
                }
                _spriteTimer.Start();
                ShowToast("正在连接本地 QQ Gateway 与无头内核...");
                await _client.EnsureLocalServicesAsync();
                await RefreshAllTabsAsync();
                await AutoRecoverNtqqOnLaunchAsync();
                _pollTimer.Start();
            };

            _spriteTimer = new DispatcherTimer();
            _spriteTimer.Interval = TimeSpan.FromMilliseconds(170);
            _spriteTimer.Tick += delegate
            {
                _spriteFrame = (_spriteFrame + 1) % PixelArt.ChibiFrames.Length;
                if (_chibiSpriteImg != null)
                {
                    _chibiSpriteImg.Source = PixelArt.Decode(PixelArt.ChibiFrames[_spriteFrame]);
                }
                if (_stageLightsLayer != null && ThemeManager.Current.IsDark)
                {
                    double[] tw = new double[] { 0.30, 0.55, 0.92, 0.65, 0.38, 0.85, 0.50, 0.72 };
                    _stageLightsLayer.Opacity = tw[_spriteFrame % tw.Length];
                }
                if (_mochiBobTransform != null)
                {
                    double[] bob = new double[] { 0, -1.5, -3.0, -1.5, 0, -1.0, -2.2, -0.8 };
                    _mochiBobTransform.Y = bob[_spriteFrame % bob.Length];
                    bool blink = (_spriteFrame == 3);
                    if (_mochiEyeL != null) _mochiEyeL.Height = blink ? 1.8 : 5.5;
                    if (_mochiEyeR != null) _mochiEyeR.Height = blink ? 1.8 : 5.5;
                }
                if (_cyberRadarRotate != null)
                {
                    _cyberRadarRotate.Angle = (_cyberRadarRotate.Angle + 36.0) % 360.0;
                    if (_cyberBlipDot != null)
                    {
                        double[] pulse = new double[] { 1.0, 0.75, 0.45, 0.30, 0.55, 0.85, 1.0, 0.65 };
                        _cyberBlipDot.Opacity = pulse[_spriteFrame % pulse.Length];
                    }
                }
            };
        }

        private static void Fire(Task t)
        {
            // Fire-and-forget helper (each async action already catches its own exceptions).
        }

        private void TryLoadWindowIcon()
        {
            try
            {
                string exePath = Process.GetCurrentProcess().MainModule.FileName;
                string icoPath = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(exePath), "AppIcon.ico");
                if (File.Exists(icoPath))
                {
                    BitmapImage bi = new BitmapImage();
                    bi.BeginInit();
                    bi.CacheOption = BitmapCacheOption.OnLoad;
                    bi.UriSource = new Uri(icoPath, UriKind.Absolute);
                    bi.EndInit();
                    bi.Freeze();
                    Icon = bi;
                }
            }
            catch { }
        }

        private static string GetWindowTitleForSkin()
        {
            SkinStyleKind sk = Ui.CurrentKind;
            if (sk == SkinStyleKind.PixelStage) return "Antigravity QQ Agent · 千早爱音 Starport Studio";
            if (sk == SkinStyleKind.AnimeDiary) return "Antigravity QQ Agent · 软萌猫咪手账屋";
            if (sk == SkinStyleKind.CyberTerminal) return "AGY // QQ-NODE :: TACTICAL TERMINAL";
            return "Antigravity QQ Agent · Modern Studio";
        }

        private static string GetTrayTooltipForSkin()
        {
            SkinStyleKind sk = Ui.CurrentKind;
            if (sk == SkinStyleKind.PixelStage) return "Antigravity QQ Agent · 千早爱音舞台";
            if (sk == SkinStyleKind.AnimeDiary) return "Antigravity QQ Agent · 软萌手账屋";
            if (sk == SkinStyleKind.CyberTerminal) return "AGY // QQ-NODE :: TACTICAL";
            return "Antigravity QQ Agent · Modern Studio";
        }

        private void UpdateWindowChromeForSkin()
        {
            Title = GetWindowTitleForSkin();
            if (_trayIcon != null)
            {
                _trayIcon.Text = GetTrayTooltipForSkin();
            }
            UpdateThemeWindowIcon();
        }

        private void UpdateThemeWindowIcon()
        {
            try
            {
                SkinStyleKind sk = Ui.CurrentKind;
                using (System.Drawing.Bitmap bmp = new System.Drawing.Bitmap(64, 64))
                {
                    using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(bmp))
                    {
                        g.Clear(System.Drawing.Color.Transparent);
                        if (sk == SkinStyleKind.PixelStage)
                        {
                            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
                            int s = 4;
                            System.Drawing.Brush ink = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(255, 9, 11, 27));
                            System.Drawing.Brush rim = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(255, 255, 122, 168));
                            System.Drawing.Brush fill = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(255, 25, 28, 54));
                            System.Drawing.Brush gem = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(255, 101, 248, 238));
                            System.Drawing.Brush gold = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(255, 255, 214, 92));
                            System.Drawing.Brush pink = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(255, 255, 107, 158));
                            g.FillRectangle(ink, 2 * s, 0, 12 * s, 16 * s);
                            g.FillRectangle(ink, 0, 2 * s, 16 * s, 12 * s);
                            g.FillRectangle(rim, 2 * s, s, 12 * s, 14 * s);
                            g.FillRectangle(rim, s, 2 * s, 14 * s, 12 * s);
                            g.FillRectangle(fill, 2 * s, 2 * s, 12 * s, 12 * s);
                            g.FillRectangle(gem, 2 * s, 2 * s, s, s);
                            g.FillRectangle(gem, 13 * s, 2 * s, s, s);
                            g.FillRectangle(gem, 2 * s, 13 * s, s, s);
                            g.FillRectangle(gem, 13 * s, 13 * s, s, s);
                            g.FillRectangle(gold, 7 * s, 4 * s, 2 * s, 8 * s);
                            g.FillRectangle(pink, 4 * s, 7 * s, 8 * s, 2 * s);
                            g.FillRectangle(gold, 5 * s, 5 * s, 6 * s, 6 * s);
                            g.FillRectangle(System.Drawing.Brushes.White, 7 * s, 7 * s, 2 * s, 2 * s);
                        }
                        else if (sk == SkinStyleKind.AnimeDiary)
                        {
                            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                            using (System.Drawing.Brush bg = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(255, 255, 232, 242)))
                            using (System.Drawing.Pen pen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(255, 255, 112, 166), 4f))
                            using (System.Drawing.Font f = new System.Drawing.Font("Segoe UI Symbol", 24f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Pixel))
                            using (System.Drawing.Brush fg = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(255, 255, 77, 141)))
                            {
                                g.FillEllipse(bg, 4, 4, 56, 56);
                                g.DrawEllipse(pen, 4, 4, 56, 56);
                                System.Drawing.StringFormat sf = new System.Drawing.StringFormat();
                                sf.Alignment = System.Drawing.StringAlignment.Center;
                                sf.LineAlignment = System.Drawing.StringAlignment.Center;
                                g.DrawString("✿", f, fg, new System.Drawing.RectangleF(0, 2, 64, 64), sf);
                            }
                        }
                        else if (sk == SkinStyleKind.CyberTerminal)
                        {
                            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                            using (System.Drawing.Brush bg = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(255, 6, 16, 24)))
                            using (System.Drawing.Pen pen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(255, 0, 240, 255), 3f))
                            using (System.Drawing.Font f = new System.Drawing.Font("Consolas", 22f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Pixel))
                            using (System.Drawing.Brush fg = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(255, 0, 255, 157)))
                            {
                                g.FillRectangle(bg, 4, 4, 56, 56);
                                g.DrawRectangle(pen, 4, 4, 56, 56);
                                System.Drawing.StringFormat sf = new System.Drawing.StringFormat();
                                sf.Alignment = System.Drawing.StringAlignment.Center;
                                sf.LineAlignment = System.Drawing.StringAlignment.Center;
                                g.DrawString(">_", f, fg, new System.Drawing.RectangleF(0, 0, 64, 64), sf);
                            }
                        }
                        else
                        {
                            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                            using (System.Drawing.Drawing2D.LinearGradientBrush lg = new System.Drawing.Drawing2D.LinearGradientBrush(
                                new System.Drawing.Rectangle(0, 0, 64, 64),
                                System.Drawing.Color.FromArgb(255, 79, 124, 255),
                                System.Drawing.Color.FromArgb(255, 139, 92, 246),
                                45f))
                            using (System.Drawing.Font f = new System.Drawing.Font("Segoe UI", 23f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Pixel))
                            {
                                g.FillEllipse(lg, 4, 4, 56, 56);
                                System.Drawing.StringFormat sf = new System.Drawing.StringFormat();
                                sf.Alignment = System.Drawing.StringAlignment.Center;
                                sf.LineAlignment = System.Drawing.StringAlignment.Center;
                                g.DrawString("AQ", f, System.Drawing.Brushes.White, new System.Drawing.RectangleF(0, 1, 64, 64), sf);
                            }
                        }
                    }
                    using (MemoryStream ms = new MemoryStream())
                    {
                        bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                        ms.Position = 0;
                        BitmapImage bi = new BitmapImage();
                        bi.BeginInit();
                        bi.CacheOption = BitmapCacheOption.OnLoad;
                        bi.StreamSource = ms;
                        bi.EndInit();
                        bi.Freeze();
                        Icon = bi;
                    }
                }
            }
            catch { }
        }

        private void OnWindowSourceInitialized(object sender, EventArgs e)
        {
            ApplyDwmTheme();
        }

        private void ApplyDwmTheme()
        {
            try
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                if (hwnd == IntPtr.Zero) return;
                ThemeTokens t = ThemeManager.Current;
                int useDark = t.IsDark ? 1 : 0;
                DwmSetWindowAttribute(hwnd, 20, ref useDark, sizeof(int));
                DwmSetWindowAttribute(hwnd, 19, ref useDark, sizeof(int));
                // Windows 11: tint caption bar to match the sidebar (COLORREF 0x00BBGGRR).
                int caption = t.Sidebar.R | (t.Sidebar.G << 8) | (t.Sidebar.B << 16);
                DwmSetWindowAttribute(hwnd, 35, ref caption, sizeof(int));
                int captionText = t.Text.R | (t.Text.G << 8) | (t.Text.B << 16);
                DwmSetWindowAttribute(hwnd, 36, ref captionText, sizeof(int));
            }
            catch { }
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            RebuildShellPreservingState();
        }

        private void RebuildShellPreservingState()
        {
            string prevTab = string.IsNullOrEmpty(_activeTab) ? "overview" : _activeTab;
            string prevChatKey = GetSelectedChatKey();

            _proOnlyViews.Clear();
            _simpleOnlyViews.Clear();
            _dualTexts.Clear();
            _navButtons.Clear();
            _navLabels.Clear();
            _navArrows.Clear();
            _navStars.Clear();
            _navTaskBadge = null;
            _lastKnownTaskPending = -1;
            _tabViews.Clear();
            _memPanes.Clear();
            _memTabs.Clear();
            _skinSwatchBtns.Clear();
            _lastGroupsSig = "";
            _lastQuickSig = "";
            _lastOnlineSig = "";
            _lastFeedSignature = "";
            _traceListSig = "";
            _detailShownId = "";

            FontFamily = ThemeManager.Current.UseMonospaceUi ? Ui.MonoFont : Ui.SansFont;
            Content = BuildRootShell();
            if (!string.IsNullOrEmpty(prevChatKey)) SetSelectedChatKey(prevChatKey);
            ApplyDwmTheme();
            UpdateWindowChromeForSkin();
            UpdateThemeButton();
            UpdateUiModeButtonVisual();
            SwitchTab(prevTab);
            Fire(RefreshAllTabsAsync());
            Fire(RefreshNtqqAsync());
        }

        // ==================== SIMPLE / DETAILED (简洁 / 详细) MODE ====================
        private T ProOnly<T>(T el) where T : UIElement
        {
            if (el != null) _proOnlyViews.Add(el);
            return el;
        }

        private T SimpleOnly<T>(T el) where T : UIElement
        {
            if (el != null) _simpleOnlyViews.Add(el);
            return el;
        }

        private void RegisterDualText(TextBlock tb, string simpleText, string proText)
        {
            if (tb == null) return;
            DualTextEntry d = new DualTextEntry();
            d.Block = tb;
            d.Simple = simpleText ?? "";
            d.Pro = proText ?? "";
            _dualTexts.Add(d);
            tb.Text = _isSimpleMode ? d.Simple : d.Pro;
        }

        private FrameworkElement DualPageTitle(string simpleTitle, string proTitle, string sub, Color band, string iconKey)
        {
            TextBlock tb;
            FrameworkElement el = Ui.PageTitleOut(out tb, _isSimpleMode ? simpleTitle : proTitle, sub, band, iconKey);
            RegisterDualText(tb, simpleTitle, proTitle);
            return el;
        }

        private FrameworkElement DualCard(string simpleTitle, string proTitle, Color band, UIElement body, UIElement headerRight)
        {
            TextBlock tb;
            FrameworkElement el = Ui.CardOut(out tb, _isSimpleMode ? simpleTitle : proTitle, band, body, headerRight);
            RegisterDualText(tb, simpleTitle, proTitle);
            return el;
        }

        private FrameworkElement DualField(string simpleLabel, string proLabel, UIElement input)
        {
            TextBlock tb;
            FrameworkElement el = Ui.FieldOut(out tb, _isSimpleMode ? simpleLabel : proLabel, input);
            RegisterDualText(tb, simpleLabel, proLabel);
            return el;
        }

        private Button DualBtn(string simpleText, string proText, string kind)
        {
            TextBlock tb = new TextBlock { Text = _isSimpleMode ? simpleText : proText, VerticalAlignment = VerticalAlignment.Center };
            RegisterDualText(tb, simpleText, proText);
            Button b = Ui.Btn("", kind);
            b.Content = tb;
            return b;
        }

        private Button DualIconBtn(string iconKey, string simpleText, string proText, string kind)
        {
            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal };
            if (Ui.CurrentKind == SkinStyleKind.PixelStage)
            {
                Image ico = PixelArt.Icon(iconKey, 14, 14);
                ico.Margin = new Thickness(0, 0, 6, 0);
                ico.VerticalAlignment = VerticalAlignment.Center;
                sp.Children.Add(ico);
            }
            else
            {
                sp.Children.Add(new TextBlock
                {
                    Text = Ui.GlyphForIcon(iconKey),
                    FontSize = 12,
                    Margin = new Thickness(0, 0, 5, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });
            }
            TextBlock tb = new TextBlock { Text = _isSimpleMode ? simpleText : proText, VerticalAlignment = VerticalAlignment.Center };
            RegisterDualText(tb, simpleText, proText);
            sp.Children.Add(tb);
            Button b = Ui.Btn("", kind);
            b.Content = sp;
            return b;
        }

        private void PokeCompanion()
        {
            SkinStyleKind sk = Ui.CurrentKind;
            string[] pool = AnonQuotes;
            if (sk == SkinStyleKind.AnimeDiary) pool = DiaryQuotes;
            else if (sk == SkinStyleKind.CyberTerminal) pool = CyberQuotes;
            ShowToast(pool[_anonQuoteIdx % pool.Length]);
            _anonQuoteIdx++;
        }

        private void ToggleUiMode()
        {
            _isSimpleMode = !_isSimpleMode;
            ThemeManager.SaveSimpleMode(_isSimpleMode);
            ApplyUiMode(false);
            ShowToast(_isSimpleMode
                ? "✦ 已切换为「简洁模式」：隐藏复杂底层参数，日常操作更清爽"
                : "⚙ 已切换为「详细模式」：已展开思考轨迹、沙盒调试与全部高级参数");
        }

        private void UpdateUiModeButtonVisual()
        {
            if (_uiModeBtn == null) return;
            bool dark = ThemeManager.Current.IsDark;
            bool usePx = Ui.CurrentKind == SkinStyleKind.PixelStage;
            if (_uiModeIcon != null) _uiModeIcon.Visibility = usePx ? Visibility.Visible : Visibility.Collapsed;
            if (_uiModeGlyph != null) _uiModeGlyph.Visibility = usePx ? Visibility.Collapsed : Visibility.Visible;
            if (_isSimpleMode)
            {
                if (_uiModeIcon != null) _uiModeIcon.Source = PixelArt.Get("modeSimple");
                if (_uiModeGlyph != null) _uiModeGlyph.Text = Ui.CurrentKind == SkinStyleKind.CyberTerminal ? "[S]" : "✦";
                if (_uiModeLabel != null) _uiModeLabel.Text = "简洁模式";
                _uiModeBtn.Background = ThemeManager.Brush(BandColors.Hex(dark ? "#1F3D3A" : "#DFF7EE"));
                _uiModeBtn.Foreground = ThemeManager.Brush(BandColors.Hex(dark ? "#83E9BD" : "#0F7A58"));
                _uiModeBtn.ToolTip = "当前：简洁模式（适合日常使用，点击一键切换到详细开发者模式）";
            }
            else
            {
                if (_uiModeIcon != null) _uiModeIcon.Source = PixelArt.Get("modePro");
                if (_uiModeGlyph != null) _uiModeGlyph.Text = Ui.CurrentKind == SkinStyleKind.CyberTerminal ? "[P]" : "⚙";
                if (_uiModeLabel != null) _uiModeLabel.Text = "详细模式";
                _uiModeBtn.Background = ThemeManager.Brush(BandColors.Hex(dark ? "#282B54" : "#E3E6FA"));
                _uiModeBtn.Foreground = ThemeManager.Brush(BandColors.Hex(dark ? "#9FB0FF" : "#3D4CB8"));
                _uiModeBtn.ToolTip = "当前：详细模式（已展开全部高级调试与底层参数，点击切回简洁模式）";
            }
            if (_trayUiModeBtn != null)
            {
                _trayUiModeBtn.Text = "切换界面模式（当前：" + (_isSimpleMode ? "✦ 简洁模式" : "⚙ 详细模式") + "）";
            }
        }

        private void ApplyUiMode(bool initial)
        {
            for (int i = 0; i < _proOnlyViews.Count; i++)
            {
                _proOnlyViews[i].Visibility = _isSimpleMode ? Visibility.Collapsed : Visibility.Visible;
            }
            for (int i = 0; i < _simpleOnlyViews.Count; i++)
            {
                _simpleOnlyViews[i].Visibility = _isSimpleMode ? Visibility.Visible : Visibility.Collapsed;
            }
            for (int i = 0; i < _dualTexts.Count; i++)
            {
                DualTextEntry d = _dualTexts[i];
                d.Block.Text = _isSimpleMode ? d.Simple : d.Pro;
            }
            if (_overviewGapCol != null && _overviewDiagCol != null)
            {
                _overviewGapCol.Width = _isSimpleMode ? new GridLength(0) : new GridLength(16);
                _overviewDiagCol.Width = _isSimpleMode ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
            }
            if (_personaGapCol != null && _personaRightCol != null)
            {
                _personaGapCol.Width = _isSimpleMode ? new GridLength(0) : new GridLength(16);
                _personaRightCol.Width = _isSimpleMode ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
            }
            UpdateUiModeButtonVisual();

            if (_isSimpleMode)
            {
                if (!initial && (_activeTab == "traces" || _activeTab == "simulator"))
                {
                    SwitchTab("overview");
                }
                if (_memPanes.ContainsKey("recall") && _memPanes["recall"].Visibility == Visibility.Visible)
                {
                    SetSubTabActive(_memTabs, "core", BandColors.ForTab("memory"));
                    foreach (KeyValuePair<string, UIElement> kv in _memPanes)
                    {
                        kv.Value.Visibility = kv.Key == "core" ? Visibility.Visible : Visibility.Collapsed;
                    }
                }
            }
            if (!initial)
            {
                if (_lastSelfCheckData != null) RenderSelfCheck(_lastSelfCheckData);
                if (_lastFactsData != null) RenderFacts(_lastFactsData);
            }
        }

        private void OnSystemPreferenceChanged(object sender, Microsoft.Win32.UserPreferenceChangedEventArgs e)
        {
            if (ThemeManager.SkinId != "auto") return;
            Dispatcher.BeginInvoke(new Action(delegate
            {
                bool wantDark = ThemeManager.SystemPrefersDark();
                if (wantDark != ThemeManager.Current.IsDark) ThemeManager.SetSkin("auto");
            }));
        }

        private void CycleTheme()
        {
            string next = ThemeManager.NextSkinId(ThemeManager.SkinId);
            ApplySkinChoice(next);
        }

        private void ApplySkinChoice(string skinId)
        {
            ThemeManager.SetSkin(skinId);
            ShowToast("🎨 皮肤已切换为：" + ThemeManager.CurrentSkinFullName());
        }

        private void OpenSkinPickerMenu()
        {
            if (_themeBtn == null) return;
            ContextMenu cm = new ContextMenu();
            cm.Background = ThemeManager.Brush(ThemeManager.Current.Popover);
            cm.Foreground = ThemeManager.Brush(ThemeManager.Current.Text);
            cm.BorderBrush = ThemeManager.Brush(ThemeManager.Current.CardEdge);
            cm.BorderThickness = new Thickness(2);
            for (int i = 0; i < ThemeManager.Skins.Length; i++)
            {
                SkinSpec sp = ThemeManager.Skins[i];
                bool active = sp.Id == ThemeManager.SkinId;
                MenuItem mi = new MenuItem();
                mi.Header = (active ? "● " : "   ") + sp.FullName;
                mi.FontWeight = active ? FontWeights.Black : FontWeights.SemiBold;
                mi.Foreground = ThemeManager.Brush(active ? ThemeManager.Current.Primary : ThemeManager.Current.Text);
                Border dot = new Border
                {
                    Width = 10,
                    Height = 10,
                    Background = ThemeManager.Brush(sp.Swatch),
                    BorderBrush = ThemeManager.Brush(ThemeManager.Current.Ink),
                    BorderThickness = new Thickness(1)
                };
                mi.Icon = dot;
                string capturedId = sp.Id;
                mi.Click += delegate { ApplySkinChoice(capturedId); };
                cm.Items.Add(mi);
            }
            cm.PlacementTarget = _themeBtn;
            cm.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            cm.IsOpen = true;
        }

        private void UpdateThemeButton()
        {
            string label = "🎨 " + ThemeManager.CurrentSkinLabel() + " ▾";
            if (_themeBtn != null)
            {
                _themeBtn.Content = label;
                _themeBtn.ToolTip = "当前皮肤：" + ThemeManager.CurrentSkinFullName() + "（左键打开皮肤菜单，右键快速切换下一款）";
            }
            if (_trayThemeBtn != null)
            {
                _trayThemeBtn.Text = "切换皮肤（当前：" + ThemeManager.CurrentSkinLabel() + "）";
                foreach (Forms.ToolStripItem sub in _trayThemeBtn.DropDownItems)
                {
                    Forms.ToolStripMenuItem tmi = sub as Forms.ToolStripMenuItem;
                    if (tmi != null && tmi.Tag is string)
                    {
                        tmi.Checked = ((string)tmi.Tag) == ThemeManager.SkinId;
                    }
                }
            }
            RefreshSkinSwatchesVisual();
        }

        private void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (!_allowRealExit)
            {
                e.Cancel = true;
                Hide();
                if (_trayIcon != null)
                {
                    _trayIcon.ShowBalloonTip(1800, "Antigravity QQ Agent", "已最小化到系统托盘后台运行（右键托盘图标可彻底退出）。", Forms.ToolTipIcon.Info);
                }
            }
            else
            {
                _pollTimer.Stop();
                _spriteTimer.Stop();
                try { Microsoft.Win32.SystemEvents.UserPreferenceChanged -= OnSystemPreferenceChanged; } catch { }
                if (_trayIcon != null)
                {
                    _trayIcon.Visible = false;
                    _trayIcon.Dispose();
                    _trayIcon = null;
                }
            }
        }

        public void RequestCleanExit()
        {
            _allowRealExit = true;
            try { Close(); } catch { }
            if (Application.Current != null)
            {
                Application.Current.Shutdown();
            }
        }

        public void BringToFront()
        {
            Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
        }

        // ==================== SYSTEM TRAY ====================
        private void InitSystemTray()
        {
            _trayIcon = new Forms.NotifyIcon();
            _trayIcon.Text = "Antigravity QQ Agent · Live Studio";
            try
            {
                string exePath = Process.GetCurrentProcess().MainModule.FileName;
                System.Drawing.Icon extracted = System.Drawing.Icon.ExtractAssociatedIcon(exePath);
                _trayIcon.Icon = extracted ?? System.Drawing.SystemIcons.Application;
            }
            catch
            {
                _trayIcon.Icon = System.Drawing.SystemIcons.Application;
            }

            Forms.ContextMenuStrip menu = new Forms.ContextMenuStrip();
            _trayQqLine = new Forms.ToolStripMenuItem("● QQ: 检查中...") { Enabled = false };
            _trayModelLine = new Forms.ToolStripMenuItem("模型: gemini-helium-low") { Enabled = false };
            menu.Items.Add(_trayQqLine);
            menu.Items.Add(_trayModelLine);
            menu.Items.Add(new Forms.ToolStripSeparator());

            menu.Items.Add("★ 打开桌面主控台", null, delegate { BringToFront(); });
            menu.Items.Add("一键全链路自检与修复", null, async delegate
            {
                BringToFront();
                await RunManualSelfCheckAsync();
            });
            menu.Items.Add("一键归档清理残留对话", null, async delegate
            {
                await SweepEpisodesNowAsync();
            });
            menu.Items.Add("在浏览器打开完整 WebUI", null, delegate { OpenBrowserWebUi(); });
            menu.Items.Add("刷新 QQ 登录二维码", null, async delegate
            {
                BringToFront();
                SwitchTab("qqlogin");
                await RequestQrCodeAsync();
            });
            menu.Items.Add(new Forms.ToolStripSeparator());

            _trayMuteBtn = new Forms.ToolStripMenuItem("一键全局静音 30 分钟", null, async delegate { await ToggleGlobalMuteAsync(); });
            _trayCuaBtn = new Forms.ToolStripMenuItem("开启桌面操控 (CUA)", null, async delegate { await QuickToggleCuaAsync(); });
            _trayKeepAwakeBtn = new Forms.ToolStripMenuItem("开启防息屏保活", null, async delegate { await QuickToggleKeepAwakeAsync(); });
            _trayUiModeBtn = new Forms.ToolStripMenuItem("切换简洁 / 详细模式", null, delegate { ToggleUiMode(); });
            _trayThemeBtn = new Forms.ToolStripMenuItem("切换皮肤");
            for (int si = 0; si < ThemeManager.Skins.Length; si++)
            {
                SkinSpec sp = ThemeManager.Skins[si];
                string capSkin = sp.Id;
                Forms.ToolStripMenuItem smi = new Forms.ToolStripMenuItem(sp.FullName, null, delegate { ApplySkinChoice(capSkin); });
                smi.Tag = capSkin;
                smi.Checked = capSkin == ThemeManager.SkinId;
                _trayThemeBtn.DropDownItems.Add(smi);
            }
            menu.Items.Add(_trayMuteBtn);
            menu.Items.Add(_trayCuaBtn);
            menu.Items.Add(_trayKeepAwakeBtn);
            menu.Items.Add(_trayUiModeBtn);
            menu.Items.Add(_trayThemeBtn);
            menu.Items.Add(new Forms.ToolStripSeparator());

            menu.Items.Add("退出 QQ Agent Studio", null, delegate
            {
                _allowRealExit = true;
                Close();
                Application.Current.Shutdown();
            });

            _trayIcon.ContextMenuStrip = menu;
            _trayIcon.DoubleClick += delegate { BringToFront(); };
            _trayIcon.Visible = true;
            UpdateThemeButton();
        }

        private void OpenBrowserWebUi()
        {
            try
            {
                string url = _client.BuildWebUiUrl();
                url += (url.IndexOf('?') >= 0 ? "&" : "?")
                    + "skin=" + ThemeManager.SkinId
                    + "&theme=" + ThemeManager.ModeKey(ThemeManager.Mode)
                    + "&uimode=" + (_isSimpleMode ? "simple" : "pro");
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                ShowToast("打开浏览器失败: " + ex.Message);
            }
        }

        // ==================== TOAST & CONFIRM ====================
        private void ShowToast(string message)
        {
            if (_toastText == null || _toastBanner == null) return;
            _toastText.Text = message;
            _toastBanner.Visibility = Visibility.Visible;
            if (_toastTimer == null)
            {
                _toastTimer = new DispatcherTimer();
                _toastTimer.Interval = TimeSpan.FromSeconds(3.2);
                _toastTimer.Tick += delegate
                {
                    _toastBanner.Visibility = Visibility.Collapsed;
                    _toastTimer.Stop();
                };
            }
            _toastTimer.Stop();
            _toastTimer.Start();
        }

        private Task<bool> ConfirmAsync(string title, string message, string okText)
        {
            if (_modalTcs != null) _modalTcs.TrySetResult(false);
            _modalTcs = new TaskCompletionSource<bool>();
            _modalTitle.Text = title;
            _modalMsg.Text = message;
            _modalOk.Content = okText;
            _modalLayer.Visibility = Visibility.Visible;
            _modalOk.Focus();
            return _modalTcs.Task;
        }

        private void CloseModal(bool result)
        {
            _modalLayer.Visibility = Visibility.Collapsed;
            if (_modalTcs != null)
            {
                TaskCompletionSource<bool> tcs = _modalTcs;
                _modalTcs = null;
                tcs.TrySetResult(result);
            }
        }

        // ==================== ROOT SHELL ====================
        private ImageBrush MakeTiledStageBrush(string artKey)
        {
            ImageBrush ib = new ImageBrush(PixelArt.Get(artKey));
            ib.TileMode = TileMode.Tile;
            ib.Viewport = new Rect(0, 0, 768, 176);
            ib.ViewportUnits = BrushMappingMode.Absolute;
            ib.AlignmentX = AlignmentX.Center;
            ib.AlignmentY = AlignmentY.Bottom;
            ib.Stretch = Stretch.Fill;
            RenderOptions.SetBitmapScalingMode(ib, BitmapScalingMode.NearestNeighbor);
            return ib;
        }

        private UIElement BuildRootShell()
        {
            Grid root = new Grid();
            root.SetResourceReference(Panel.BackgroundProperty, "Bd.StarfieldBrush");

            Grid shell = new Grid();
            shell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(258) });
            shell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            FrameworkElement sidebar = BuildSidebar();
            Grid.SetColumn(sidebar, 0);
            shell.Children.Add(sidebar);

            SkinStyleKind sk = Ui.CurrentKind;
            Grid mainCol = new Grid();
            mainCol.RowDefinitions.Add(new RowDefinition { Height = new GridLength(sk == SkinStyleKind.ModernGlass ? 0 : (sk == SkinStyleKind.CyberTerminal ? 2 : (sk == SkinStyleKind.AnimeDiary ? 3 : 4))) });
            mainCol.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            mainCol.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Panoramic Pixel-Art Harbor & Stage Skyline ONLY in 16-Bit Pixel Stage skin!
            _stageSkylineLayer = null;
            _stageLightsLayer = null;
            if (sk == SkinStyleKind.PixelStage)
            {
                Grid stageBackdrop = new Grid
                {
                    Height = 176,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    IsHitTestVisible = false
                };
                Grid.SetRow(stageBackdrop, 2);
                _stageSkylineLayer = new Border
                {
                    Background = MakeTiledStageBrush("stageScene"),
                    Opacity = 0.92
                };
                _stageLightsLayer = new Border
                {
                    Background = MakeTiledStageBrush("stageLights"),
                    Opacity = 0.75
                };
                stageBackdrop.Children.Add(_stageSkylineLayer);
                stageBackdrop.Children.Add(_stageLightsLayer);
                mainCol.Children.Add(stageBackdrop);
            }
            else if (sk == SkinStyleKind.ModernGlass)
            {
                // Soft modern ambient top-right radial glow!
                RadialGradientBrush aura = new RadialGradientBrush(
                    ThemeManager.WithAlpha(ThemeManager.Current.Primary, (byte)(ThemeManager.Current.IsDark ? 34 : 18)),
                    Colors.Transparent);
                aura.RadiusX = 0.65;
                aura.RadiusY = 0.55;
                aura.Center = new Point(0.85, 0.08);
                aura.GradientOrigin = new Point(0.85, 0.08);
                Border auraLayer = new Border { Background = aura, IsHitTestVisible = false };
                Grid.SetRow(auraLayer, 2);
                mainCol.Children.Add(auraLayer);
            }

            Border strip = new Border();
            strip.SetResourceReference(Border.BackgroundProperty, "Bd.BandStrip");
            Grid.SetRow(strip, 0);
            mainCol.Children.Add(strip);

            Border topbar = BuildTopBar();
            Grid.SetRow(topbar, 1);
            mainCol.Children.Add(topbar);

            Grid contentHost = new Grid();
            contentHost.Margin = new Thickness(20, 16, 14, 10);
            RegisterTabView(contentHost, "overview", BuildOverviewTab());
            RegisterTabView(contentHost, "qqlogin", BuildQqLoginTab());
            RegisterTabView(contentHost, "traces", BuildTracesTab());
            RegisterTabView(contentHost, "memory", BuildMemoryTab());
            RegisterTabView(contentHost, "collections", BuildCollectionsTab());
            RegisterTabView(contentHost, "persona", BuildPersonaTab());
            RegisterTabView(contentHost, "settings", BuildSettingsTab());
            RegisterTabView(contentHost, "simulator", BuildSimulatorTab());
            Grid.SetRow(contentHost, 2);
            mainCol.Children.Add(contentHost);

            Grid.SetColumn(mainCol, 1);
            shell.Children.Add(mainCol);
            root.Children.Add(shell);

            root.Children.Add(BuildToast());
            root.Children.Add(BuildModal());

            ApplyUiMode(true);
            SwitchTab("overview");
            return root;
        }

        private UIElement BuildStarfield()
        {
            Canvas c = new Canvas();
            c.IsHitTestVisible = false;
            double[,] stars = new double[,]
            {
                { 300, 120, 16 }, { 620, 60, 10 }, { 980, 150, 18 }, { 1180, 420, 12 },
                { 420, 560, 11 }, { 820, 700, 15 }, { 1100, 760, 10 }, { 560, 330, 8 }
            };
            Color[] cols = new Color[] { BandColors.Popipa, BandColors.Hhw, BandColors.Morfonica, BandColors.Pasupare };
            for (int i = 0; i < stars.GetLength(0); i++)
            {
                Path p = Ui.Star(stars[i, 2], ThemeManager.Brush(cols[i % cols.Length]));
                p.Opacity = 0.16;
                Canvas.SetLeft(p, stars[i, 0]);
                Canvas.SetTop(p, stars[i, 1]);
                c.Children.Add(p);
            }
            return c;
        }

        private void RegisterTabView(Grid host, string key, UIElement view)
        {
            _tabViews[key] = view;
            view.Visibility = Visibility.Collapsed;
            host.Children.Add(view);
        }

        private FrameworkElement BuildSidebar()
        {
            SkinStyleKind sk = Ui.CurrentKind;
            Grid wrap = new Grid();
            Border side = new Border
            {
                Padding = new Thickness(14, 15, 14, 12),
                BorderThickness = new Thickness(0, 0, sk == SkinStyleKind.PixelStage ? 2 : 1, 0)
            };
            side.SetResourceReference(Border.BackgroundProperty, "Bd.Sidebar");
            side.SetResourceReference(Border.BorderBrushProperty, "Bd.Border");
            wrap.Children.Add(side);

            DockPanel dock = new DockPanel { LastChildFill = false };

            // Adaptive Brand Header (distinct across all 4 skin architectures!)
            StackPanel brandBlock = new StackPanel { Margin = new Thickness(2, 0, 2, 10) };
            StackPanel brandRow = new StackPanel { Orientation = Orientation.Horizontal };
            Border logoBox = new Border
            {
                Width = 38,
                Height = 38,
                CornerRadius = new CornerRadius(sk == SkinStyleKind.AnimeDiary ? 13 : (sk == SkinStyleKind.ModernGlass ? 10 : 0)),
                BorderThickness = new Thickness(sk == SkinStyleKind.ModernGlass ? 0 : (sk == SkinStyleKind.CyberTerminal ? 1 : 2)),
                Margin = new Thickness(0, 0, 10, 0)
            };
            if (sk == SkinStyleKind.ModernGlass)
            {
                logoBox.SetResourceReference(Border.BackgroundProperty, "Bd.PrimaryGrad");
                logoBox.Child = new TextBlock
                {
                    Text = "AQ",
                    Foreground = Brushes.White,
                    FontWeight = FontWeights.Black,
                    FontSize = 14.5,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
            }
            else if (sk == SkinStyleKind.AnimeDiary)
            {
                logoBox.Background = ThemeManager.Brush(BandColors.Hex("#FFE0EC"));
                logoBox.BorderBrush = ThemeManager.Brush(BandColors.Hex("#FF8EB8"));
                logoBox.Child = new TextBlock
                {
                    Text = "✿",
                    Foreground = ThemeManager.Brush(BandColors.Hex("#FF4D8D")),
                    FontWeight = FontWeights.Black,
                    FontSize = 18,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
            }
            else if (sk == SkinStyleKind.CyberTerminal)
            {
                logoBox.SetResourceReference(Border.BackgroundProperty, "Bd.Sidebar2");
                logoBox.SetResourceReference(Border.BorderBrushProperty, "Bd.Primary");
                logoBox.Child = new TextBlock
                {
                    Text = ">_",
                    FontFamily = Ui.MonoFont,
                    Foreground = ThemeManager.Brush(ThemeManager.Current.Primary),
                    FontWeight = FontWeights.Black,
                    FontSize = 14,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
            }
            else
            {
                logoBox.SetResourceReference(Border.BackgroundProperty, "Bd.Sidebar2");
                logoBox.SetResourceReference(Border.BorderBrushProperty, "Bd.Ink");
                logoBox.Child = PixelArt.Icon("crest", 26, 26);
            }
            brandRow.Children.Add(logoBox);

            StackPanel brandTxt = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            if (sk == SkinStyleKind.ModernGlass)
            {
                brandTxt.Children.Add(Ui.Text("Antigravity QQ", 15, FontWeights.Bold, "Bd.Text"));
                brandTxt.Children.Add(Ui.Text(ThemeManager.Current.IsDark ? "Modern Agent Studio" : "Cloud Workspace", 11, FontWeights.Normal, "Bd.Muted"));
            }
            else if (sk == SkinStyleKind.AnimeDiary)
            {
                brandTxt.Children.Add(Ui.Text("Sakura Note", 14.5, FontWeights.Black, "Bd.Primary"));
                brandTxt.Children.Add(Ui.Text("✿ 软萌猫咪手账屋", 11, FontWeights.SemiBold, "Bd.Muted"));
            }
            else if (sk == SkinStyleKind.CyberTerminal)
            {
                brandTxt.Children.Add(Ui.Text("AGY // QQ-NODE", 13.5, FontWeights.Black, "Bd.Primary"));
                brandTxt.Children.Add(Ui.Text("SYS.MATRIX :: ONLINE", 10, FontWeights.Bold, "Bd.Muted"));
            }
            else
            {
                TextBlock title = new TextBlock { FontFamily = Ui.MonoFont, FontWeight = FontWeights.Black, FontSize = 14 };
                System.Windows.Documents.Run r1 = new System.Windows.Documents.Run("ANTIGRAVITY ");
                r1.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "Bd.Text");
                System.Windows.Documents.Run r2 = new System.Windows.Documents.Run("QQ");
                r2.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "Bd.Primary");
                title.Inlines.Add(r1);
                title.Inlines.Add(r2);
                brandTxt.Children.Add(title);
                TextBlock sub = Ui.Text("Anon × Starport Studio", 10.5, FontWeights.Bold, "Bd.Muted");
                sub.FontFamily = Ui.MonoFont;
                brandTxt.Children.Add(sub);
            }
            brandRow.Children.Add(brandTxt);
            brandBlock.Children.Add(brandRow);

            if (sk == SkinStyleKind.PixelStage)
            {
                DockPanel metaRow = new DockPanel { Margin = new Thickness(0, 8, 0, 8) };
                Image lvPlate = PixelArt.Icon("badgeLv999", 84, 15);
                DockPanel.SetDock(lvPlate, Dock.Right);
                metaRow.Children.Add(lvPlate);
                TextBlock stageLbl = Ui.Text("★ KIRA-KIRA STAGE", 10, FontWeights.Bold, "Bd.Muted");
                stageLbl.FontFamily = Ui.MonoFont;
                metaRow.Children.Add(stageLbl);
                brandBlock.Children.Add(metaRow);
            }
            else
            {
                brandRow.Margin = new Thickness(0, 0, 0, 10);
            }
            brandBlock.Children.Add(Ui.DitherDivider(new Thickness(0)));
            DockPanel.SetDock(brandBlock, Dock.Top);
            dock.Children.Add(brandBlock);

            // 5-band pixel penlight bar ONLY in 16-Bit Pixel Stage skin!
            if (sk == SkinStyleKind.PixelStage)
            {
                UniformGridCompat pen = new UniformGridCompat(5);
                pen.Margin = new Thickness(2, 0, 2, 8);
                Color[] penCols = new Color[] { BandColors.Popipa, BandColors.Hhw, BandColors.Pasupare, BandColors.Morfonica, BandColors.Roselia };
                for (int i = 0; i < penCols.Length; i++)
                {
                    Border pl = new Border
                    {
                        Height = 6,
                        Margin = new Thickness(0, 0, i == 4 ? 0 : 4, 0),
                        Background = ThemeManager.Brush(penCols[i]),
                        BorderThickness = new Thickness(1)
                    };
                    pl.SetResourceReference(Border.BorderBrushProperty, "Bd.Ink");
                    pen.AddChild(pl);
                }
                DockPanel.SetDock(pen, Dock.Top);
                dock.Children.Add(pen);
            }

            // Nav items with crisp 16x16 pixel-art icons & Simple/Detailed dual labels
            StackPanel navStack = new StackPanel();
            AddNavButton(navStack, "overview", "运行总览", "总览与实时事件", false);
            AddNavButton(navStack, "qqlogin", "QQ 扫码与群开关", "QQ 账号与登录", false);
            AddNavButton(navStack, "traces", "思考过程与上下文", "思考过程与上下文", true);
            AddNavButton(navStack, "memory", "记忆与好感度", "四层记忆管理", false);
            AddNavButton(navStack, "collections", "书库与表情", "书库与表情", false);
            AddNavButton(navStack, "persona", "人设与性格", "人格设定工作室", false);
            AddNavButton(navStack, "settings", "常用设置", "QQ 与系统配置", false);
            AddNavButton(navStack, "simulator", "上下文沙盒调试", "上下文沙盒调试", true);
            DockPanel.SetDock(navStack, Dock.Top);
            dock.Children.Add(navStack);

            // Footer: Theme-linked Companion Widget (Modern=None/Pure, Anime=MochiCat, Cyber=RadarCore, PixelStage=ChihayaAnon) + Status Pills!
            StackPanel footer = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
            footer.Children.Add(Ui.DitherDivider(new Thickness(0, 0, 0, 6)));

            _chibiSpriteImg = null;
            _mochiBobTransform = null;
            _mochiEyeL = null;
            _mochiEyeR = null;
            _cyberRadarRotate = null;
            _cyberBlipDot = null;

            UIElement companionCard = BuildSidebarCompanion(sk);
            if (companionCard != null)
            {
                footer.Children.Add(companionCard);
            }

            footer.Children.Add(MakeStatusPill(out _dotQq, out _lblQq, "QQ 待检测"));
            footer.Children.Add(MakeStatusPill(out _dotWs, out _lblWs, "OneBot 等待连接"));
            footer.Children.Add(ProOnly(MakeStatusPill(out _dotModel, out _lblModel, "gemini-helium-low")));
            DockPanel.SetDock(footer, Dock.Bottom);
            dock.Children.Add(footer);

            side.Child = dock;
            return wrap;
        }

        private UIElement BuildSidebarCompanion(SkinStyleKind sk)
        {
            // ModernGlass & ModernLight stay 100% pure & character-free for universal users!
            if (sk == SkinStyleKind.ModernGlass)
            {
                return null;
            }

            DockPanel stage = new DockPanel { Margin = new Thickness(2, 0, 2, 4) };
            StackPanel cap = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(2, 0, 0, 2) };
            string tipText;

            if (sk == SkinStyleKind.PixelStage)
            {
                _chibiSpriteImg = new Image
                {
                    Width = 64,
                    Height = 64,
                    Stretch = Stretch.Uniform,
                    SnapsToDevicePixels = true,
                    Source = PixelArt.Decode(PixelArt.ChibiFrames[0])
                };
                RenderOptions.SetBitmapScalingMode(_chibiSpriteImg, BitmapScalingMode.NearestNeighbor);
                DockPanel.SetDock(_chibiSpriteImg, Dock.Right);
                stage.Children.Add(_chibiSpriteImg);

                Image anonPlate = PixelArt.Icon("badgeAnon", 82, 14);
                anonPlate.HorizontalAlignment = HorizontalAlignment.Left;
                anonPlate.Margin = new Thickness(0, 0, 0, 3);
                cap.Children.Add(anonPlate);
                cap.Children.Add(Ui.Text("千早爱音 · Gt.", 11.5, FontWeights.Bold, "Bd.Primary"));
                TextBlock sub = Ui.Text("MyGO!!!!! · 点我互动", 9.5, FontWeights.SemiBold, "Bd.Muted");
                sub.FontFamily = Ui.MonoFont;
                cap.Children.Add(sub);
                tipText = "千早爱音 (Chihaya Anon) · 点击互动 ♪";
            }
            else if (sk == SkinStyleKind.AnimeDiary)
            {
                UIElement mochi = BuildMochiCatWidget();
                DockPanel.SetDock(mochi, Dock.Right);
                stage.Children.Add(mochi);

                Border tag = Ui.Chip("✿ SAKURA MOCHI", ThemeManager.Current.Primary);
                tag.HorizontalAlignment = HorizontalAlignment.Left;
                tag.Margin = new Thickness(0, 0, 0, 3);
                cap.Children.Add(tag);
                cap.Children.Add(Ui.Text("糯米团子喵 · 看板", 11.5, FontWeights.Bold, "Bd.Primary"));
                cap.Children.Add(Ui.Text("软萌手账 · 点我摸摸头", 9.5, FontWeights.SemiBold, "Bd.Muted"));
                tipText = "糯米团子喵 · 点击摸摸头 ✿";
            }
            else
            {
                UIElement radar = BuildCyberRadarWidget();
                DockPanel.SetDock(radar, Dock.Right);
                stage.Children.Add(radar);

                cap.Children.Add(Ui.Text("[CORE::AEGIS-09]", 9.5, FontWeights.Bold, "Bd.Info"));
                cap.Children.Add(Ui.Text("TACTICAL AI CORE", 11, FontWeights.Black, "Bd.Primary"));
                TextBlock sub = Ui.Text("RADAR LOCK · 点击自检脉冲", 9, FontWeights.SemiBold, "Bd.Muted");
                sub.FontFamily = Ui.MonoFont;
                cap.Children.Add(sub);
                tipText = "AEGIS-09 战术核心 · 点击发送神经脉冲";
            }

            stage.Children.Add(cap);
            Border hit = new Border
            {
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand,
                ToolTip = tipText,
                Child = stage
            };
            hit.MouseLeftButtonUp += delegate { PokeCompanion(); };
            return hit;
        }

        private UIElement BuildMochiCatWidget()
        {
            Canvas c = new Canvas { Width = 58, Height = 56, ClipToBounds = false };
            _mochiBobTransform = new TranslateTransform(0, 0);

            Ellipse shadow = new Ellipse
            {
                Width = 36,
                Height = 6,
                Fill = ThemeManager.Brush(Color.FromArgb(42, 236, 95, 148))
            };
            Canvas.SetLeft(shadow, 11);
            Canvas.SetTop(shadow, 48);
            c.Children.Add(shadow);

            Canvas cat = new Canvas { Width = 58, Height = 54, RenderTransform = _mochiBobTransform };
            Brush pinkBorder = ThemeManager.Brush(BandColors.Hex("#FF8EB8"));
            Brush innerEar = ThemeManager.Brush(BandColors.Hex("#FFB7D1"));
            Brush bodyFill = Brushes.White;

            Polygon earL = new Polygon
            {
                Points = new PointCollection(new Point[] { new Point(11, 22), new Point(14, 7), new Point(25, 17) }),
                Fill = bodyFill,
                Stroke = pinkBorder,
                StrokeThickness = 2
            };
            Polygon earLIn = new Polygon
            {
                Points = new PointCollection(new Point[] { new Point(14, 19), new Point(15.5, 11), new Point(22, 17) }),
                Fill = innerEar
            };
            Polygon earR = new Polygon
            {
                Points = new PointCollection(new Point[] { new Point(33, 17), new Point(44, 7), new Point(47, 22) }),
                Fill = bodyFill,
                Stroke = pinkBorder,
                StrokeThickness = 2
            };
            Polygon earRIn = new Polygon
            {
                Points = new PointCollection(new Point[] { new Point(36, 17), new Point(42.5, 11), new Point(44, 19) }),
                Fill = innerEar
            };
            cat.Children.Add(earL);
            cat.Children.Add(earLIn);
            cat.Children.Add(earR);
            cat.Children.Add(earRIn);

            Border body = new Border
            {
                Width = 44,
                Height = 33,
                CornerRadius = new CornerRadius(19, 19, 15, 15),
                Background = bodyFill,
                BorderBrush = pinkBorder,
                BorderThickness = new Thickness(2)
            };
            Canvas.SetLeft(body, 7);
            Canvas.SetTop(body, 16);
            cat.Children.Add(body);

            TextBlock flower = new TextBlock
            {
                Text = "✿",
                FontSize = 11.5,
                FontWeight = FontWeights.Black,
                Foreground = ThemeManager.Brush(BandColors.Hex("#FF4D8D"))
            };
            Canvas.SetLeft(flower, 8);
            Canvas.SetTop(flower, 12);
            cat.Children.Add(flower);

            Ellipse cheekL = new Ellipse { Width = 7.5, Height = 4.2, Fill = ThemeManager.Brush(Color.FromArgb(95, 255, 99, 155)) };
            Canvas.SetLeft(cheekL, 12);
            Canvas.SetTop(cheekL, 33);
            Ellipse cheekR = new Ellipse { Width = 7.5, Height = 4.2, Fill = ThemeManager.Brush(Color.FromArgb(95, 255, 99, 155)) };
            Canvas.SetLeft(cheekR, 38.5);
            Canvas.SetTop(cheekR, 33);
            cat.Children.Add(cheekL);
            cat.Children.Add(cheekR);

            Brush eyeBrush = ThemeManager.Brush(BandColors.Hex("#592A41"));
            _mochiEyeL = new Border { Width = 4.6, Height = 5.5, CornerRadius = new CornerRadius(2.5), Background = eyeBrush };
            Canvas.SetLeft(_mochiEyeL, 18.5);
            Canvas.SetTop(_mochiEyeL, 27.5);
            _mochiEyeR = new Border { Width = 4.6, Height = 5.5, CornerRadius = new CornerRadius(2.5), Background = eyeBrush };
            Canvas.SetLeft(_mochiEyeR, 35);
            Canvas.SetTop(_mochiEyeR, 27.5);
            cat.Children.Add(_mochiEyeL);
            cat.Children.Add(_mochiEyeR);

            TextBlock mouth = new TextBlock
            {
                Text = "ω",
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeManager.Brush(BandColors.Hex("#D94E82"))
            };
            Canvas.SetLeft(mouth, 25);
            Canvas.SetTop(mouth, 29.5);
            cat.Children.Add(mouth);

            Border pawL = new Border
            {
                Width = 9,
                Height = 5.5,
                CornerRadius = new CornerRadius(3),
                Background = ThemeManager.Brush(BandColors.Hex("#FFF0F6")),
                BorderBrush = pinkBorder,
                BorderThickness = new Thickness(1.5)
            };
            Canvas.SetLeft(pawL, 15);
            Canvas.SetTop(pawL, 45.5);
            Border pawR = new Border
            {
                Width = 9,
                Height = 5.5,
                CornerRadius = new CornerRadius(3),
                Background = ThemeManager.Brush(BandColors.Hex("#FFF0F6")),
                BorderBrush = pinkBorder,
                BorderThickness = new Thickness(1.5)
            };
            Canvas.SetLeft(pawR, 34);
            Canvas.SetTop(pawR, 45.5);
            cat.Children.Add(pawL);
            cat.Children.Add(pawR);

            c.Children.Add(cat);
            return c;
        }

        private UIElement BuildCyberRadarWidget()
        {
            Canvas c = new Canvas { Width = 54, Height = 54 };
            Brush cyan = ThemeManager.Brush(BandColors.Hex("#00F0FF"));
            Brush emerald = ThemeManager.Brush(BandColors.Hex("#00FF9D"));
            Brush gridStroke = ThemeManager.Brush(Color.FromArgb(72, 0, 240, 255));

            Ellipse outer = new Ellipse
            {
                Width = 48,
                Height = 48,
                Fill = ThemeManager.Brush(BandColors.Hex("#040C14")),
                Stroke = cyan,
                StrokeThickness = 1.5
            };
            Canvas.SetLeft(outer, 3);
            Canvas.SetTop(outer, 3);
            c.Children.Add(outer);

            Ellipse mid = new Ellipse { Width = 28, Height = 28, Stroke = gridStroke, StrokeThickness = 1 };
            Canvas.SetLeft(mid, 13);
            Canvas.SetTop(mid, 13);
            c.Children.Add(mid);

            c.Children.Add(new Line { X1 = 5, Y1 = 27, X2 = 49, Y2 = 27, Stroke = gridStroke, StrokeThickness = 1 });
            c.Children.Add(new Line { X1 = 27, Y1 = 5, X2 = 27, Y2 = 49, Stroke = gridStroke, StrokeThickness = 1 });

            _cyberRadarRotate = new RotateTransform(0, 27, 27);
            Canvas sweep = new Canvas { Width = 54, Height = 54, RenderTransform = _cyberRadarRotate };
            Polygon wedge = new Polygon
            {
                Points = new PointCollection(new Point[] { new Point(27, 27), new Point(27, 5), new Point(44, 12) }),
                Fill = ThemeManager.Brush(Color.FromArgb(56, 0, 255, 157))
            };
            sweep.Children.Add(wedge);
            sweep.Children.Add(new Line { X1 = 27, Y1 = 27, X2 = 27, Y2 = 5, Stroke = emerald, StrokeThickness = 1.8 });
            c.Children.Add(sweep);

            _cyberBlipDot = new Ellipse { Width = 4.5, Height = 4.5, Fill = emerald };
            Canvas.SetLeft(_cyberBlipDot, 35);
            Canvas.SetTop(_cyberBlipDot, 15);
            c.Children.Add(_cyberBlipDot);

            Ellipse blip2 = new Ellipse { Width = 3.5, Height = 3.5, Fill = cyan, Opacity = 0.75 };
            Canvas.SetLeft(blip2, 15);
            Canvas.SetTop(blip2, 34);
            c.Children.Add(blip2);

            Ellipse core = new Ellipse { Width = 5.5, Height = 5.5, Fill = cyan };
            Canvas.SetLeft(core, 24.25);
            Canvas.SetTop(core, 24.25);
            c.Children.Add(core);

            return c;
        }

        private Border MakeStatusPill(out Ellipse dot, out TextBlock label, string text)
        {
            SkinStyleKind sk = Ui.CurrentKind;
            dot = Ui.Dot(ThemeManager.Current.Warn, 8);
            dot.Margin = new Thickness(0, 0, 8, 0);
            label = Ui.Text(text, 11, FontWeights.SemiBold, "Bd.Text");
            if (sk == SkinStyleKind.PixelStage || sk == SkinStyleKind.CyberTerminal) label.FontFamily = Ui.MonoFont;
            label.TextWrapping = TextWrapping.NoWrap;
            label.TextTrimming = TextTrimming.CharacterEllipsis;
            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(dot);
            sp.Children.Add(label);
            Border b = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(sk == SkinStyleKind.AnimeDiary ? 12 : (sk == SkinStyleKind.ModernGlass ? 8 : 0)),
                Padding = new Thickness(10, 5, 10, 5),
                Margin = new Thickness(0, 5, 0, 0),
                SnapsToDevicePixels = true,
                Child = sp
            };
            b.SetResourceReference(Border.BackgroundProperty, sk == SkinStyleKind.ModernGlass ? "Bd.Sidebar2" : "Bd.BarTrack");
            b.SetResourceReference(Border.BorderBrushProperty, "Bd.Border");
            return b;
        }

        private static void SetDot(Ellipse dot, string tone)
        {
            if (dot == null) return;
            Color c = Ui.Tone(tone);
            dot.Fill = ThemeManager.Brush(c);
            dot.Effect = tone == "good" ? new DropShadowEffect { BlurRadius = 8, ShadowDepth = 0, Color = c, Opacity = 0.9 } : null;
        }

        private void AddNavButton(StackPanel parent, string key, string simpleTitle, string proTitle, bool proOnly)
        {
            SkinStyleKind sk = Ui.CurrentKind;
            Button btn = new Button();
            btn.Style = Ui.StyleOf("Bd.NavButton");
            Grid content = new Grid();
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Border bandBar = new Border
            {
                Width = sk == SkinStyleKind.ModernGlass ? 3 : 4,
                Height = sk == SkinStyleKind.ModernGlass ? 16 : 20,
                CornerRadius = new CornerRadius(sk == SkinStyleKind.ModernGlass || sk == SkinStyleKind.AnimeDiary ? 2 : 0),
                Margin = new Thickness(-4, -2, 8, -2),
                Background = ThemeManager.Brush(BandColors.ForTab(key))
            };
            content.Children.Add(bandBar);

            if (sk == SkinStyleKind.PixelStage)
            {
                Image ico = PixelArt.Icon(BandColors.IconForTab(key), 16, 16);
                ico.Margin = new Thickness(0, 0, 9, 0);
                Grid.SetColumn(ico, 1);
                content.Children.Add(ico);
            }
            else
            {
                TextBlock gl = new TextBlock
                {
                    Text = Ui.GlyphForIcon(BandColors.IconForTab(key)),
                    FontFamily = sk == SkinStyleKind.CyberTerminal ? Ui.MonoFont : Ui.SansFont,
                    FontSize = sk == SkinStyleKind.CyberTerminal ? 11.5 : 13,
                    Foreground = ThemeManager.Brush(BandColors.ForTab(key)),
                    Margin = new Thickness(0, 0, 9, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(gl, 1);
                content.Children.Add(gl);
            }

            TextBlock lbl = Ui.Text(_isSimpleMode ? simpleTitle : proTitle, 12.5, sk == SkinStyleKind.ModernGlass ? FontWeights.SemiBold : FontWeights.Bold, "Bd.Text");
            lbl.TextWrapping = TextWrapping.NoWrap;
            RegisterDualText(lbl, simpleTitle, proTitle);
            if (key == "settings")
            {
                StackPanel lblWrap = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                lblWrap.Children.Add(lbl);
                _navTaskBadge = Ui.Text("", 11, FontWeights.Black, "Bd.Warn");
                _navTaskBadge.Margin = new Thickness(5, 0, 0, 0);
                _navTaskBadge.TextWrapping = TextWrapping.NoWrap;
                lblWrap.Children.Add(_navTaskBadge);
                Grid.SetColumn(lblWrap, 2);
                content.Children.Add(lblWrap);
            }
            else
            {
                Grid.SetColumn(lbl, 2);
                content.Children.Add(lbl);
            }

            TextBlock arr = new TextBlock
            {
                Text = sk == SkinStyleKind.ModernGlass ? "•" : (sk == SkinStyleKind.AnimeDiary ? "♡" : "▶"),
                FontFamily = Ui.MonoFont,
                FontSize = 10,
                Foreground = ThemeManager.Brush(BandColors.ForTab(key)),
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Collapsed
            };
            Grid.SetColumn(arr, 3);
            content.Children.Add(arr);

            btn.Content = content;
            btn.Click += delegate { SwitchTab(key); };
            if (proOnly) ProOnly(btn);
            _navButtons[key] = btn;
            _navLabels[key] = lbl;
            _navArrows[key] = arr;
            parent.Children.Add(btn);
        }

        private void SwitchTab(string key)
        {
            _activeTab = key;
            foreach (KeyValuePair<string, UIElement> kv in _tabViews)
            {
                kv.Value.Visibility = (kv.Key == key) ? Visibility.Visible : Visibility.Collapsed;
            }
            foreach (KeyValuePair<string, Button> kv in _navButtons)
            {
                bool active = (kv.Key == key);
                if (active)
                {
                    kv.Value.SetResourceReference(Control.BackgroundProperty, "Bd.Popover");
                    kv.Value.Tag = "active";
                    _navLabels[kv.Key].SetResourceReference(TextBlock.ForegroundProperty, "Bd.Text");
                }
                else
                {
                    kv.Value.Background = Ui.CurrentKind == SkinStyleKind.PixelStage ? (Brush)FindResource("Bd.Sidebar2") : Brushes.Transparent;
                    kv.Value.Tag = "idle";
                    _navLabels[kv.Key].SetResourceReference(TextBlock.ForegroundProperty, "Bd.Text");
                }
                if (_navArrows.ContainsKey(kv.Key))
                {
                    _navArrows[kv.Key].Visibility = active ? Visibility.Visible : Visibility.Collapsed;
                }
            }
            if (key == "overview") Fire(RefreshLiveStatusAsync(false));
            else if (key == "qqlogin") Fire(RefreshNtqqAsync());
            else if (key == "traces") Fire(LoadTracesAsync());
            else if (key == "memory") Fire(LoadMemoryOverviewAsync(false));
            else if (key == "collections") Fire(LoadCollectionsTabAsync());
            else if (key == "persona") Fire(LoadPersonaAsync());
            else if (key == "settings") Fire(LoadConfigAsync());
        }

        private string GetSelectedChatKey()
        {
            if (_chatKeyBox == null) return "";
            return (_chatKeyBox.Text ?? "").Trim();
        }

        private void SetSelectedChatKey(string ck)
        {
            if (_chatKeyBox == null || string.IsNullOrEmpty(ck)) return;
            _suppressChatKeyChange = true;
            try
            {
                if (!_chatKeyBox.Items.Contains(ck)) _chatKeyBox.Items.Add(ck);
                _chatKeyBox.Text = ck;
            }
            finally
            {
                _suppressChatKeyChange = false;
            }
        }

        private Border BuildTopBar()
        {
            Border bar = new Border
            {
                BorderThickness = new Thickness(0, 0, 0, 2),
                Padding = new Thickness(14, 8, 14, 8)
            };
            bar.SetResourceReference(Border.BackgroundProperty, "Bd.Sidebar");
            bar.SetResourceReference(Border.BorderBrushProperty, "Bd.Border");

            DockPanel g = new DockPanel { LastChildFill = true };

            WrapPanel right = new WrapPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };

            // One-click Simple / Detailed (简洁 / 详细) UI Mode Toggle Button!
            StackPanel modeContent = new StackPanel { Orientation = Orientation.Horizontal };
            bool usePxModeIco = Ui.CurrentKind == SkinStyleKind.PixelStage;
            _uiModeIcon = PixelArt.Icon(_isSimpleMode ? "modeSimple" : "modePro", 14, 14);
            _uiModeIcon.Margin = new Thickness(0, 0, 5, 0);
            _uiModeIcon.VerticalAlignment = VerticalAlignment.Center;
            _uiModeIcon.Visibility = usePxModeIco ? Visibility.Visible : Visibility.Collapsed;
            modeContent.Children.Add(_uiModeIcon);
            _uiModeGlyph = new TextBlock
            {
                Text = _isSimpleMode ? (Ui.CurrentKind == SkinStyleKind.CyberTerminal ? "[S]" : "✦") : (Ui.CurrentKind == SkinStyleKind.CyberTerminal ? "[P]" : "⚙"),
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 5, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = usePxModeIco ? Visibility.Collapsed : Visibility.Visible
            };
            modeContent.Children.Add(_uiModeGlyph);
            _uiModeLabel = new TextBlock { Text = _isSimpleMode ? "简洁模式" : "详细模式", VerticalAlignment = VerticalAlignment.Center };
            modeContent.Children.Add(_uiModeLabel);
            _uiModeBtn = Ui.Btn("", null);
            _uiModeBtn.Content = modeContent;
            _uiModeBtn.Padding = new Thickness(8, 5, 8, 5);
            _uiModeBtn.Margin = new Thickness(0, 2, 5, 2);
            _uiModeBtn.Click += delegate { ToggleUiMode(); };
            right.Children.Add(_uiModeBtn);

            Button sleepBtn = Ui.IconBtn("moon", "睡眠整理", null);
            sleepBtn.Padding = new Thickness(8, 5, 8, 5);
            sleepBtn.Margin = new Thickness(0, 2, 5, 2);
            sleepBtn.ToolTip = "立即触发后台睡眠时间记忆整理与事实提炼";
            sleepBtn.Click += async delegate { await TriggerConsolidateAsync(); };
            right.Children.Add(ProOnly(sleepBtn));

            _themeBtn = Ui.Btn("🎨 " + ThemeManager.CurrentSkinLabel() + " ▾", null);
            _themeBtn.Padding = new Thickness(8, 5, 8, 5);
            _themeBtn.Margin = new Thickness(0, 2, 5, 2);
            _themeBtn.Click += delegate { OpenSkinPickerMenu(); };
            _themeBtn.MouseRightButtonUp += delegate { CycleTheme(); };
            right.Children.Add(_themeBtn);

            Button webBtn = Ui.IconBtn("globe", "WebUI", null);
            webBtn.Padding = new Thickness(8, 5, 8, 5);
            webBtn.Margin = new Thickness(0, 2, 5, 2);
            webBtn.ToolTip = "在浏览器打开完整管理控台 WebUI";
            webBtn.Click += delegate { OpenBrowserWebUi(); };
            right.Children.Add(webBtn);

            Button personaBtn = DualIconBtn("pen", "修改人设", "编辑人格", "primary");
            personaBtn.Padding = new Thickness(9, 5, 9, 5);
            personaBtn.Margin = new Thickness(0, 2, 0, 2);
            personaBtn.Click += delegate { SwitchTab("persona"); };
            right.Children.Add(personaBtn);
            DockPanel.SetDock(right, Dock.Right);
            g.Children.Add(right);

            WrapPanel left = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            TextBlock ckLbl = Ui.Text(_isSimpleMode ? "当前会话" : "SESSION", 11.5, FontWeights.Black, "Bd.Muted");
            ckLbl.FontFamily = Ui.MonoFont;
            ckLbl.Margin = new Thickness(0, 0, 6, 0);
            RegisterDualText(ckLbl, "当前会话", "SESSION");
            left.Children.Add(ckLbl);
            _chatKeyBox = Ui.Combo(158, true, null);
            _chatKeyBox.FontFamily = Ui.MonoFont;
            _chatKeyBox.Text = "group:123456789";
            _chatKeyBox.Margin = new Thickness(0, 2, 5, 2);
            _chatKeyBox.SelectionChanged += async delegate
            {
                if (_suppressChatKeyChange || _chatKeyBox.SelectedItem == null) return;
                _suppressChatKeyChange = true;
                _chatKeyBox.Text = _chatKeyBox.SelectedItem.ToString();
                _suppressChatKeyChange = false;
                await RefreshAllTabsAsync();
            };
            _chatKeyBox.KeyUp += async delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter) await RefreshAllTabsAsync();
            };
            left.Children.Add(_chatKeyBox);

            Button refreshBtn = Ui.IconBtn("refresh", "刷新", null);
            refreshBtn.Padding = new Thickness(8, 5, 8, 5);
            refreshBtn.Margin = new Thickness(0, 2, 5, 2);
            refreshBtn.ToolTip = "刷新所有面板状态与记忆数据";
            refreshBtn.Click += async delegate { await RefreshAllTabsAsync(); };
            left.Children.Add(refreshBtn);

            Button checkBtn = DualIconBtn("shield", "体检修复", "自检", null);
            checkBtn.Padding = new Thickness(8, 5, 8, 5);
            checkBtn.Margin = new Thickness(0, 2, 5, 2);
            checkBtn.ToolTip = "执行全链路主动体检并自动修复离线服务";
            checkBtn.Click += async delegate { await RunManualSelfCheckAsync(); };
            left.Children.Add(checkBtn);

            Button sweepBtn = DualIconBtn("star", "清理对话", "归档会话", null);
            sweepBtn.Padding = new Thickness(8, 5, 8, 5);
            sweepBtn.Margin = new Thickness(0, 2, 5, 2);
            sweepBtn.ToolTip = "一键归档收起左侧边栏已完成或闲置的 QQ 机器人后台会话（完整保留记忆与思考记录）";
            sweepBtn.Click += async delegate { await SweepEpisodesNowAsync(); };
            left.Children.Add(sweepBtn);

            _topMuteBtn = Ui.IconBtn("mute", "静音", null);
            _topMuteBtn.Padding = new Thickness(8, 5, 8, 5);
            _topMuteBtn.Margin = new Thickness(0, 2, 6, 2);
            _topMuteBtn.ToolTip = "一键切换全局聊天静音 (30 分钟)";
            _topMuteBtn.Click += async delegate { await ToggleGlobalMuteAsync(); };
            left.Children.Add(_topMuteBtn);
            g.Children.Add(left);

            bar.Child = g;
            UpdateThemeButton();
            UpdateUiModeButtonVisual();
            return bar;
        }

        private UIElement BuildToast()
        {
            _toastText = Ui.Text("", 12.5, FontWeights.Bold, "Bd.Text");
            _toastText.MaxWidth = 460;
            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal };
            Image star = PixelArt.Icon("star", 15, 15);
            star.Margin = new Thickness(0, 0, 8, 0);
            sp.Children.Add(star);
            sp.Children.Add(_toastText);

            Grid framed = Ui.PixelFrame(sp, BandColors.Popipa, BandColors.Hhw, "Bd.Popover", new Thickness(12, 9, 14, 9));
            _toastBanner = new Border
            {
                Margin = new Thickness(24),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Visibility = Visibility.Collapsed,
                Child = framed
            };
            return _toastBanner;
        }

        private UIElement BuildModal()
        {
            _modalLayer = new Grid { Visibility = Visibility.Collapsed, Background = new SolidColorBrush(Color.FromArgb(165, 6, 7, 18)) };
            _modalLayer.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.OriginalSource == _modalLayer) CloseModal(false);
            };
            _modalLayer.KeyUp += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape) CloseModal(false);
            };

            StackPanel body = new StackPanel { Width = 380 };
            _modalTitle = Ui.Text("确认操作", 15, FontWeights.Black, "Bd.Text");
            _modalTitle.HorizontalAlignment = HorizontalAlignment.Center;
            _modalTitle.TextAlignment = TextAlignment.Center;
            _modalTitle.Margin = new Thickness(0, 2, 0, 8);
            body.Children.Add(_modalTitle);
            body.Children.Add(Ui.DitherDivider(new Thickness(0, 0, 0, 10)));
            _modalMsg = Ui.Text("", 12.5, FontWeights.SemiBold, "Bd.Muted");
            _modalMsg.TextAlignment = TextAlignment.Center;
            _modalMsg.Margin = new Thickness(0, 0, 0, 16);
            body.Children.Add(_modalMsg);
            StackPanel btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            Button cancel = Ui.Btn("再想想", null);
            cancel.Click += delegate { CloseModal(false); };
            btns.Children.Add(cancel);
            _modalOk = Ui.Btn("确定", "primary");
            _modalOk.Margin = new Thickness(0);
            _modalOk.Click += delegate { CloseModal(true); };
            btns.Children.Add(_modalOk);
            body.Children.Add(btns);

            Grid holder = Ui.PixelFrame(body, BandColors.Roselia, BandColors.Popipa, "Bd.Card", new Thickness(20, 16, 20, 16));
            holder.HorizontalAlignment = HorizontalAlignment.Center;
            holder.VerticalAlignment = VerticalAlignment.Center;
            _modalLayer.Children.Add(holder);
            return _modalLayer;
        }

        // ==================== SHARED REFRESH ====================
        private async Task RefreshAllTabsAsync()
        {
            await RefreshLiveStatusAsync(true);
            await LoadConfigAsync();
            await LoadMemoryOverviewAsync(false);
            await LoadPersonaAsync();
            await LoadTracesAsync();
        }

        private static string FmtClock(double tsMs)
        {
            if (tsMs <= 0) return "--:--:--";
            return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMilliseconds(tsMs).ToLocalTime().ToString("HH:mm:ss");
        }

        private static string FmtDateTime(double tsMs)
        {
            if (tsMs <= 0) return "-";
            return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMilliseconds(tsMs).ToLocalTime().ToString("MM-dd HH:mm:ss");
        }

        private static string JoinList(ArrayList arr)
        {
            List<string> parts = new List<string>();
            for (int i = 0; i < arr.Count; i++)
            {
                if (arr[i] != null) parts.Add(arr[i].ToString());
            }
            return string.Join(", ", parts.ToArray());
        }

        private static string[] SplitCsv(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return new string[0];
            return raw.Split(new char[] { ',', ';', ' ', '\t', '\r', '\n', '，' }, StringSplitOptions.RemoveEmptyEntries);
        }

        private static int Pct(double part, double total)
        {
            if (total <= 0) return 0;
            return (int)Math.Max(0, Math.Min(100, Math.Round(part / total * 100.0)));
        }
    }
}
