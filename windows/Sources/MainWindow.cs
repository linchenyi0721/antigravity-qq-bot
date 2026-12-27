// Native Windows WPF Dark Aurora Studio Window + System Tray Controller (AntigravityQQAgent.exe).
// 1:1 Windows counterpart to macos/Sources/{App,WorkspaceViews,QQLoginView,Theme}.swift.
// Compiles cleanly with Windows built-in .NET Framework 4.x csc.exe (zero external SDK/NuGet).

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace AntigravityQQStudio
{
    public static class AuroraPalette
    {
        public static readonly Color BgDark = Color.FromRgb(6, 9, 17);
        public static readonly Color SidebarBg = Color.FromRgb(10, 14, 27);
        public static readonly Color TopbarBg = Color.FromRgb(12, 17, 32);
        public static readonly Color CardBg = Color.FromRgb(16, 23, 43);
        public static readonly Color CardAltBg = Color.FromRgb(21, 30, 56);
        public static readonly Color InputBg = Color.FromRgb(8, 12, 24);
        public static readonly Color BorderSubtle = Color.FromArgb(46, 148, 163, 210);
        public static readonly Color TextPrimary = Color.FromRgb(238, 243, 255);
        public static readonly Color TextMuted = Color.FromRgb(147, 164, 204);
        public static readonly Color AccentCyan = Color.FromRgb(56, 189, 248);
        public static readonly Color AccentIndigo = Color.FromRgb(129, 140, 248);
        public static readonly Color AccentTeal = Color.FromRgb(45, 212, 191);
        public static readonly Color AccentGreen = Color.FromRgb(74, 222, 128);
        public static readonly Color AccentAmber = Color.FromRgb(251, 191, 36);
        public static readonly Color AccentRose = Color.FromRgb(251, 113, 133);

        public static SolidColorBrush BrushOf(Color c)
        {
            SolidColorBrush b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }
    }

    public sealed class MainWindow : Window
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private readonly BackendClient _client;
        private readonly DispatcherTimer _pollTimer;
        private Forms.NotifyIcon _trayIcon;
        private Forms.ToolStripMenuItem _trayQqLine;
        private Forms.ToolStripMenuItem _trayModelLine;
        private Forms.ToolStripMenuItem _trayMuteBtn;
        private Forms.ToolStripMenuItem _trayCuaBtn;
        private Forms.ToolStripMenuItem _trayKeepAwakeBtn;
        private bool _allowRealExit;

        private string _activeTab = "qqlogin";
        private readonly Dictionary<string, Button> _navButtons = new Dictionary<string, Button>();
        private readonly Dictionary<string, UIElement> _tabViews = new Dictionary<string, UIElement>();

        // Topbar & Sidebar status widgets
        private ComboBox _chatKeyBox;
        private bool _suppressChatKeyChange;
        private Border _dotQq;
        private TextBlock _lblQq;
        private Border _dotWs;
        private TextBlock _lblWs;
        private Border _dotModel;
        private TextBlock _lblModel;
        private Border _toastBanner;
        private TextBlock _toastText;
        private DispatcherTimer _toastTimer;

        // Tab 1: QQ Login widgets
        private TextBlock _qrStateBadge;
        private Image _qrImage;
        private TextBlock _qrPlaceholder;
        private TextBlock _qrHintText;
        private TextBox _ntqqLogsBox;
        private TextBlock _qqAccountSummary;

        // Tab 2: Overview widgets
        private readonly TextBlock[] _kpiValues = new TextBlock[6];
        private TextBox _selfCheckBox;
        private TextBox _liveEventsBox;
        private TextBox _diagJsonBox;
        private Button _muteToggleBtn;

        // Tab 3: Traces widgets
        private ListBox _traceListBox;
        private CheckBox _traceAllChatsChk;
        private ArrayList _loadedTraces = new ArrayList();
        private string _selectedTraceId = "";
        private TextBox _traceThinkingBox;
        private TextBox _tracePromptBox;

        // Tab 4: Memory widgets
        private TextBox _coreGroupBox;
        private TextBox _coreNotesBox;
        private TextBox _factsListBox;
        private TextBox _newFactBox;
        private TextBox _recallQueryBox;
        private TextBox _recallResultBox;

        // Tab 5: Persona widgets
        private TextBox _personaEditorBox;
        private ComboBox _personaBackupCombo;

        // Tab 6: Settings widgets
        private TextBox _cfgOwnerBox;
        private TextBox _cfgGroupsBox;
        private TextBox _cfgPrivateBox;
        private TextBox _cfgDenyUsersBox;
        private TextBox _cfgBotNamesBox;
        private TextBox _cfgModelBox;
        private TextBox _cfgConsModelBox;
        private ComboBox _cfgTransportCombo;
        private TextBox _cfgRevPortBox;
        private CheckBox _cfgPersonaDrivenChk;
        private CheckBox _cfgProactiveChk;
        private TextBox _cfgActiveProbBox;
        private TextBox _cfgAmbientProbBox;
        private TextBox _cfgMaxWakesHrBox;
        private TextBox _cfgMaxSendsMinBox;
        private CheckBox _cfgWebSearchChk;
        private CheckBox _cfgBrowserChk;
        private CheckBox _cfgCuaChk;
        private CheckBox _cfgCuaGroupChk;
        private CheckBox _cfgKeepAwakeChk;
        private TextBlock _cuaHealthLabel;

        // Tab 7: Simulator widgets
        private TextBox _simSenderBox;
        private TextBox _simInputBox;
        private TextBox _simOutputBox;

        // Cached state flags for tray
        private bool _isGlobalMuted;
        private bool _isCuaEnabled;
        private bool _isKeepAwakeEnabled;
        private bool _wasQqOnlineOnce;
        private long _lastOfflineAlertMs;

        public MainWindow(BackendClient client, bool startMinimized)
        {
            _client = client;
            Title = "Antigravity QQ Agent Studio (Windows Native)";
            Width = 1200;
            Height = 800;
            MinWidth = 980;
            MinHeight = 640;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = AuroraPalette.BrushOf(AuroraPalette.BgDark);
            Foreground = AuroraPalette.BrushOf(AuroraPalette.TextPrimary);
            FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
            FontSize = 13;

            TryLoadWindowIcon();
            Content = BuildRootShell();
            InitSystemTray();

            SourceInitialized += OnWindowSourceInitialized;
            Closing += OnWindowClosing;

            _pollTimer = new DispatcherTimer();
            _pollTimer.Interval = TimeSpan.FromSeconds(4);
            _pollTimer.Tick += async delegate
            {
                await RefreshLiveStatusAsync(false);
                if (_activeTab == "traces") await LoadTracesAsync();
                else if (_activeTab == "memory") await LoadMemoryOverviewAsync();
            };

            Loaded += async delegate
            {
                if (startMinimized)
                {
                    Hide();
                }
                ShowToast("正在连接本地 QQ Gateway 与无头内核...");
                await _client.EnsureLocalServicesAsync();
                await RefreshAllTabsAsync();
                await AutoRecoverNtqqOnLaunchAsync();
                _pollTimer.Start();
            };
        }

        private void TryLoadWindowIcon()
        {
            try
            {
                string exePath = Process.GetCurrentProcess().MainModule.FileName;
                string icoPath = Path.Combine(Path.GetDirectoryName(exePath), "AppIcon.ico");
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

        private void OnWindowSourceInitialized(object sender, EventArgs e)
        {
            try
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                int useDark = 1;
                DwmSetWindowAttribute(hwnd, 20, ref useDark, sizeof(int));
                DwmSetWindowAttribute(hwnd, 19, ref useDark, sizeof(int));
            }
            catch { }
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

        private void InitSystemTray()
        {
            _trayIcon = new Forms.NotifyIcon();
            _trayIcon.Text = "Antigravity QQ Agent Studio";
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
            _trayQqLine = new Forms.ToolStripMenuItem("🟡 QQ: 检查中...") { Enabled = false };
            _trayModelLine = new Forms.ToolStripMenuItem("模型: gemini-helium-low") { Enabled = false };
            menu.Items.Add(_trayQqLine);
            menu.Items.Add(_trayModelLine);
            menu.Items.Add(new Forms.ToolStripSeparator());

            menu.Items.Add("打开桌面主控台", null, delegate { RestoreMainWindow(); });
            menu.Items.Add("一键全链路自检与修复", null, async delegate
            {
                RestoreMainWindow();
                await RunManualSelfCheckAsync();
            });
            menu.Items.Add("在浏览器打开完整 WebUI", null, delegate { OpenBrowserWebUi(); });
            menu.Items.Add("刷新 QQ 登录二维码", null, async delegate
            {
                RestoreMainWindow();
                SwitchTab("qqlogin");
                await RequestQrCodeAsync();
            });
            menu.Items.Add(new Forms.ToolStripSeparator());

            _trayMuteBtn = new Forms.ToolStripMenuItem("一键全局静音 30 分钟", null, async delegate { await ToggleGlobalMuteAsync(); });
            _trayCuaBtn = new Forms.ToolStripMenuItem("开启桌面操控 (CUA)", null, async delegate { await QuickToggleCuaAsync(); });
            _trayKeepAwakeBtn = new Forms.ToolStripMenuItem("开启防息屏保活", null, async delegate { await QuickToggleKeepAwakeAsync(); });
            menu.Items.Add(_trayMuteBtn);
            menu.Items.Add(_trayCuaBtn);
            menu.Items.Add(_trayKeepAwakeBtn);
            menu.Items.Add(new Forms.ToolStripSeparator());

            menu.Items.Add("退出 QQ Agent Studio", null, delegate
            {
                _allowRealExit = true;
                Close();
                Application.Current.Shutdown();
            });

            _trayIcon.ContextMenuStrip = menu;
            _trayIcon.DoubleClick += delegate { RestoreMainWindow(); };
            _trayIcon.Visible = true;
        }

        private void RestoreMainWindow()
        {
            Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
        }

        private void OpenBrowserWebUi()
        {
            try
            {
                Process.Start(new ProcessStartInfo(_client.BuildWebUiUrl()) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                ShowToast("打开浏览器失败: " + ex.Message);
            }
        }

        private void ShowToast(string message)
        {
            if (_toastText == null || _toastBanner == null) return;
            _toastText.Text = message;
            _toastBanner.Visibility = Visibility.Visible;
            if (_toastTimer == null)
            {
                _toastTimer = new DispatcherTimer();
                _toastTimer.Interval = TimeSpan.FromSeconds(3);
                _toastTimer.Tick += delegate
                {
                    _toastBanner.Visibility = Visibility.Collapsed;
                    _toastTimer.Stop();
                };
            }
            _toastTimer.Stop();
            _toastTimer.Start();
        }

        private UIElement BuildRootShell()
        {
            Grid root = new Grid();

            Grid shell = new Grid();
            shell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(236) });
            shell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border sidebar = BuildSidebar();
            Grid.SetColumn(sidebar, 0);
            shell.Children.Add(sidebar);

            Grid mainCol = new Grid();
            mainCol.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            mainCol.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Border topbar = BuildTopBar();
            Grid.SetRow(topbar, 0);
            mainCol.Children.Add(topbar);

            Grid contentHost = new Grid();
            contentHost.Margin = new Thickness(20, 16, 20, 20);
            RegisterTabView(contentHost, "qqlogin", BuildQqLoginTab());
            RegisterTabView(contentHost, "overview", BuildOverviewTab());
            RegisterTabView(contentHost, "traces", BuildTracesTab());
            RegisterTabView(contentHost, "memory", BuildMemoryTab());
            RegisterTabView(contentHost, "persona", BuildPersonaTab());
            RegisterTabView(contentHost, "settings", BuildSettingsTab());
            RegisterTabView(contentHost, "simulator", BuildSimulatorTab());

            Grid.SetRow(contentHost, 1);
            mainCol.Children.Add(contentHost);

            Grid.SetColumn(mainCol, 1);
            shell.Children.Add(mainCol);
            root.Children.Add(shell);

            // Floating bottom-right toast notification
            _toastText = new TextBlock
            {
                Foreground = Brushes.White,
                FontWeight = FontWeights.SemiBold,
                FontSize = 12.5
            };
            _toastBanner = new Border
            {
                Background = AuroraPalette.BrushOf(Color.FromRgb(20, 34, 61)),
                BorderBrush = AuroraPalette.BrushOf(AuroraPalette.AccentCyan),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 10, 16, 10),
                Margin = new Thickness(24),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Visibility = Visibility.Collapsed,
                Child = _toastText
            };
            root.Children.Add(_toastBanner);

            SwitchTab("qqlogin");
            return root;
        }

        private void RegisterTabView(Grid host, string key, UIElement view)
        {
            _tabViews[key] = view;
            view.Visibility = Visibility.Collapsed;
            host.Children.Add(view);
        }

        private Border BuildSidebar()
        {
            Border side = new Border
            {
                Background = AuroraPalette.BrushOf(AuroraPalette.SidebarBg),
                BorderBrush = AuroraPalette.BrushOf(AuroraPalette.BorderSubtle),
                BorderThickness = new Thickness(0, 0, 1, 0),
                Padding = new Thickness(12, 16, 12, 14)
            };

            DockPanel dock = new DockPanel { LastChildFill = false };

            // Brand Header
            StackPanel brandRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(6, 0, 6, 14) };
            LinearGradientBrush logoGrad = new LinearGradientBrush(AuroraPalette.AccentCyan, AuroraPalette.AccentIndigo, 45.0);
            Border logoBox = new Border
            {
                Width = 34,
                Height = 34,
                CornerRadius = new CornerRadius(9),
                Background = logoGrad,
                Margin = new Thickness(0, 0, 10, 0),
                Child = new TextBlock
                {
                    Text = "QQ",
                    Foreground = Brushes.White,
                    FontWeight = FontWeights.Black,
                    FontSize = 13,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            brandRow.Children.Add(logoBox);

            StackPanel brandTxt = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            brandTxt.Children.Add(new TextBlock { Text = "Antigravity QQ", FontWeight = FontWeights.Bold, FontSize = 14, Foreground = Brushes.White });
            brandTxt.Children.Add(new TextBlock { Text = "Native Windows · Aurora", FontSize = 11, Foreground = AuroraPalette.BrushOf(AuroraPalette.TextMuted) });
            brandRow.Children.Add(brandTxt);
            DockPanel.SetDock(brandRow, Dock.Top);
            dock.Children.Add(brandRow);

            // Nav Items
            StackPanel navStack = new StackPanel { Margin = new Thickness(0, 4, 0, 0) };
            AddNavButton(navStack, "qqlogin", "🐧  QQ 账号与登录");
            AddNavButton(navStack, "overview", "📊  总览与实时事件");
            AddNavButton(navStack, "traces", "🧠  思考过程与上下文");
            AddNavButton(navStack, "memory", "🗂️  四层记忆管理");
            AddNavButton(navStack, "persona", "✨  人格设定工作室");
            AddNavButton(navStack, "settings", "⚙️  模型与系统配置");
            AddNavButton(navStack, "simulator", "🧪  上下文沙盒调试");
            DockPanel.SetDock(navStack, Dock.Top);
            dock.Children.Add(navStack);

            // Footer Status Pills
            StackPanel footer = new StackPanel { Margin = new Thickness(2, 12, 2, 0) };
            footer.Children.Add(MakeStatusPill(out _dotQq, out _lblQq, "QQ 待检测"));
            footer.Children.Add(MakeStatusPill(out _dotWs, out _lblWs, "OneBot 等待连接"));
            footer.Children.Add(MakeStatusPill(out _dotModel, out _lblModel, "gemini-helium-low"));
            DockPanel.SetDock(footer, Dock.Bottom);
            dock.Children.Add(footer);

            side.Child = dock;
            return side;
        }

        private Border MakeStatusPill(out Border dot, out TextBlock label, string text)
        {
            dot = new Border
            {
                Width = 8,
                Height = 8,
                CornerRadius = new CornerRadius(4),
                Background = AuroraPalette.BrushOf(AuroraPalette.AccentAmber),
                Margin = new Thickness(0, 0, 7, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            label = new TextBlock
            {
                Text = text,
                FontSize = 11.5,
                Foreground = AuroraPalette.BrushOf(AuroraPalette.TextMuted),
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(dot);
            sp.Children.Add(label);

            return new Border
            {
                Background = AuroraPalette.BrushOf(AuroraPalette.CardAltBg),
                BorderBrush = AuroraPalette.BrushOf(AuroraPalette.BorderSubtle),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(10, 5, 10, 5),
                Margin = new Thickness(0, 5, 0, 0),
                Child = sp
            };
        }

        private void AddNavButton(StackPanel parent, string key, string title)
        {
            Button btn = new Button
            {
                Content = title,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Padding = new Thickness(12, 9, 12, 9),
                Margin = new Thickness(0, 2, 0, 2),
                BorderThickness = new Thickness(1),
                Cursor = System.Windows.Input.Cursors.Hand,
                FontSize = 13
            };
            btn.Click += delegate { SwitchTab(key); };
            _navButtons[key] = btn;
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
                kv.Value.Background = active
                    ? AuroraPalette.BrushOf(Color.FromArgb(38, 56, 189, 248))
                    : Brushes.Transparent;
                kv.Value.BorderBrush = active
                    ? AuroraPalette.BrushOf(Color.FromArgb(95, 56, 189, 248))
                    : Brushes.Transparent;
                kv.Value.Foreground = active
                    ? AuroraPalette.BrushOf(AuroraPalette.AccentCyan)
                    : AuroraPalette.BrushOf(AuroraPalette.TextMuted);
                kv.Value.FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
            }
            if (key == "overview") { var _ = RefreshLiveStatusAsync(false); }
            else if (key == "traces") { var _ = LoadTracesAsync(); }
            else if (key == "memory") { var _ = LoadMemoryOverviewAsync(); }
            else if (key == "persona") { var _ = LoadPersonaAsync(); }
            else if (key == "settings") { var _ = LoadConfigAsync(); }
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
                Background = AuroraPalette.BrushOf(AuroraPalette.TopbarBg),
                BorderBrush = AuroraPalette.BrushOf(AuroraPalette.BorderSubtle),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(20, 11, 20, 11)
            };

            DockPanel dock = new DockPanel();

            StackPanel left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            left.Children.Add(new TextBlock
            {
                Text = "当前会话：",
                Foreground = AuroraPalette.BrushOf(AuroraPalette.TextMuted),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            });
            _chatKeyBox = new ComboBox
            {
                Width = 215,
                IsEditable = true,
                Text = "group:123456789",
                FontSize = 12.5,
                Padding = new Thickness(7, 4, 7, 4)
            };
            _chatKeyBox.SelectionChanged += async delegate
            {
                if (_suppressChatKeyChange || _chatKeyBox.SelectedItem == null) return;
                _suppressChatKeyChange = true;
                _chatKeyBox.Text = _chatKeyBox.SelectedItem.ToString();
                _suppressChatKeyChange = false;
                await RefreshAllTabsAsync();
            };
            left.Children.Add(_chatKeyBox);

            Button refreshBtn = MakeButton("刷新数据", false);
            refreshBtn.Margin = new Thickness(8, 0, 0, 0);
            refreshBtn.Click += async delegate { await RefreshAllTabsAsync(); };
            left.Children.Add(refreshBtn);

            Button checkBtn = MakeButton("🩺 一键自检", false);
            checkBtn.Margin = new Thickness(8, 0, 0, 0);
            checkBtn.Click += async delegate { await RunManualSelfCheckAsync(); };
            left.Children.Add(checkBtn);
            DockPanel.SetDock(left, Dock.Left);
            dock.Children.Add(left);

            StackPanel right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            Button webBtn = MakeButton("🌐 浏览器 WebUI", false);
            webBtn.Margin = new Thickness(0, 0, 8, 0);
            webBtn.Click += delegate { OpenBrowserWebUi(); };
            right.Children.Add(webBtn);

            Button sleepBtn = MakeButton("🌙 立即睡眠整理", false);
            sleepBtn.Margin = new Thickness(0, 0, 8, 0);
            sleepBtn.Click += async delegate { await TriggerConsolidateAsync(); };
            right.Children.Add(sleepBtn);

            Button personaBtn = MakeButton("✨ 编辑人格", true);
            personaBtn.Click += delegate { SwitchTab("persona"); };
            right.Children.Add(personaBtn);

            DockPanel.SetDock(right, Dock.Right);
            dock.Children.Add(right);

            bar.Child = dock;
            return bar;
        }

        private Border MakeCard(string title, UIElement body)
        {
            StackPanel sp = new StackPanel();
            if (!string.IsNullOrEmpty(title))
            {
                sp.Children.Add(new TextBlock
                {
                    Text = title,
                    Foreground = AuroraPalette.BrushOf(AuroraPalette.AccentTeal),
                    FontWeight = FontWeights.Bold,
                    FontSize = 13.5,
                    Margin = new Thickness(0, 0, 0, 10)
                });
            }
            sp.Children.Add(body);
            return new Border
            {
                Background = AuroraPalette.BrushOf(AuroraPalette.CardBg),
                BorderBrush = AuroraPalette.BrushOf(AuroraPalette.BorderSubtle),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(13),
                Padding = new Thickness(16),
                Margin = new Thickness(0, 0, 0, 14),
                Child = sp
            };
        }

        private TextBox MakeInputBox(string initial, double width)
        {
            TextBox tb = new TextBox
            {
                Text = initial ?? "",
                Background = AuroraPalette.BrushOf(AuroraPalette.InputBg),
                Foreground = AuroraPalette.BrushOf(AuroraPalette.TextPrimary),
                CaretBrush = Brushes.White,
                BorderBrush = AuroraPalette.BrushOf(AuroraPalette.BorderSubtle),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(9, 6, 9, 6),
                FontSize = 12.5
            };
            if (width > 0) tb.Width = width;
            return tb;
        }

        private TextBox MakeMultilineBox(double minHeight, bool readOnly)
        {
            return new TextBox
            {
                MinHeight = minHeight,
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                IsReadOnly = readOnly,
                FontFamily = new FontFamily("Consolas, Microsoft YaHei UI"),
                FontSize = 12,
                Background = AuroraPalette.BrushOf(AuroraPalette.InputBg),
                Foreground = AuroraPalette.BrushOf(AuroraPalette.TextPrimary),
                CaretBrush = Brushes.White,
                BorderBrush = AuroraPalette.BrushOf(AuroraPalette.BorderSubtle),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 8, 10, 8)
            };
        }

        private Button MakeButton(string text, bool primary)
        {
            Brush bg = primary
                ? (Brush)new LinearGradientBrush(Color.FromRgb(14, 165, 233), Color.FromRgb(99, 102, 241), 0.0)
                : AuroraPalette.BrushOf(AuroraPalette.CardAltBg);
            return new Button
            {
                Content = text,
                Background = bg,
                Foreground = Brushes.White,
                BorderBrush = primary ? Brushes.Transparent : AuroraPalette.BrushOf(AuroraPalette.BorderSubtle),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(13, 7, 13, 7),
                FontWeight = FontWeights.SemiBold,
                FontSize = 12.5,
                Cursor = System.Windows.Input.Cursors.Hand
            };
        }

        // ==================== TAB 1: QQ LOGIN ====================
        private UIElement BuildQqLoginTab()
        {
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(390) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left QR Hero Card
            StackPanel leftStack = new StackPanel();
            DockPanel hdr = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
            _qrStateBadge = new TextBlock
            {
                Text = "检测中",
                Foreground = AuroraPalette.BrushOf(AuroraPalette.AccentAmber),
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(_qrStateBadge, Dock.Right);
            hdr.Children.Add(_qrStateBadge);
            hdr.Children.Add(new TextBlock
            {
                Text = "Windows 原生无头 QQ 扫码登录",
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White
            });
            leftStack.Children.Add(hdr);

            leftStack.Children.Add(new TextBlock
            {
                Text = "直连官方 Windows QQNT wrapper.node · 零 Docker · 免云端签名服",
                FontSize = 11.5,
                TextWrapping = TextWrapping.Wrap,
                Foreground = AuroraPalette.BrushOf(AuroraPalette.TextMuted),
                Margin = new Thickness(0, 0, 0, 14)
            });

            Grid qrBoxGrid = new Grid { Width = 236, Height = 236 };
            _qrImage = new Image { Width = 216, Height = 216, Stretch = Stretch.Uniform };
            RenderOptions.SetBitmapScalingMode(_qrImage, BitmapScalingMode.NearestNeighbor);
            _qrPlaceholder = new TextBlock
            {
                Text = "点击下方「获取 / 刷新二维码」\n启动 Windows 无头 QQ 内核",
                Foreground = AuroraPalette.BrushOf(Color.FromRgb(65, 75, 95)),
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                FontSize = 12.5
            };
            qrBoxGrid.Children.Add(_qrPlaceholder);
            qrBoxGrid.Children.Add(_qrImage);

            Border qrWhiteFrame = new Border
            {
                Width = 244,
                Height = 244,
                CornerRadius = new CornerRadius(16),
                Background = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 12),
                Child = qrBoxGrid
            };
            leftStack.Children.Add(qrWhiteFrame);

            _qrHintText = new TextBlock
            {
                Text = "正在检测本地 127.0.0.1:3191 守护进程...",
                Foreground = AuroraPalette.BrushOf(AuroraPalette.TextMuted),
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                FontSize = 12,
                Margin = new Thickness(0, 0, 0, 14)
            };
            leftStack.Children.Add(_qrHintText);

            WrapPanel btnRow = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center };
            Button qrBtn = MakeButton("获取 / 刷新二维码", true);
            qrBtn.Margin = new Thickness(4);
            qrBtn.Click += async delegate { await RequestQrCodeAsync(); };
            btnRow.Children.Add(qrBtn);

            Button restartBtn = MakeButton("重启内核", false);
            restartBtn.Margin = new Thickness(4);
            restartBtn.Click += async delegate { await PostNtqqActionAsync("/api/ntqq/restart", "正在重启无头 QQ 内核..."); };
            btnRow.Children.Add(restartBtn);

            Button stopBtn = MakeButton("停止", false);
            stopBtn.Margin = new Thickness(4);
            stopBtn.Click += async delegate { await PostNtqqActionAsync("/api/ntqq/stop", "已停止无头 QQ 内核"); };
            btnRow.Children.Add(stopBtn);
            leftStack.Children.Add(btnRow);

            Border leftCard = MakeCard(null, leftStack);
            Grid.SetColumn(leftCard, 0);
            grid.Children.Add(leftCard);

            // Right Account & Logs Card
            StackPanel rightStack = new StackPanel();
            _qqAccountSummary = new TextBlock
            {
                Text = "当前连接摘要：等待读取...",
                Foreground = AuroraPalette.BrushOf(AuroraPalette.TextPrimary),
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 20
            };
            WrapPanel setupActions = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
            Button refreshNtBtn = MakeButton("刷新协议连接状态", false);
            refreshNtBtn.Margin = new Thickness(0, 0, 8, 0);
            refreshNtBtn.Click += async delegate
            {
                await RefreshLiveStatusAsync(true);
            };
            setupActions.Children.Add(refreshNtBtn);

            Button startGwBtn = MakeButton("检查 / 启动本地 Gateway", false);
            startGwBtn.Click += async delegate
            {
                bool gwOk = await _client.CheckHealthAsync(_client.GatewayBase);
                if (gwOk)
                {
                    await RefreshLiveStatusAsync(true);
                    ShowToast("本地 Gateway 已在线且运行正常 (" + _client.GatewayBase + ")");
                    return;
                }
                if (_client.ReadConfiguredRuntimeMode() == "antigravity")
                {
                    ShowToast("Antigravity 模式下 Gateway 需在 Antigravity 内运行（请保持 Antigravity 开启并启用 QQ Agent 插件）");
                    return;
                }
                _client.SpawnDetachedNode("src/gateway/cli.mjs", "start");
                await Task.Delay(900);
                await RefreshLiveStatusAsync(true);
            };
            setupActions.Children.Add(startGwBtn);

            StackPanel acctBody = new StackPanel();
            acctBody.Children.Add(_qqAccountSummary);
            acctBody.Children.Add(setupActions);
            rightStack.Children.Add(MakeCard("Windows 原生自研无头 NTQQ 协议内核 (win-ntqq · 自研反向 WS)", acctBody));

            _ntqqLogsBox = MakeMultilineBox(280, true);
            rightStack.Children.Add(MakeCard("无头 QQ 内核实时日志", _ntqqLogsBox));

            Grid.SetColumn(rightStack, 2);
            grid.Children.Add(rightStack);

            sv.Content = grid;
            return sv;
        }

        // ==================== TAB 2: OVERVIEW ====================
        private UIElement BuildOverviewTab()
        {
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel sp = new StackPanel();

            string[] kpiLabels = new string[]
            {
                "有效长期记忆 (Tier-2/3)",
                "历史替代事实 (Graphiti)",
                "已画像活跃成员",
                "累计消息 / 待睡眠整理",
                "平均每轮 Prompt Tokens",
                "前缀缓存命中率"
            };
            UniformGridCompat kpiGrid = new UniformGridCompat(3);
            for (int i = 0; i < 6; i++)
            {
                TextBlock valBlock = new TextBlock
                {
                    Text = "-",
                    FontSize = 22,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White
                };
                _kpiValues[i] = valBlock;
                StackPanel cell = new StackPanel();
                cell.Children.Add(valBlock);
                cell.Children.Add(new TextBlock
                {
                    Text = kpiLabels[i],
                    FontSize = 11.5,
                    Foreground = AuroraPalette.BrushOf(AuroraPalette.TextMuted),
                    Margin = new Thickness(0, 4, 0, 0)
                });
                Border card = new Border
                {
                    Background = AuroraPalette.BrushOf(AuroraPalette.CardBg),
                    BorderBrush = AuroraPalette.BrushOf(AuroraPalette.BorderSubtle),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(12),
                    Padding = new Thickness(14, 12, 14, 12),
                    Margin = new Thickness(0, 0, 10, 10),
                    Child = cell
                };
                kpiGrid.AddChild(card);
            }
            sp.Children.Add(kpiGrid);

            WrapPanel opsBar = new WrapPanel { Margin = new Thickness(0, 2, 0, 12) };
            Button selfCheckBtn = MakeButton("🩺 立即全链路自检并自动修复", true);
            selfCheckBtn.Margin = new Thickness(0, 0, 8, 0);
            selfCheckBtn.Click += async delegate { await RunManualSelfCheckAsync(); };
            opsBar.Children.Add(selfCheckBtn);

            _muteToggleBtn = MakeButton("🔇 一键全局静音 30 分钟", false);
            _muteToggleBtn.Margin = new Thickness(0, 0, 8, 0);
            _muteToggleBtn.Click += async delegate { await ToggleGlobalMuteAsync(); };
            opsBar.Children.Add(_muteToggleBtn);

            Button reloadBtn = MakeButton("🔄 刷新诊断快照", false);
            reloadBtn.Click += async delegate { await RefreshAllTabsAsync(); };
            opsBar.Children.Add(reloadBtn);
            sp.Children.Add(opsBar);

            _selfCheckBox = MakeMultilineBox(150, true);
            _selfCheckBox.Text = "(每 60 秒后台自动巡检 0 Token · 点击上方「🩺 一键自检」可立即探活并自动修复)";
            sp.Children.Add(MakeCard("🩺 全链路主动自检与自愈巡检 (QQ 协议 / MSF / 反向 WS / AI 引擎 / 白名单)", _selfCheckBox));

            _liveEventsBox = MakeMultilineBox(180, true);
            sp.Children.Add(MakeCard("⚡ 实时消息收发与模型唤醒事件流", _liveEventsBox));

            _diagJsonBox = MakeMultilineBox(260, true);
            sp.Children.Add(MakeCard("Gateway 运行与记忆引擎实时快照 (/api/status)", _diagJsonBox));

            sv.Content = sp;
            return sv;
        }

        // ==================== TAB 3: TRACES ====================
        private UIElement BuildTracesTab()
        {
            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(320) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            DockPanel leftDock = new DockPanel();
            StackPanel leftTop = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
            Button reloadTracesBtn = MakeButton("刷新回合列表", false);
            reloadTracesBtn.Click += async delegate { await LoadTracesAsync(); };
            leftTop.Children.Add(reloadTracesBtn);

            _traceAllChatsChk = MakeCheck("显示全部会话轨迹");
            _traceAllChatsChk.IsChecked = true;
            _traceAllChatsChk.Checked += async delegate { await LoadTracesAsync(); };
            _traceAllChatsChk.Unchecked += async delegate { await LoadTracesAsync(); };
            leftTop.Children.Add(_traceAllChatsChk);
            DockPanel.SetDock(leftTop, Dock.Top);
            leftDock.Children.Add(leftTop);

            _traceListBox = new ListBox
            {
                Background = AuroraPalette.BrushOf(AuroraPalette.CardBg),
                Foreground = AuroraPalette.BrushOf(AuroraPalette.TextPrimary),
                BorderBrush = AuroraPalette.BrushOf(AuroraPalette.BorderSubtle),
                BorderThickness = new Thickness(1)
            };
            _traceListBox.SelectionChanged += async delegate { await LoadSelectedTraceDetailAsync(); };
            leftDock.Children.Add(_traceListBox);
            Grid.SetColumn(leftDock, 0);
            g.Children.Add(leftDock);

            ScrollViewer rightSv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel rightStack = new StackPanel();
            _traceThinkingBox = MakeMultilineBox(220, true);
            rightStack.Children.Add(MakeCard("Gemini 真实思考过程 (CoT) & 工具调用链", _traceThinkingBox));
            _tracePromptBox = MakeMultilineBox(280, true);
            rightStack.Children.Add(MakeCard("本轮发送给模型的完整 Prompt 上下文分段", _tracePromptBox));
            rightSv.Content = rightStack;
            Grid.SetColumn(rightSv, 2);
            g.Children.Add(rightSv);

            return g;
        }

        // ==================== TAB 4: MEMORY ====================
        private UIElement BuildMemoryTab()
        {
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel sp = new StackPanel();

            StackPanel coreStack = new StackPanel();
            coreStack.Children.Add(new TextBlock { Text = "群核心记忆块 (group_core, 硬上限 1200 字)：", Foreground = AuroraPalette.BrushOf(AuroraPalette.TextMuted), Margin = new Thickness(0, 0, 0, 4) });
            _coreGroupBox = MakeMultilineBox(90, false);
            coreStack.Children.Add(_coreGroupBox);
            coreStack.Children.Add(new TextBlock { Text = "近期工作便签 (working_notes, 硬上限 500 字)：", Foreground = AuroraPalette.BrushOf(AuroraPalette.TextMuted), Margin = new Thickness(0, 10, 0, 4) });
            _coreNotesBox = MakeMultilineBox(70, false);
            coreStack.Children.Add(_coreNotesBox);

            Button saveCoreBtn = MakeButton("保存核心记忆块", true);
            saveCoreBtn.HorizontalAlignment = HorizontalAlignment.Left;
            saveCoreBtn.Margin = new Thickness(0, 10, 0, 0);
            saveCoreBtn.Click += async delegate { await SaveCoreBlocksAsync(); };
            coreStack.Children.Add(saveCoreBtn);
            sp.Children.Add(MakeCard("Tier-1 核心热记忆 (Hermes Frozen Prefix)", coreStack));

            StackPanel recallStack = new StackPanel();
            DockPanel recallRow = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            Button recallBtn = MakeButton("执行 CJK FTS5 混合召回", true);
            recallBtn.Margin = new Thickness(8, 0, 0, 0);
            recallBtn.Click += async delegate { await RunMemoryRecallAsync(); };
            DockPanel.SetDock(recallBtn, Dock.Right);
            recallRow.Children.Add(recallBtn);
            _recallQueryBox = MakeInputBox("", 0);
            recallRow.Children.Add(_recallQueryBox);
            recallStack.Children.Add(recallRow);
            _recallResultBox = MakeMultilineBox(130, true);
            recallStack.Children.Add(_recallResultBox);
            sp.Children.Add(MakeCard("混合认知召回测试器 (FTS5 + 局部 N-Gram 向量 + 显著度)", recallStack));

            StackPanel factStack = new StackPanel();
            DockPanel addFactRow = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            Button addFactBtn = MakeButton("写入新事实", false);
            addFactBtn.Margin = new Thickness(8, 0, 0, 0);
            addFactBtn.Click += async delegate { await AddManualFactAsync(); };
            DockPanel.SetDock(addFactBtn, Dock.Right);
            addFactRow.Children.Add(addFactBtn);
            _newFactBox = MakeInputBox("", 0);
            addFactRow.Children.Add(_newFactBox);
            factStack.Children.Add(addFactRow);
            _factsListBox = MakeMultilineBox(200, true);
            factStack.Children.Add(_factsListBox);
            sp.Children.Add(MakeCard("Tier-2/3 双时态事实库 & 群成员画像 & 群黑话概览", factStack));

            sv.Content = sp;
            return sv;
        }

        // ==================== TAB 5: PERSONA ====================
        private UIElement BuildPersonaTab()
        {
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel sp = new StackPanel();

            StackPanel pBody = new StackPanel();
            WrapPanel bar = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
            Button saveBtn = MakeButton("💾 保存并热生效 (自动归档旧会话)", true);
            saveBtn.Margin = new Thickness(0, 0, 10, 0);
            saveBtn.Click += async delegate { await SavePersonaAsync(); };
            bar.Children.Add(saveBtn);

            _personaBackupCombo = new ComboBox { Width = 260, Margin = new Thickness(0, 0, 8, 0) };
            bar.Children.Add(_personaBackupCombo);

            Button loadBkBtn = MakeButton("回滚选中备份", false);
            loadBkBtn.Click += async delegate { await LoadSelectedPersonaBackupAsync(); };
            bar.Children.Add(loadBkBtn);
            pBody.Children.Add(bar);

            _personaEditorBox = MakeMultilineBox(440, false);
            pBody.Children.Add(_personaEditorBox);
            sp.Children.Add(MakeCard("persona.md 人格设定工作室 (支持自动提取角色名与社交活跃度)", pBody));

            sv.Content = sp;
            return sv;
        }

        // ==================== TAB 6: SETTINGS ====================
        private UIElement BuildSettingsTab()
        {
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel sp = new StackPanel();

            Grid form = new Grid();
            form.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
            form.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _cfgOwnerBox = AddFormRow(form, 0, "管理员 QQ (ownerQQ)：");
            _cfgGroupsBox = AddFormRow(form, 1, "群聊白名单 (逗号分隔)：");
            _cfgPrivateBox = AddFormRow(form, 2, "私聊白名单 (逗号分隔)：");
            _cfgDenyUsersBox = AddFormRow(form, 3, "群友黑名单 (屏蔽 QQ 号)：");
            _cfgBotNamesBox = AddFormRow(form, 4, "机器人昵称触发词：");
            _cfgModelBox = AddFormRow(form, 5, "主聊天推理模型：");
            _cfgConsModelBox = AddFormRow(form, 6, "睡眠记忆整理模型：");

            form.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            TextBlock trLbl = new TextBlock { Text = "OneBot 传输模式：", Foreground = AuroraPalette.BrushOf(AuroraPalette.TextMuted), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 6, 10, 6) };
            Grid.SetRow(trLbl, 7); Grid.SetColumn(trLbl, 0); form.Children.Add(trLbl);
            _cfgTransportCombo = new ComboBox { Width = 220, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 6, 0, 6) };
            _cfgTransportCombo.Items.Add("auto");
            _cfgTransportCombo.Items.Add("reverse-ws");
            _cfgTransportCombo.Items.Add("forward-ws");
            _cfgTransportCombo.Items.Add("both");
            _cfgTransportCombo.SelectedIndex = 0;
            Grid.SetRow(_cfgTransportCombo, 7); Grid.SetColumn(_cfgTransportCombo, 1); form.Children.Add(_cfgTransportCombo);

            _cfgRevPortBox = AddFormRow(form, 8, "自研反向 WS 监听端口：");

            sp.Children.Add(MakeCard("基础白名单、群友黑名单、模型与自研反向 WS 配置", form));

            StackPanel socialStack = new StackPanel();
            _cfgPersonaDrivenChk = MakeCheck("按人格设定自动调节群聊活跃度（取消勾选后，下方手动填写的两个概率立即生效）");
            _cfgProactiveChk = MakeCheck("允许群里/私聊安静较久后主动搭话 (proactiveEnabled)");
            socialStack.Children.Add(_cfgPersonaDrivenChk);
            socialStack.Children.Add(_cfgProactiveChk);

            Grid socialGrid = new Grid { Margin = new Thickness(0, 6, 0, 0) };
            socialGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(240) });
            socialGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _cfgActiveProbBox = AddFormRow(socialGrid, 0, "活跃跟聊概率 (0 ~ 1)：");
            _cfgAmbientProbBox = AddFormRow(socialGrid, 1, "群闲聊插话概率 (0 ~ 1，0=仅被叫才回)：");
            _cfgMaxWakesHrBox = AddFormRow(socialGrid, 2, "每小时最大唤醒次数：");
            _cfgMaxSendsMinBox = AddFormRow(socialGrid, 3, "每分钟最大发送条数 (防刷屏)：");
            socialStack.Children.Add(socialGrid);
            sp.Children.Add(MakeCard("群聊回复频率与防刷屏限流控制", socialStack));

            StackPanel cuaStack = new StackPanel();
            _cfgWebSearchChk = MakeCheck("允许联网搜索与读取网页链接 (allowWebSearch)");
            _cfgBrowserChk = MakeCheck("允许调用内置浏览器子代理 (allowBrowser)");
            _cfgCuaChk = MakeCheck("允许 Windows 原生桌面操控 Computer Use (仅限管理员私聊或群内 @ 授权)");
            _cfgCuaGroupChk = MakeCheck("允许管理员在白名单群聊中 @机器人 触发单回合桌面操控");
            _cfgKeepAwakeChk = MakeCheck("开启 Windows 防息屏保活 (SetThreadExecutionState 防止挂机休眠锁屏)");
            cuaStack.Children.Add(_cfgWebSearchChk);
            cuaStack.Children.Add(_cfgBrowserChk);
            cuaStack.Children.Add(_cfgCuaChk);
            cuaStack.Children.Add(_cfgCuaGroupChk);
            cuaStack.Children.Add(_cfgKeepAwakeChk);

            _cuaHealthLabel = new TextBlock
            {
                Text = "Windows CUA 助手状态：检测中...",
                Foreground = AuroraPalette.BrushOf(AuroraPalette.AccentCyan),
                Margin = new Thickness(0, 8, 0, 10),
                FontSize = 12
            };
            cuaStack.Children.Add(_cuaHealthLabel);

            Button saveCfgBtn = MakeButton("💾 保存系统配置并热重载", true);
            saveCfgBtn.HorizontalAlignment = HorizontalAlignment.Left;
            saveCfgBtn.Click += async delegate { await SaveSettingsAsync(); };
            cuaStack.Children.Add(saveCfgBtn);

            sp.Children.Add(MakeCard("工具沙箱与 Windows Computer Use (WinCuaHelper.exe) 权限中心", cuaStack));

            sv.Content = sp;
            return sv;
        }

        private TextBox AddFormRow(Grid g, int rowIdx, string label)
        {
            while (g.RowDefinitions.Count <= rowIdx)
            {
                g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            }
            TextBlock lbl = new TextBlock
            {
                Text = label,
                Foreground = AuroraPalette.BrushOf(AuroraPalette.TextMuted),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 6, 10, 6)
            };
            Grid.SetRow(lbl, rowIdx);
            Grid.SetColumn(lbl, 0);
            g.Children.Add(lbl);

            TextBox tb = MakeInputBox("", 0);
            tb.Margin = new Thickness(0, 5, 0, 5);
            Grid.SetRow(tb, rowIdx);
            Grid.SetColumn(tb, 1);
            g.Children.Add(tb);
            return tb;
        }

        private CheckBox MakeCheck(string text)
        {
            return new CheckBox
            {
                Content = text,
                Foreground = AuroraPalette.BrushOf(AuroraPalette.TextPrimary),
                Margin = new Thickness(0, 5, 0, 5)
            };
        }

        // ==================== TAB 7: SIMULATOR ====================
        private UIElement BuildSimulatorTab()
        {
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel sp = new StackPanel();

            StackPanel simIn = new StackPanel();
            StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            row.Children.Add(new TextBlock { Text = "模拟发言人昵称：", Foreground = AuroraPalette.BrushOf(AuroraPalette.TextMuted), VerticalAlignment = VerticalAlignment.Center });
            _simSenderBox = MakeInputBox("测试群友", 160);
            _simSenderBox.Margin = new Thickness(6, 0, 12, 0);
            row.Children.Add(_simSenderBox);

            Button runSimBtn = MakeButton("🧪 0-Token 预览完整组装上下文", true);
            runSimBtn.Click += async delegate { await RunSimulatorAsync(); };
            row.Children.Add(runSimBtn);
            simIn.Children.Add(row);

            _simInputBox = MakeInputBox("周末去哪聚餐比较好？", 0);
            simIn.Children.Add(_simInputBox);
            sp.Children.Add(MakeCard("上下文沙盒输入 (不消耗任何大模型 Token)", simIn));

            _simOutputBox = MakeMultilineBox(420, true);
            sp.Children.Add(MakeCard("Episode Frame 分段组装结果与 Token 预算透视", _simOutputBox));

            sv.Content = sp;
            return sv;
        }

        // ==================== API ACTIONS ====================
        private async Task RefreshAllTabsAsync()
        {
            await RefreshLiveStatusAsync(true);
            await LoadConfigAsync();
            await LoadMemoryOverviewAsync();
            await LoadPersonaAsync();
            await LoadTracesAsync();
        }

        private async Task RefreshLiveStatusAsync(bool verboseToast)
        {
            string ck = GetSelectedChatKey();

            // 1. Gateway /api/status
            try
            {
                Dictionary<string, object> st = await _client.RequestJsonAsync(_client.GatewayBase, "/api/status?chatKey=" + Uri.EscapeDataString(ck), "GET", null, 4000);
                if (BackendClient.GetBool(st, "ok", false))
                {
                    ArrayList known = BackendClient.GetList(st, "knownChats");
                    if (_chatKeyBox != null && known.Count > 0)
                    {
                        _suppressChatKeyChange = true;
                        try
                        {
                            for (int i = 0; i < known.Count; i++)
                            {
                                string k = known[i] != null ? known[i].ToString() : "";
                                if (!string.IsNullOrEmpty(k) && !_chatKeyBox.Items.Contains(k))
                                {
                                    _chatKeyBox.Items.Add(k);
                                }
                            }
                        }
                        finally
                        {
                            _suppressChatKeyChange = false;
                        }
                        string activeCk = BackendClient.GetStr(st, "activeChatKey", "");
                        if ((string.IsNullOrEmpty(ck) || ck == "group:123456789") && !known.Contains("group:123456789"))
                        {
                            string pick = !string.IsNullOrEmpty(activeCk) ? activeCk : known[0].ToString();
                            SetSelectedChatKey(pick);
                        }
                    }

                    if (_liveEventsBox != null)
                    {
                        ArrayList evs = BackendClient.GetList(st, "recentEvents");
                        if (evs.Count == 0)
                        {
                            _liveEventsBox.Text = "(当前进程启动后暂无新事件；发送一条 QQ 消息即可在此实时看到收发与唤醒记录)";
                        }
                        else
                        {
                            StringBuilder evSb = new StringBuilder();
                            for (int i = evs.Count - 1; i >= 0; i--)
                            {
                                Dictionary<string, object> ev = evs[i] as Dictionary<string, object>;
                                if (ev == null) continue;
                                double tsMs = BackendClient.GetDouble(ev, "tsMs", 0);
                                string timeStr = tsMs > 0
                                    ? new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMilliseconds(tsMs).ToLocalTime().ToString("HH:mm:ss")
                                    : "--:--:--";
                                evSb.Append("[").Append(timeStr).Append("] [")
                                    .Append(BackendClient.GetStr(ev, "type", "event")).Append("] ")
                                    .AppendLine(BackendClient.GetStr(ev, "summary", ""));
                            }
                            _liveEventsBox.Text = evSb.ToString();
                        }
                    }

                    if (_diagJsonBox != null) _diagJsonBox.Text = BackendClient.PrettyJson(st);
                    RenderSelfCheckBox(BackendClient.GetObj(st, "selfCheck"));

                    Dictionary<string, object> ob = BackendClient.GetObj(st, "onebot");
                    bool revConn = BackendClient.GetBool(ob, "reverseWsConnected", false);
                    bool fwdConn = BackendClient.GetBool(ob, "forwardWsConnected", false);
                    bool anyConn = revConn || fwdConn;
                    string transport = BackendClient.GetStr(ob, "transport", "auto");

                    _dotWs.Background = AuroraPalette.BrushOf(anyConn ? AuroraPalette.AccentGreen : AuroraPalette.AccentAmber);
                    _lblWs.Text = anyConn ? ("OneBot 已连接 (" + transport + ")") : ("OneBot 等待 (" + transport + ")");

                    Dictionary<string, object> rt = BackendClient.GetObj(st, "runtime");
                    string model = BackendClient.GetStr(rt, "model", "gemini-helium-low");
                    _dotModel.Background = AuroraPalette.BrushOf(AuroraPalette.AccentTeal);
                    _lblModel.Text = model;
                    if (_trayModelLine != null) _trayModelLine.Text = "模型: " + model;

                    Dictionary<string, object> router = BackendClient.GetObj(st, "router");
                    _isGlobalMuted = BackendClient.GetBool(router, "globalMuted", false);
                    if (_muteToggleBtn != null)
                    {
                        _muteToggleBtn.Content = _isGlobalMuted ? "🔊 立即恢复聊天响应" : "🔇 一键全局静音 30 分钟";
                    }
                    if (_trayMuteBtn != null)
                    {
                        _trayMuteBtn.Text = _isGlobalMuted ? "立即恢复聊天响应" : "一键全局静音 30 分钟";
                    }

                    Dictionary<string, object> mem = BackendClient.GetObj(st, "memory");
                    Dictionary<string, object> memCounts = BackendClient.GetObj(mem, "memories");
                    Dictionary<string, object> msgCounts = BackendClient.GetObj(mem, "messages");
                    Dictionary<string, object> mbrCounts = BackendClient.GetObj(mem, "members");
                    Dictionary<string, object> tel = BackendClient.GetObj(mem, "telemetry");

                    if (_kpiValues[0] != null) _kpiValues[0].Text = BackendClient.GetInt(memCounts, "valid", 0).ToString();
                    if (_kpiValues[1] != null) _kpiValues[1].Text = BackendClient.GetInt(memCounts, "historical", 0).ToString();
                    if (_kpiValues[2] != null) _kpiValues[2].Text = BackendClient.GetInt(mbrCounts, "profiled", 0).ToString();
                    if (_kpiValues[3] != null) _kpiValues[3].Text = BackendClient.GetInt(msgCounts, "total", 0) + " / " + BackendClient.GetInt(msgCounts, "unconsolidated", 0);
                    if (_kpiValues[4] != null) _kpiValues[4].Text = Math.Round(BackendClient.GetDouble(tel, "avgPromptTokensEst", 0)).ToString(CultureInfo.InvariantCulture);
                    if (_kpiValues[5] != null) _kpiValues[5].Text = Math.Round(BackendClient.GetDouble(tel, "cacheHitRatePct", 0), 1).ToString(CultureInfo.InvariantCulture) + "%";
                }
            }
            catch (Exception ex)
            {
                _dotModel.Background = AuroraPalette.BrushOf(AuroraPalette.AccentRose);
                if (verboseToast) ShowToast("Gateway 未响应: " + ex.Message);
            }

            // 2. Headless QQ / Lagrange Daemon /api/ntqq/status
            try
            {
                Dictionary<string, object> nt = await _client.RequestJsonAsync(_client.NtqqBase, "/api/ntqq/status", "GET", null, 4000);
                UpdateNtqqUi(nt);
            }
            catch
            {
                if (_qrHintText != null) _qrHintText.Text = "本地 127.0.0.1:3191 自研无头 NTQQ 守护进程未启动";
            }

            // 3. CUA status
            try
            {
                Dictionary<string, object> cua = await _client.RequestJsonAsync(_client.GatewayBase, "/api/cua/status", "GET", null, 4000);
                bool helperOk = BackendClient.GetBool(cua, "helperInstalled", false);
                _isCuaEnabled = BackendClient.GetBool(cua, "allowComputerUse", false);
                _isKeepAwakeEnabled = BackendClient.GetBool(cua, "keepDisplayAwake", false);
                bool awakeActive = BackendClient.GetBool(cua, "keepAwakeActive", false);
                Dictionary<string, object> hs = BackendClient.GetObj(cua, "helperStatus");
                Dictionary<string, object> disp = BackendClient.GetObj(hs, "display");
                bool locked = BackendClient.GetBool(disp, "screenLocked", false);

                if (_cuaHealthLabel != null)
                {
                    _cuaHealthLabel.Text = string.Format(
                        "WinCuaHelper.exe: {0} | 屏幕锁屏: {1} | 防息屏保活: {2}",
                        helperOk ? "🟢 已就绪 (UIAutomation)" : "🟡 未编译 (运行 build-win.ps1)",
                        locked ? "🔴 已锁屏" : "🟢 已解锁",
                        awakeActive ? "🟢 运行中" : "⚪ 未启用");
                }
                if (_trayCuaBtn != null) _trayCuaBtn.Text = _isCuaEnabled ? "关闭桌面操控 (CUA)" : "开启桌面操控 (CUA)";
                if (_trayKeepAwakeBtn != null) _trayKeepAwakeBtn.Text = _isKeepAwakeEnabled ? "关闭防息屏保活" : "开启防息屏保活";
            }
            catch { }
        }

        private async Task AutoRecoverNtqqOnLaunchAsync()
        {
            try
            {
                Dictionary<string, object> nt = await _client.RequestJsonAsync(_client.NtqqBase, "/api/ntqq/status", "GET", null, 4000);
                string st = BackendClient.GetStr(nt, "state", "");
                bool avail = BackendClient.GetBool(nt, "available", false);
                if (!avail) return;
                if (st == "qr_expired" || st == "kicked")
                {
                    ShowToast("检测到 QQ 登录态已过期或失效，正在自动获取新登录二维码...");
                    await RequestQrCodeAsync();
                }
                else if (st == "stopped")
                {
                    ArrayList accts = BackendClient.GetList(nt, "quickLoginAccounts");
                    if (accts.Count > 0)
                    {
                        await PostNtqqActionAsync("/api/ntqq/start", "正在自动唤醒无头 QQ 内核...");
                    }
                    else
                    {
                        await RequestQrCodeAsync();
                    }
                }
            }
            catch { }
        }

        private void UpdateNtqqUi(Dictionary<string, object> nt)
        {
            if (nt == null) return;
            string state = BackendClient.GetStr(nt, "state", "stopped");
            string stateText = BackendClient.GetStr(nt, "stateText", "");
            string lastError = BackendClient.GetStr(nt, "lastError", "");
            string uin = BackendClient.GetStr(nt, "selfUin", "");
            string nick = BackendClient.GetStr(nt, "selfNick", "");
            string engine = BackendClient.GetStr(nt, "engine", "win-ntqq");
            bool wsConn = BackendClient.GetBool(nt, "reverseWsConnected", false);

            bool online = (state == "online");
            if (online)
            {
                _wasQqOnlineOnce = true;
            }
            else if (_wasQqOnlineOnce && (state == "kicked" || state == "qr_ready" || state == "qr_expired" || state == "error"))
            {
                long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                if (nowMs - _lastOfflineAlertMs > 180000 && _trayIcon != null)
                {
                    _lastOfflineAlertMs = nowMs;
                    string reason = !string.IsNullOrEmpty(lastError) ? lastError : (string.IsNullOrEmpty(stateText) ? "QQ 登录态已掉线" : stateText);
                    try
                    {
                        _trayIcon.ShowBalloonTip(5000, "⚠️ QQ 机器人掉线提醒", reason + "（打开主控台扫码即可恢复）", Forms.ToolTipIcon.Warning);
                    }
                    catch { }
                }
            }
            bool isErrOrKick = (state == "kicked" || state == "error");
            string shortPill = online
                ? ("QQ " + uin)
                : (state == "qr_ready" ? "QQ 等待扫码"
                   : (state == "qr_scanned" ? "QQ 待手机确认"
                      : (state == "qr_expired" ? "QQ 二维码已过期"
                         : (state == "reconnecting" ? "QQ 断线重连中"
                            : (state == "kicked" ? "QQ 登录已失效"
                               : (state == "unavailable" ? "QQ 内核待检测" : "QQ 待登录"))))));
            Color pillColor = online
                ? AuroraPalette.AccentGreen
                : (isErrOrKick ? AuroraPalette.AccentRose : AuroraPalette.AccentAmber);
            _dotQq.Background = AuroraPalette.BrushOf(pillColor);
            _lblQq.Text = shortPill;
            if (_trayQqLine != null)
            {
                _trayQqLine.Text = online
                    ? ("🟢 QQ 已在线: " + uin)
                    : ((isErrOrKick ? "🔴 QQ: " : "🟡 QQ: ") + (string.IsNullOrEmpty(stateText) ? state : stateText));
            }

            if (_qrStateBadge != null)
            {
                _qrStateBadge.Text = online ? "已在线" : (state == "kicked" ? "登录已失效" : (state == "reconnecting" ? "重连中" : state));
                _qrStateBadge.Foreground = AuroraPalette.BrushOf(pillColor);
            }
            if (_qrHintText != null)
            {
                if (online)
                {
                    _qrHintText.Text = "已登录 QQ " + uin + (string.IsNullOrEmpty(nick) ? "" : (" (" + nick + ")"));
                }
                else if (!string.IsNullOrEmpty(lastError) && stateText.IndexOf(lastError, StringComparison.Ordinal) < 0)
                {
                    _qrHintText.Text = stateText + "\n⚠️ " + lastError;
                }
                else
                {
                    _qrHintText.Text = stateText;
                }
            }

            Dictionary<string, object> qr = BackendClient.GetObj(nt, "qr");
            string dataUrl = BackendClient.GetStr(qr, "pngDataUrl", "");
            if (!string.IsNullOrEmpty(dataUrl))
            {
                BitmapImage bmp = DecodeDataUrl(dataUrl);
                if (bmp != null)
                {
                    _qrImage.Source = bmp;
                    _qrPlaceholder.Visibility = Visibility.Collapsed;
                }
            }
            else
            {
                _qrImage.Source = null;
                _qrPlaceholder.Visibility = Visibility.Visible;
                _qrPlaceholder.Text = online
                    ? ("🟢 QQ " + uin + " 已在线\n无需重复扫码")
                    : "点击下方「获取 / 刷新二维码」\n启动自研无头 NTQQ 内核";
            }

            if (_qqAccountSummary != null)
            {
                _qqAccountSummary.Text = string.Format(
                    "工作目录: {0}\n协议内核: {1} ({2})\n自研反向 WS: {3} ({4})\n当前账号: {5}",
                    _client.ProjectRoot,
                    engine,
                    BackendClient.GetBool(nt, "available", false) ? "已就绪 · 直连官方 QQNT wrapper.node" : "未检测到本机官方 QQNT",
                    BackendClient.GetStr(nt, "reverseWsUrl", ""),
                    wsConn ? "已连接" : "等待连接",
                    string.IsNullOrEmpty(uin) ? "未登录" : (uin + " " + nick));
            }

            ArrayList logs = BackendClient.GetList(nt, "logs");
            if (_ntqqLogsBox != null && logs.Count > 0)
            {
                StringBuilder sb = new StringBuilder();
                int start = Math.Max(0, logs.Count - 40);
                for (int i = start; i < logs.Count; i++)
                {
                    Dictionary<string, object> item = logs[i] as Dictionary<string, object>;
                    if (item != null)
                    {
                        sb.Append("[").Append(BackendClient.GetStr(item, "level", "info")).Append("] ")
                          .AppendLine(BackendClient.GetStr(item, "message", ""));
                    }
                }
                _ntqqLogsBox.Text = sb.ToString();
            }
        }

        private static BitmapImage DecodeDataUrl(string dataUrl)
        {
            try
            {
                int comma = dataUrl.IndexOf(',');
                string b64 = comma >= 0 ? dataUrl.Substring(comma + 1) : dataUrl;
                byte[] bytes = Convert.FromBase64String(b64);
                using (MemoryStream ms = new MemoryStream(bytes))
                {
                    BitmapImage img = new BitmapImage();
                    img.BeginInit();
                    img.CacheOption = BitmapCacheOption.OnLoad;
                    img.StreamSource = ms;
                    img.EndInit();
                    img.Freeze();
                    return img;
                }
            }
            catch
            {
                return null;
            }
        }

        private void RenderSelfCheckBox(Dictionary<string, object> sc)
        {
            if (_selfCheckBox == null || sc == null) return;
            ArrayList checks = BackendClient.GetList(sc, "checks");
            if (checks.Count == 0) return;

            string overall = BackendClient.GetStr(sc, "overall", "unknown");
            string summary = BackendClient.GetStr(sc, "summary", "");
            double tsMs = BackendClient.GetDouble(sc, "tsMs", 0);
            string timeStr = tsMs > 0
                ? new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMilliseconds(tsMs).ToLocalTime().ToString("HH:mm:ss")
                : "--:--:--";

            string badge = overall == "healthy"
                ? "🟢 全链路正常 (HEALTHY)"
                : (overall == "action_required" ? "🟡 需扫码确认 (ACTION REQUIRED)"
                   : (overall == "warning" ? "🟡 注意事项 (WARNING)" : "🔴 链路异常 (ERROR)"));

            StringBuilder sb = new StringBuilder();
            sb.AppendFormat("巡检结果: {0}  |  最近巡检: {1}\n", badge, timeStr);
            if (!string.IsNullOrEmpty(summary))
            {
                sb.AppendLine("结论摘要: " + summary);
            }
            ArrayList healed = BackendClient.GetList(sc, "healedActions");
            if (healed.Count > 0)
            {
                sb.AppendLine("自动自愈: " + JoinList(healed));
            }
            sb.AppendLine("------------------------------------------------------------");
            for (int i = 0; i < checks.Count; i++)
            {
                Dictionary<string, object> c = checks[i] as Dictionary<string, object>;
                if (c == null) continue;
                string st = BackendClient.GetStr(c, "status", "warn");
                string icon = st == "ok" ? "[通过]" : (st == "action_required" ? "[待扫码]" : (st == "warn" ? "[提示]" : "[异常]"));
                sb.Append(icon).Append(" ")
                  .Append(BackendClient.GetStr(c, "title", "")).Append(": ")
                  .AppendLine(BackendClient.GetStr(c, "detail", ""));
            }
            _selfCheckBox.Text = sb.ToString();
        }

        private async Task RunManualSelfCheckAsync()
        {
            ShowToast("正在执行 5 层全链路主动自检与自动自愈...");
            try
            {
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["autoHeal"] = true;
                Dictionary<string, object> report = await _client.RequestJsonAsync(_client.GatewayBase, "/api/selfcheck", "POST", body, 12000);
                RenderSelfCheckBox(report);
                string overall = BackendClient.GetStr(report, "overall", "");
                await RefreshLiveStatusAsync(false);
                if (overall == "action_required")
                {
                    SwitchTab("qqlogin");
                    ShowToast("自检完成：QQ 需重新扫码登录，已为你切换到二维码页面");
                }
                else
                {
                    SwitchTab("overview");
                    ShowToast(overall == "healthy"
                        ? "全链路 5 项自检全部通过！"
                        : ("自检完成: " + BackendClient.GetStr(report, "summary", overall)));
                }
            }
            catch (Exception ex)
            {
                ShowToast("自检请求失败: " + ex.Message);
            }
        }

        private async Task RequestQrCodeAsync()
        {
            ShowToast("正在向无头 QQ 内核请求登录二维码...");
            try
            {
                Dictionary<string, object> snap = await _client.RequestJsonAsync(_client.NtqqBase, "/api/ntqq/qrcode", "POST", new Dictionary<string, object>(), 10000);
                UpdateNtqqUi(snap);
                if (!BackendClient.GetBool(snap, "ok", true))
                {
                    ShowToast(BackendClient.GetStr(snap, "error", "无法获取二维码"));
                }
            }
            catch (Exception ex)
            {
                ShowToast("请求二维码失败: " + ex.Message);
            }
        }

        private async Task PostNtqqActionAsync(string endpoint, string toastMsg)
        {
            ShowToast(toastMsg);
            try
            {
                Dictionary<string, object> snap = await _client.RequestJsonAsync(_client.NtqqBase, endpoint, "POST", new Dictionary<string, object>(), 9000);
                UpdateNtqqUi(snap);
            }
            catch (Exception ex)
            {
                ShowToast("操作失败: " + ex.Message);
            }
        }

        private async Task ToggleGlobalMuteAsync()
        {
            try
            {
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["muteMinutes"] = _isGlobalMuted ? 0 : 30;
                await _client.RequestJsonAsync(_client.GatewayBase, "/api/router/global-mute", "POST", body, 5000);
                await RefreshLiveStatusAsync(false);
                ShowToast(_isGlobalMuted ? "已开启全局静音 30 分钟" : "已恢复全局聊天响应");
            }
            catch (Exception ex)
            {
                ShowToast("切换静音失败: " + ex.Message);
            }
        }

        private async Task QuickToggleCuaAsync()
        {
            try
            {
                Dictionary<string, object> rt = new Dictionary<string, object>();
                rt["allowComputerUse"] = !_isCuaEnabled;
                Dictionary<string, object> patch = new Dictionary<string, object>();
                patch["runtime"] = rt;
                await _client.RequestJsonAsync(_client.GatewayBase, "/api/config", "POST", patch, 5000);
                await LoadConfigAsync();
                await RefreshLiveStatusAsync(false);
                ShowToast(_isCuaEnabled ? "已开启 Windows 桌面操控 (CUA)" : "已关闭桌面操控 (CUA)");
            }
            catch (Exception ex)
            {
                ShowToast("切换 CUA 失败: " + ex.Message);
            }
        }

        private async Task QuickToggleKeepAwakeAsync()
        {
            try
            {
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["enabled"] = !_isKeepAwakeEnabled;
                await _client.RequestJsonAsync(_client.GatewayBase, "/api/cua/keep-awake", "POST", body, 5000);
                await LoadConfigAsync();
                await RefreshLiveStatusAsync(false);
                ShowToast(_isKeepAwakeEnabled ? "已开启 Windows 防息屏保活" : "已关闭防息屏保活");
            }
            catch (Exception ex)
            {
                ShowToast("切换防息屏失败: " + ex.Message);
            }
        }

        private async Task TriggerConsolidateAsync()
        {
            ShowToast("正在执行后台睡眠时间记忆整理...");
            try
            {
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["chatKey"] = GetSelectedChatKey();
                await _client.RequestJsonAsync(_client.GatewayBase, "/api/memory/consolidate", "POST", body, 60000);
                await RefreshAllTabsAsync();
                ShowToast("睡眠记忆整理已完成");
            }
            catch (Exception ex)
            {
                ShowToast("睡眠整理失败: " + ex.Message);
            }
        }

        private async Task LoadTracesAsync()
        {
            try
            {
                bool allChats = (_traceAllChatsChk != null && _traceAllChatsChk.IsChecked == true);
                string query = "/api/traces?limit=40" + (allChats ? "" : ("&chatKey=" + Uri.EscapeDataString(GetSelectedChatKey())));
                Dictionary<string, object> res = await _client.RequestJsonAsync(_client.GatewayBase, query, "GET", null, 5000);
                _loadedTraces = BackendClient.GetList(res, "traces");
                _traceListBox.Items.Clear();
                int restoreIdx = 0;
                for (int i = 0; i < _loadedTraces.Count; i++)
                {
                    Dictionary<string, object> t = _loadedTraces[i] as Dictionary<string, object>;
                    if (t == null) continue;
                    string tid = BackendClient.GetStr(t, "id", "");
                    if (!string.IsNullOrEmpty(_selectedTraceId) && tid == _selectedTraceId) restoreIdx = i;
                    string label = string.Format(
                        "#{0} [{1}] {2} · {3} ({4} tok)",
                        BackendClient.GetInt(t, "turnIndex", 1),
                        BackendClient.GetStr(t, "kind", "reply"),
                        BackendClient.GetStr(t, "chatKey", ""),
                        BackendClient.GetStr(t, "model", ""),
                        BackendClient.GetInt(t, "actualInputTokens", BackendClient.GetInt(t, "estPromptTokens", 0)));
                    _traceListBox.Items.Add(label);
                }
                if (_traceListBox.Items.Count > 0)
                {
                    _traceListBox.SelectedIndex = restoreIdx;
                }
                else
                {
                    _traceThinkingBox.Text = "(暂无回合轨迹，发送一条 QQ 消息触发回复后自动展示)";
                    _tracePromptBox.Text = "";
                }
            }
            catch { }
        }

        private async Task LoadSelectedTraceDetailAsync()
        {
            int idx = _traceListBox.SelectedIndex;
            if (idx < 0 || idx >= _loadedTraces.Count) return;
            Dictionary<string, object> summary = _loadedTraces[idx] as Dictionary<string, object>;
            string id = BackendClient.GetStr(summary, "id", "");
            if (string.IsNullOrEmpty(id)) return;
            _selectedTraceId = id;

            try
            {
                Dictionary<string, object> res = await _client.RequestJsonAsync(_client.GatewayBase, "/api/traces/" + Uri.EscapeDataString(id), "GET", null, 5000);
                Dictionary<string, object> tr = BackendClient.GetObj(res, "trace");
                if (tr == null) return;

                StringBuilder tb = new StringBuilder();
                tb.AppendFormat(
                    "会话: {0}  |  模型: {1}  |  耗时: {2} ms  |  输入/缓存/输出 Tokens: {3} / {4} / {5}\n\n",
                    BackendClient.GetStr(tr, "chatKey", ""),
                    BackendClient.GetStr(tr, "model", ""),
                    BackendClient.GetInt(tr, "latencyMs", 0),
                    BackendClient.GetInt(tr, "actualInputTokens", BackendClient.GetInt(tr, "estPromptTokens", 0)),
                    BackendClient.GetInt(tr, "actualCacheReadTokens", BackendClient.GetInt(tr, "estCachedTokens", 0)),
                    BackendClient.GetInt(tr, "actualOutputTokens", 0));

                ArrayList sent = BackendClient.GetList(tr, "sentMessages");
                if (sent.Count > 0)
                {
                    tb.AppendLine("=== 已发往 QQ 的回复 ===");
                    tb.AppendLine(BackendClient.PrettyJson(sent));
                    tb.AppendLine();
                }

                ArrayList thoughts = BackendClient.GetList(tr, "thinking");
                for (int i = 0; i < thoughts.Count; i++)
                {
                    Dictionary<string, object> s = thoughts[i] as Dictionary<string, object>;
                    if (s != null)
                    {
                        tb.Append("--- 思考 Step #").Append(BackendClient.GetInt(s, "stepIndex", i + 1)).AppendLine(" ---");
                        tb.AppendLine(BackendClient.GetStr(s, "thinking", ""));
                        tb.AppendLine();
                    }
                }
                ArrayList calls = BackendClient.GetList(tr, "toolCalls");
                if (calls.Count > 0)
                {
                    tb.AppendLine("=== 工具调用链 (Tool Calls) ===");
                    tb.AppendLine(BackendClient.PrettyJson(calls));
                }
                _traceThinkingBox.Text = tb.Length > 0 ? tb.ToString() : "(本轮无显式 CoT 记录)";
                _tracePromptBox.Text = BackendClient.GetStr(tr, "promptSent", "");
            }
            catch { }
        }

        private async Task LoadMemoryOverviewAsync()
        {
            try
            {
                string ck = Uri.EscapeDataString(GetSelectedChatKey());
                Dictionary<string, object> res = await _client.RequestJsonAsync(_client.GatewayBase, "/api/memory/overview?chatKey=" + ck, "GET", null, 5000);
                string resolvedCk = BackendClient.GetStr(res, "chatKey", "");
                if (!string.IsNullOrEmpty(resolvedCk) && GetSelectedChatKey() == "group:123456789" && resolvedCk != "group:123456789")
                {
                    SetSelectedChatKey(resolvedCk);
                }

                Dictionary<string, object> cb = BackendClient.GetObj(res, "coreBlocks");
                _coreGroupBox.Text = BackendClient.GetStr(BackendClient.GetObj(cb, "group_core"), "content", "");
                _coreNotesBox.Text = BackendClient.GetStr(BackendClient.GetObj(cb, "working_notes"), "content", "");

                StringBuilder sb = new StringBuilder();
                ArrayList facts = BackendClient.GetList(res, "facts");
                sb.AppendLine("=== Tier-2 双时态事实库 (" + facts.Count + ") ===");
                if (facts.Count == 0)
                {
                    sb.AppendLine("  (点击右上角「🌙 立即睡眠整理」或满 16 条消息闲置后自动提炼长期事实)");
                }
                for (int i = 0; i < facts.Count; i++)
                {
                    Dictionary<string, object> f = facts[i] as Dictionary<string, object>;
                    if (f == null) continue;
                    bool hist = f.ContainsKey("validUntilMs") && f["validUntilMs"] != null;
                    sb.Append(hist ? "[历史] " : "[有效] ")
                      .Append("[").Append(BackendClient.GetStr(f, "kind", "fact")).Append("] ")
                      .AppendLine(BackendClient.GetStr(f, "content", ""));
                }

                ArrayList affinities = BackendClient.GetList(res, "affinities");
                sb.AppendLine().AppendLine("=== Tier-3 好感度与情感关系 (" + affinities.Count + ") ===");
                for (int i = 0; i < affinities.Count; i++)
                {
                    Dictionary<string, object> a = affinities[i] as Dictionary<string, object>;
                    if (a == null) continue;
                    sb.AppendFormat(
                        "{0} (u{1}): {2}/100 [{3}] 情绪:{4} · 互动 {5} 次\n",
                        BackendClient.GetStr(a, "displayName", "成员"),
                        BackendClient.GetStr(a, "userId", ""),
                        Math.Round(BackendClient.GetDouble(a, "score", 50)),
                        BackendClient.GetStr(a, "stage", "亲近"),
                        BackendClient.GetStr(a, "mood", "平静"),
                        BackendClient.GetInt(a, "interactionCount", 0));
                }

                ArrayList members = BackendClient.GetList(res, "members");
                sb.AppendLine().AppendLine("=== Tier-3 活跃成员画像 (" + members.Count + ") ===");
                for (int i = 0; i < members.Count; i++)
                {
                    Dictionary<string, object> m = members[i] as Dictionary<string, object>;
                    if (m == null) continue;
                    string cardTxt = BackendClient.GetStr(m, "cardText", "");
                    sb.AppendFormat(
                        "{0} (u{1}, 消息 {2} 条): {3}\n",
                        BackendClient.GetStr(m, "displayName", ""),
                        BackendClient.GetStr(m, "userId", ""),
                        BackendClient.GetInt(m, "msgCount", 0),
                        string.IsNullOrEmpty(cardTxt) ? "(待睡眠整理生成画像)" : cardTxt);
                }

                ArrayList slang = BackendClient.GetList(res, "slang");
                if (slang.Count > 0)
                {
                    sb.AppendLine().AppendLine("=== Tier-3 群黑话词典 (" + slang.Count + ") ===");
                    for (int i = 0; i < slang.Count; i++)
                    {
                        Dictionary<string, object> s = slang[i] as Dictionary<string, object>;
                        if (s == null) continue;
                        sb.Append(BackendClient.GetStr(s, "term", "")).Append(" => ")
                          .AppendLine(BackendClient.GetStr(s, "meaning", ""));
                    }
                }

                ArrayList recentMsgs = BackendClient.GetList(res, "recentMessages");
                sb.AppendLine().AppendLine("=== Tier-4 近期工作记忆对话归档 (" + recentMsgs.Count + ") ===");
                for (int i = 0; i < recentMsgs.Count; i++)
                {
                    Dictionary<string, object> rm = recentMsgs[i] as Dictionary<string, object>;
                    if (rm == null) continue;
                    bool isSelf = BackendClient.GetBool(rm, "isSelf", false);
                    string who = isSelf ? "爱音(ME)" : (BackendClient.GetStr(rm, "senderName", "") + "(u" + BackendClient.GetStr(rm, "userId", "") + ")");
                    sb.Append("[#").Append(BackendClient.GetInt(rm, "seq", i + 1)).Append("] ")
                      .Append(who).Append(": ")
                      .AppendLine(BackendClient.GetStr(rm, "content", ""));
                }

                _factsListBox.Text = sb.ToString();
            }
            catch { }
        }

        private async Task SaveCoreBlocksAsync()
        {
            string ck = GetSelectedChatKey();
            try
            {
                Dictionary<string, object> b1 = new Dictionary<string, object>();
                b1["chat_key"] = ck; b1["action"] = "set_core_block"; b1["block"] = "group_core"; b1["content"] = _coreGroupBox.Text;
                await _client.RequestJsonAsync(_client.GatewayBase, "/api/memory/mutate", "POST", b1, 5000);

                Dictionary<string, object> b2 = new Dictionary<string, object>();
                b2["chat_key"] = ck; b2["action"] = "set_core_block"; b2["block"] = "working_notes"; b2["content"] = _coreNotesBox.Text;
                await _client.RequestJsonAsync(_client.GatewayBase, "/api/memory/mutate", "POST", b2, 5000);
                ShowToast("核心记忆块已保存");
            }
            catch (Exception ex)
            {
                ShowToast("保存失败: " + ex.Message);
            }
        }

        private async Task RunMemoryRecallAsync()
        {
            try
            {
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["chatKey"] = GetSelectedChatKey();
                body["query"] = _recallQueryBox.Text.Trim();
                body["includeRawMessages"] = true;
                Dictionary<string, object> res = await _client.RequestJsonAsync(_client.GatewayBase, "/api/memory/recall", "POST", body, 6000);
                _recallResultBox.Text = BackendClient.PrettyJson(res);
            }
            catch (Exception ex)
            {
                _recallResultBox.Text = "召回失败: " + ex.Message;
            }
        }

        private async Task AddManualFactAsync()
        {
            string txt = _newFactBox.Text.Trim();
            if (string.IsNullOrEmpty(txt)) return;
            try
            {
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["chat_key"] = GetSelectedChatKey();
                body["action"] = "upsert_fact";
                body["kind"] = "fact";
                body["content"] = txt;
                body["salience"] = 0.85;
                await _client.RequestJsonAsync(_client.GatewayBase, "/api/memory/mutate", "POST", body, 5000);
                _newFactBox.Text = "";
                await LoadMemoryOverviewAsync();
                ShowToast("新事实已写入记忆库");
            }
            catch (Exception ex)
            {
                ShowToast("写入失败: " + ex.Message);
            }
        }

        private async Task LoadPersonaAsync()
        {
            try
            {
                Dictionary<string, object> res = await _client.RequestJsonAsync(_client.GatewayBase, "/api/persona", "GET", null, 5000);
                _personaEditorBox.Text = BackendClient.GetStr(res, "rawContent", BackendClient.GetStr(res, "content", ""));
                _personaBackupCombo.Items.Clear();
                ArrayList backups = BackendClient.GetList(res, "backups");
                for (int i = 0; i < backups.Count; i++)
                {
                    Dictionary<string, object> b = backups[i] as Dictionary<string, object>;
                    if (b != null) _personaBackupCombo.Items.Add(BackendClient.GetStr(b, "name", ""));
                }
                if (_personaBackupCombo.Items.Count > 0) _personaBackupCombo.SelectedIndex = 0;
            }
            catch { }
        }

        private async Task SavePersonaAsync()
        {
            try
            {
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["content"] = _personaEditorBox.Text;
                await _client.RequestJsonAsync(_client.GatewayBase, "/api/persona", "POST", body, 5000);
                await LoadPersonaAsync();
                ShowToast("persona.md 已保存并立即热生效！");
            }
            catch (Exception ex)
            {
                ShowToast("保存人设失败: " + ex.Message);
            }
        }

        private async Task LoadSelectedPersonaBackupAsync()
        {
            string name = _personaBackupCombo.SelectedItem as string;
            if (string.IsNullOrEmpty(name)) return;
            try
            {
                Dictionary<string, object> res = await _client.RequestJsonAsync(_client.GatewayBase, "/api/persona/backup?name=" + Uri.EscapeDataString(name), "GET", null, 5000);
                string content = BackendClient.GetStr(res, "content", "");
                if (!string.IsNullOrEmpty(content))
                {
                    _personaEditorBox.Text = content;
                    ShowToast("已载入备份 " + name + "，点击保存即可生效");
                }
            }
            catch (Exception ex)
            {
                ShowToast("载入备份失败: " + ex.Message);
            }
        }

        private async Task LoadConfigAsync()
        {
            try
            {
                Dictionary<string, object> res = await _client.RequestJsonAsync(_client.GatewayBase, "/api/config", "GET", null, 5000);
                Dictionary<string, object> cfg = BackendClient.GetObj(res, "config");
                if (cfg == null) return;

                _cfgOwnerBox.Text = BackendClient.GetStr(cfg, "ownerQQ", "");
                Dictionary<string, object> allow = BackendClient.GetObj(cfg, "allow");
                Dictionary<string, object> deny = BackendClient.GetObj(cfg, "deny");
                ArrayList grps = BackendClient.GetList(allow, "groups");
                _cfgGroupsBox.Text = JoinList(grps);
                _cfgPrivateBox.Text = JoinList(BackendClient.GetList(allow, "private"));
                _cfgDenyUsersBox.Text = JoinList(BackendClient.GetList(deny, "users"));
                _cfgBotNamesBox.Text = JoinList(BackendClient.GetList(cfg, "botNames"));

                string firstValidGroup = "";
                for (int gi = 0; gi < grps.Count; gi++)
                {
                    string gCandidate = grps[gi] != null ? grps[gi].ToString().Trim() : "";
                    if (gCandidate.Length >= 5) { firstValidGroup = gCandidate; break; }
                }
                if (!string.IsNullOrEmpty(firstValidGroup) && GetSelectedChatKey() == "group:123456789")
                {
                    SetSelectedChatKey("group:" + firstValidGroup);
                }
                else if (string.IsNullOrEmpty(firstValidGroup) && GetSelectedChatKey() == "group:123456789")
                {
                    string ownerVal = BackendClient.GetStr(cfg, "ownerQQ", "").Trim();
                    ArrayList privs = BackendClient.GetList(allow, "private");
                    if (!string.IsNullOrEmpty(ownerVal)) SetSelectedChatKey("private:" + ownerVal);
                    else if (privs.Count > 0) SetSelectedChatKey("private:" + privs[0].ToString());
                }

                Dictionary<string, object> rt = BackendClient.GetObj(cfg, "runtime");
                _cfgModelBox.Text = BackendClient.GetStr(rt, "model", "gemini-helium-low");
                _cfgConsModelBox.Text = BackendClient.GetStr(rt, "consolidatorModel", "gemini-helium-medium");
                _cfgWebSearchChk.IsChecked = BackendClient.GetBool(rt, "allowWebSearch", true);
                _cfgBrowserChk.IsChecked = BackendClient.GetBool(rt, "allowBrowser", true);
                _cfgCuaChk.IsChecked = BackendClient.GetBool(rt, "allowComputerUse", false);
                _cfgCuaGroupChk.IsChecked = BackendClient.GetBool(rt, "computerUseAllowOwnerGroupAt", true);
                _cfgKeepAwakeChk.IsChecked = BackendClient.GetBool(rt, "keepDisplayAwake", false);

                Dictionary<string, object> ob = BackendClient.GetObj(cfg, "onebot");
                string tr = BackendClient.GetStr(ob, "transport", "auto");
                _cfgTransportCombo.SelectedItem = tr;
                Dictionary<string, object> rev = BackendClient.GetObj(ob, "reverseWs");
                _cfgRevPortBox.Text = BackendClient.GetInt(rev, "port", 3001).ToString(CultureInfo.InvariantCulture);

                Dictionary<string, object> social = BackendClient.GetObj(cfg, "social");
                Dictionary<string, object> rl = BackendClient.GetObj(social, "rateLimit");
                _cfgPersonaDrivenChk.IsChecked = BackendClient.GetBool(social, "personaDrivenEngagement", true);
                _cfgProactiveChk.IsChecked = BackendClient.GetBool(social, "proactiveEnabled", false);
                _cfgActiveProbBox.Text = BackendClient.GetDouble(social, "activeReplyProbability", 0.35).ToString(CultureInfo.InvariantCulture);
                _cfgAmbientProbBox.Text = BackendClient.GetDouble(social, "ambientReplyProbability", 0.0).ToString(CultureInfo.InvariantCulture);
                _cfgMaxWakesHrBox.Text = BackendClient.GetInt(rl, "maxWakesPerHour", 12).ToString(CultureInfo.InvariantCulture);
                _cfgMaxSendsMinBox.Text = BackendClient.GetInt(rl, "maxSendsPerMinute", 4).ToString(CultureInfo.InvariantCulture);
            }
            catch { }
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
            string[] tokens = raw.Split(new char[] { ',', ';', ' ', '\t', '\r', '\n', '，' }, StringSplitOptions.RemoveEmptyEntries);
            return tokens;
        }

        private async Task SaveSettingsAsync()
        {
            try
            {
                Dictionary<string, object> allow = new Dictionary<string, object>();
                allow["groups"] = SplitCsv(_cfgGroupsBox.Text);
                allow["private"] = SplitCsv(_cfgPrivateBox.Text);

                Dictionary<string, object> deny = new Dictionary<string, object>();
                deny["users"] = SplitCsv(_cfgDenyUsersBox.Text);

                int revPort = 3001;
                int.TryParse(_cfgRevPortBox.Text.Trim(), out revPort);

                Dictionary<string, object> rev = new Dictionary<string, object>();
                rev["port"] = revPort > 0 ? revPort : 3001;

                Dictionary<string, object> ob = new Dictionary<string, object>();
                ob["transport"] = (_cfgTransportCombo.SelectedItem != null) ? _cfgTransportCombo.SelectedItem.ToString() : "auto";
                ob["reverseWs"] = rev;

                Dictionary<string, object> rt = new Dictionary<string, object>();
                rt["model"] = _cfgModelBox.Text.Trim();
                rt["consolidatorModel"] = _cfgConsModelBox.Text.Trim();
                rt["allowWebSearch"] = (_cfgWebSearchChk.IsChecked == true);
                rt["allowBrowser"] = (_cfgBrowserChk.IsChecked == true);
                rt["allowComputerUse"] = (_cfgCuaChk.IsChecked == true);
                rt["computerUseAllowOwnerGroupAt"] = (_cfgCuaGroupChk.IsChecked == true);
                rt["keepDisplayAwake"] = (_cfgKeepAwakeChk.IsChecked == true);

                double activeProb = 0.35;
                double.TryParse(_cfgActiveProbBox.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out activeProb);
                double ambientProb = 0.0;
                double.TryParse(_cfgAmbientProbBox.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out ambientProb);
                int maxWakesHr = 12;
                int.TryParse(_cfgMaxWakesHrBox.Text.Trim(), out maxWakesHr);
                int maxSendsMin = 4;
                int.TryParse(_cfgMaxSendsMinBox.Text.Trim(), out maxSendsMin);

                Dictionary<string, object> rl = new Dictionary<string, object>();
                rl["maxWakesPerHour"] = Math.Max(1, maxWakesHr);
                rl["maxSendsPerMinute"] = Math.Max(1, maxSendsMin);

                Dictionary<string, object> social = new Dictionary<string, object>();
                social["personaDrivenEngagement"] = (_cfgPersonaDrivenChk.IsChecked == true);
                social["proactiveEnabled"] = (_cfgProactiveChk.IsChecked == true);
                social["activeReplyProbability"] = Math.Max(0.0, Math.Min(1.0, activeProb));
                social["ambientReplyProbability"] = Math.Max(0.0, Math.Min(1.0, ambientProb));
                social["rateLimit"] = rl;

                Dictionary<string, object> patch = new Dictionary<string, object>();
                patch["ownerQQ"] = _cfgOwnerBox.Text.Trim();
                patch["allow"] = allow;
                patch["deny"] = deny;
                patch["botNames"] = SplitCsv(_cfgBotNamesBox.Text);
                patch["onebot"] = ob;
                patch["runtime"] = rt;
                patch["social"] = social;

                await _client.RequestJsonAsync(_client.GatewayBase, "/api/config", "POST", patch, 6000);
                await RefreshLiveStatusAsync(false);
                ShowToast("系统配置已保存并热生效！");
            }
            catch (Exception ex)
            {
                ShowToast("保存配置失败: " + ex.Message);
            }
        }

        private async Task RunSimulatorAsync()
        {
            try
            {
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["chatKey"] = GetSelectedChatKey();
                body["senderName"] = _simSenderBox.Text.Trim();
                body["content"] = _simInputBox.Text.Trim();
                body["persist"] = false;

                Dictionary<string, object> res = await _client.RequestJsonAsync(_client.GatewayBase, "/api/simulator/preview", "POST", body, 6000);
                Dictionary<string, object> frame = BackendClient.GetObj(res, "frame");
                StringBuilder sb = new StringBuilder();
                sb.Append("预估 Frame Tokens: ").Append(BackendClient.GetInt(frame, "tokensEst", 0))
                  .Append("  |  MCP 工具 Schema Tokens: ").AppendLine(BackendClient.GetInt(res, "toolSchemaTokensEst", 0).ToString());
                sb.AppendLine("=========================================================");
                sb.AppendLine(BackendClient.GetStr(frame, "text", ""));
                _simOutputBox.Text = sb.ToString();
            }
            catch (Exception ex)
            {
                _simOutputBox.Text = "沙盒预览失败: " + ex.Message;
            }
        }
    }

    // Simple 3-column grid helper compatible with all .NET 4.x WPF profiles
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
    }
}
