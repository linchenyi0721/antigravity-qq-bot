// Overview tab: live KPI tickets, 5-layer self-check badge matrix, live event feed, diagnostics,
// plus global quick actions (mute / CUA / keep-awake / sleep consolidation). C# 5 only.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace AntigravityQQStudio
{
    public sealed partial class MainWindow
    {
        private readonly TextBlock[] _kpiValues = new TextBlock[6];
        private WrapPanel _selfCheckHead;
        private UniformGridCompat _selfCheckGrid;
        private TextBlock _selfCheckHealed;
        private StackPanel _feedPanel;
        private WrapPanel _diagChips;
        private TextBox _diagJsonBox;
        private Button _muteToggleBtn;
        private StackPanel _overviewSpeakHost;
        private string _lastFeedSignature = "";
        private Dictionary<string, object> _lastSelfCheckData;

        private Border BuildGuideStep(string title, string desc, Color stripe)
        {
            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.Children.Add(new Border { Background = ThemeManager.Brush(stripe) });
            StackPanel sp = new StackPanel { Margin = new Thickness(10, 8, 10, 8) };
            sp.Children.Add(Ui.Text(title, 13, FontWeights.Black, "Bd.Text"));
            TextBlock d = Ui.Muted(desc);
            d.Margin = new Thickness(0, 4, 0, 0);
            sp.Children.Add(d);
            Grid.SetColumn(sp, 1);
            g.Children.Add(sp);
            Border b = new Border
            {
                CornerRadius = new CornerRadius(ThemeManager.Current.WellRadius),
                BorderThickness = new Thickness(Ui.CurrentKind == SkinStyleKind.ModernGlass ? 1 : 1.5),
                Margin = new Thickness(0, 0, 10, 4),
                SnapsToDevicePixels = true,
                ClipToBounds = true,
                Child = g
            };
            b.SetResourceReference(Border.BackgroundProperty, "Bd.Card2");
            b.SetResourceReference(Border.BorderBrushProperty, "Bd.Border");
            return b;
        }

        private UIElement BuildOverviewTab()
        {
            Color band = BandColors.ForTab("overview");
            StackPanel sp = new StackPanel();
            sp.Children.Add(DualPageTitle("运行总览与最近聊天", "总览与实时事件", "STAGE MONITOR · LV.999", band, "overview"));

            // Beginner 3-Step Quick-Start Card (Simple Mode Only!)
            UniformGridCompat steps = new UniformGridCompat(3);
            steps.AddChild(BuildGuideStep("① 手机 QQ 扫码上线", "在左侧「QQ 扫码与群开关」用手机扫一扫登录你的机器人小号。", BandColors.Popipa));
            steps.AddChild(BuildGuideStep("② 勾选要聊天的 QQ 群", "登录后右侧自动列出已加入的群，点「+ 加入白名单」即可在该群生效。", BandColors.Pasupare));
            steps.AddChild(BuildGuideStep("③ 改性格 & 开始聊天", "在「人设与性格」用大白话写她的性格，群里 @她 或私聊发图/发语音都能回 ♪", BandColors.Mygo));

            StackPanel guideHdrBtns = new StackPanel { Orientation = Orientation.Horizontal };
            Button goScanBtn = Ui.SmallBtn("去扫码 / 选群", "primary");
            goScanBtn.Click += delegate { SwitchTab("qqlogin"); };
            guideHdrBtns.Children.Add(goScanBtn);
            Button goSetBtn = Ui.SmallBtn("设管理员与说话频率", null);
            goSetBtn.Margin = new Thickness(0);
            goSetBtn.Click += delegate { SwitchTab("settings"); };
            guideHdrBtns.Children.Add(goSetBtn);
            sp.Children.Add(SimpleOnly(Ui.Card("新手三步轻松上手（当前为「简洁模式」，右上角可随时一键切至「详细模式」）", BandColors.Popipa, steps, guideHdrBtns)));

            // Row 1 KPIs: Always visible (Everyday counters with dual Simple/Detailed labels!)
            UniformGridCompat kpiSimpleGrid = new UniformGridCompat(3);
            kpiSimpleGrid.Margin = new Thickness(0, 0, 0, 2);
            TextBlock lbl0, lbl4, lbl5;
            kpiSimpleGrid.AddChild(Ui.TicketOut(out _kpiValues[0], out lbl0, "累计回复次数", BandColors.Popipa));
            RegisterDualText(lbl0, "累计回复次数", "累计模型回合");
            kpiSimpleGrid.AddChild(Ui.TicketOut(out _kpiValues[4], out lbl4, "记住的长期记忆", BandColors.Roselia));
            RegisterDualText(lbl4, "记住的长期记忆", "有效事实 / 历史替代");
            kpiSimpleGrid.AddChild(Ui.TicketOut(out _kpiValues[5], out lbl5, "认识的群友数", BandColors.Afterglow));
            RegisterDualText(lbl5, "认识的群友数", "群友画像 / 已见成员");
            sp.Children.Add(kpiSimpleGrid);

            // Row 2 KPIs: Pro-only Token & Cache engineering metrics
            UniformGridCompat kpiProGrid = new UniformGridCompat(3);
            kpiProGrid.Margin = new Thickness(0, 0, 0, 6);
            kpiProGrid.AddChild(Ui.Ticket(out _kpiValues[1], "平均新增输入 Token", BandColors.Hhw));
            kpiProGrid.AddChild(Ui.Ticket(out _kpiValues[2], "前缀缓存命中率", BandColors.Pasupare));
            kpiProGrid.AddChild(Ui.Ticket(out _kpiValues[3], "归档消息 / 待整理", BandColors.Morfonica));
            sp.Children.Add(ProOnly(kpiProGrid));

            // Whitelisted Group Speaking Selector Card (quick 1-click mute/unmute speaking per whitelisted group!)
            _overviewSpeakHost = new StackPanel();
            _overviewSpeakHost.Children.Add(Ui.Muted("正在读取白名单群聊发言状态..."));
            StackPanel spkHdr = new StackPanel { Orientation = Orientation.Horizontal };
            Button spkAllOn = Ui.SmallBtn("全选发言", null);
            spkAllOn.Click += async delegate { await SetAllWhitelistedSpeakAsync(true); };
            spkHdr.Children.Add(spkAllOn);
            Button spkAllOff = Ui.SmallBtn("全部仅旁听(禁言)", null);
            spkAllOff.Click += async delegate { await SetAllWhitelistedSpeakAsync(false); };
            spkHdr.Children.Add(spkAllOff);
            Button spkManage = Ui.SmallBtn("管理白名单群", null);
            spkManage.Margin = new Thickness(0);
            spkManage.Click += delegate { SwitchTab("qqlogin"); };
            spkHdr.Children.Add(spkManage);
            sp.Children.Add(DualCard(
                "白名单群聊 · 发言选择开关（即使群聊在白名单，也需勾选才会在群里说话）",
                "白名单群聊双层发言控制 (allow.groups 旁听归档 / allow.speakGroups 勾选允许发言)",
                BandColors.Hhw, _overviewSpeakHost, spkHdr));

            // Self-check matrix
            StackPanel scBody = new StackPanel();
            _selfCheckHead = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
            _selfCheckHead.Children.Add(Ui.Muted("(每 60 秒后台自动巡检 0 Token · 点击右侧按钮立即探活并自动修复)"));
            scBody.Children.Add(_selfCheckHead);
            _selfCheckGrid = new UniformGridCompat(3);
            scBody.Children.Add(_selfCheckGrid);
            _selfCheckHealed = Ui.Muted("");
            _selfCheckHealed.Margin = new Thickness(0, 4, 0, 0);
            _selfCheckHealed.Visibility = Visibility.Collapsed;
            scBody.Children.Add(_selfCheckHealed);
            Button scBtn = DualBtn("立即体检并修复", "立即自检并自动修复", "primary");
            scBtn.Padding = new Thickness(9, 3, 9, 3);
            scBtn.FontSize = 11.5;
            scBtn.Click += async delegate { await RunManualSelfCheckAsync(); };
            sp.Children.Add(DualCard(
                "机器人健康状态（每分钟自动巡检，掉线自动尝试恢复）",
                "全链路主动自检与自动自愈 (QQ 内核 / OneBot / AI 引擎 / 记忆库 / 路由策略)",
                BandColors.Pasupare, scBody, scBtn));

            // Live feed + diagnostics (responsive 2-column Grid: feed expands 100% width in Simple Mode!)
            _feedPanel = new StackPanel();
            ScrollViewer feedScroll = Ui.Scroll(_feedPanel);
            feedScroll.Height = 330;
            Border feedWell = new Border { CornerRadius = new CornerRadius(ThemeManager.Current.WellRadius), BorderThickness = new Thickness(1.5), Padding = new Thickness(6), Child = feedScroll };
            feedWell.SetResourceReference(Border.BackgroundProperty, "Bd.Code");
            feedWell.SetResourceReference(Border.BorderBrushProperty, "Bd.Border");
            Button clearBtn = Ui.SmallBtn("清空", null);
            clearBtn.Click += delegate { _feedPanel.Children.Clear(); _feedPanel.Children.Add(Ui.Muted("等待实时事件...")); };
            FrameworkElement feedCard = DualCard("最近消息与回复动态", "实时消息收发与模型唤醒事件流 (LIVE FEED)", BandColors.Popipa, feedWell, clearBtn);

            StackPanel diagBody = new StackPanel();
            _diagChips = Ui.Row();
            _diagChips.Margin = new Thickness(0, 0, 0, 10);
            diagBody.Children.Add(_diagChips);
            WrapPanel ops = Ui.Row();
            _muteToggleBtn = Ui.SmallBtn("◆ 一键全局静音 30 分钟", null);
            _muteToggleBtn.Click += async delegate { await ToggleGlobalMuteAsync(); };
            ops.Children.Add(_muteToggleBtn);
            Button rawBtn = Ui.SmallBtn("▶ 展开 / 收起原始快照", null);
            ops.Children.Add(rawBtn);
            diagBody.Children.Add(ops);
            _diagJsonBox = Ui.Mono(0, true);
            _diagJsonBox.Height = 240;
            _diagJsonBox.Margin = new Thickness(0, 10, 0, 0);
            _diagJsonBox.Visibility = Visibility.Collapsed;
            rawBtn.Click += delegate { _diagJsonBox.Visibility = _diagJsonBox.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible; };
            diagBody.Children.Add(_diagJsonBox);
            FrameworkElement diagCard = ProOnly(Ui.Card("连接与运行态诊断 (/api/status)", BandColors.Morfonica, diagBody, null));

            Grid bottomCols = new Grid();
            bottomCols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _overviewGapCol = new ColumnDefinition { Width = new GridLength(16) };
            _overviewDiagCol = new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) };
            bottomCols.ColumnDefinitions.Add(_overviewGapCol);
            bottomCols.ColumnDefinitions.Add(_overviewDiagCol);
            Grid.SetColumn(feedCard, 0);
            Grid.SetColumn(diagCard, 2);
            bottomCols.Children.Add(feedCard);
            bottomCols.Children.Add(diagCard);

            sp.Children.Add(bottomCols);
            return Ui.Scroll(sp);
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
                    ApplyKnownChats(st, ck);
                    RenderEventFeed(BackendClient.GetList(st, "recentEvents"));
                    RenderSelfCheck(BackendClient.GetObj(st, "selfCheck"));

                    Dictionary<string, object> ob = BackendClient.GetObj(st, "onebot");
                    bool revConn = BackendClient.GetBool(ob, "reverseWsConnected", false);
                    bool fwdConn = BackendClient.GetBool(ob, "forwardWsConnected", false);
                    bool anyConn = revConn || fwdConn;
                    string transport = BackendClient.GetStr(ob, "transport", "auto");
                    SetDot(_dotWs, anyConn ? "good" : "warn");
                    _lblWs.Text = anyConn ? ("OneBot 已连接 (" + transport + ")") : ("OneBot 等待 (" + transport + ")");

                    Dictionary<string, object> rt = BackendClient.GetObj(st, "runtime");
                    string model = BackendClient.GetStr(rt, "model", "gemini-helium-low");
                    SetDot(_dotModel, "good");
                    _lblModel.Text = model;
                    if (_trayModelLine != null) _trayModelLine.Text = "模型: " + model;
                    RenderTaskRuntimeStatus(BackendClient.GetObj(rt, "tasks"));

                    Dictionary<string, object> router = BackendClient.GetObj(st, "router");
                    _isGlobalMuted = BackendClient.GetBool(router, "globalMuted", false);
                    if (_muteToggleBtn != null) _muteToggleBtn.Content = _isGlobalMuted ? "★ 立即恢复聊天响应" : "◆ 一键全局静音 30 分钟";
                    if (_topMuteBtn != null)
                    {
                        _topMuteBtn.ToolTip = _isGlobalMuted ? "当前处于全局静音，点击恢复响应" : "一键切换全局聊天静音 (30 分钟)";
                        if (_isGlobalMuted) _topMuteBtn.Style = Ui.StyleOf("Bd.DangerButton");
                        else _topMuteBtn.ClearValue(FrameworkElement.StyleProperty);
                    }
                    if (_trayMuteBtn != null) _trayMuteBtn.Text = _isGlobalMuted ? "立即恢复聊天响应" : "一键全局静音 30 分钟";

                    Dictionary<string, object> mem = BackendClient.GetObj(st, "memory");
                    Dictionary<string, object> memCounts = BackendClient.GetObj(mem, "memories");
                    Dictionary<string, object> msgCounts = BackendClient.GetObj(mem, "messages");
                    Dictionary<string, object> mbrCounts = BackendClient.GetObj(mem, "members");
                    Dictionary<string, object> tel = BackendClient.GetObj(mem, "telemetry");
                    double uncached = BackendClient.GetDouble(tel, "totalPromptTokensEst", 0);
                    double cached = BackendClient.GetDouble(tel, "totalCachedTokensEst", 0);
                    double hit = BackendClient.GetDouble(tel, "cacheHitRatePct", -1);
                    int hitPct = hit >= 0 ? (int)Math.Max(0, Math.Min(100, Math.Round(hit))) : Pct(cached, uncached + cached);

                    _kpiValues[0].Text = BackendClient.GetInt(tel, "turns", 0).ToString(CultureInfo.InvariantCulture);
                    _kpiValues[1].Text = Math.Round(BackendClient.GetDouble(tel, "avgPromptTokensEst", 0)).ToString(CultureInfo.InvariantCulture);
                    _kpiValues[2].Text = hitPct + "%";
                    _kpiValues[3].Text = BackendClient.GetInt(msgCounts, "total", 0) + " / " + BackendClient.GetInt(msgCounts, "unconsolidated", 0);
                    _kpiValues[4].Text = BackendClient.GetInt(memCounts, "valid", 0) + " / " + BackendClient.GetInt(memCounts, "historical", 0);
                    _kpiValues[5].Text = BackendClient.GetInt(mbrCounts, "profiled", 0) + " / " + BackendClient.GetInt(mbrCounts, "seen", 0);

                    _diagChips.Children.Clear();
                    _diagChips.Children.Add(Ui.ToneChip("OneBot " + (anyConn ? "已连接" : "等待"), anyConn ? "good" : "warn"));
                    _diagChips.Children.Add(Ui.ToneChip("transport " + transport, "info"));
                    _diagChips.Children.Add(Ui.ToneChip("model " + model, "primary"));
                    _diagChips.Children.Add(Ui.ToneChip("runtime " + BackendClient.GetStr(rt, "mode", _client.ReadConfiguredRuntimeMode()), "primary"));
                    _diagChips.Children.Add(Ui.ToneChip(_isGlobalMuted ? "全局静音中" : "正常响应", _isGlobalMuted ? "bad" : "good"));
                    _diagChips.Children.Add(Ui.ToneChip("Gateway " + _client.GatewayBase, "muted"));

                    Dictionary<string, object> snap = new Dictionary<string, object>();
                    snap["onebot"] = ob;
                    snap["runtime"] = rt;
                    snap["router"] = router;
                    snap["memory"] = mem;
                    _diagJsonBox.Text = BackendClient.PrettyJson(snap);
                }
            }
            catch (Exception ex)
            {
                SetDot(_dotModel, "bad");
                _lblModel.Text = "Gateway 未响应";
                if (verboseToast)
                {
                    ShowToast(_client.ReadConfiguredRuntimeMode() == "antigravity"
                        ? "Gateway 未响应：请确认 Antigravity 已打开并启用 qq-agent 插件 (" + ex.Message + ")"
                        : "Gateway 未响应: " + ex.Message);
                }
            }

            // 2. Headless NTQQ daemon
            await RefreshNtqqAsync();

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
                RenderCuaChips(helperOk, locked, awakeActive, BackendClient.GetInt(cua, "keepAwakePid", 0));
                if (_trayCuaBtn != null) _trayCuaBtn.Text = _isCuaEnabled ? "关闭桌面操控 (CUA)" : "开启桌面操控 (CUA)";
                if (_trayKeepAwakeBtn != null) _trayKeepAwakeBtn.Text = _isKeepAwakeEnabled ? "关闭防息屏保活" : "开启防息屏保活";
            }
            catch { }
        }

        private void ApplyKnownChats(Dictionary<string, object> st, string ck)
        {
            ArrayList known = BackendClient.GetList(st, "knownChats");
            if (_chatKeyBox == null || known.Count == 0) return;
            _suppressChatKeyChange = true;
            try
            {
                for (int i = 0; i < known.Count; i++)
                {
                    string k = known[i] != null ? known[i].ToString() : "";
                    if (!string.IsNullOrEmpty(k) && !_chatKeyBox.Items.Contains(k)) _chatKeyBox.Items.Add(k);
                }
            }
            finally
            {
                _suppressChatKeyChange = false;
            }
            string activeCk = BackendClient.GetStr(st, "activeChatKey", "");
            if ((string.IsNullOrEmpty(ck) || ck == "group:123456789") && !known.Contains("group:123456789"))
            {
                SetSelectedChatKey(!string.IsNullOrEmpty(activeCk) ? activeCk : known[0].ToString());
            }
        }

        private static Color EventColor(string type)
        {
            switch (type)
            {
                case "message_in": return BandColors.Popipa;
                case "episodes_swept": return BandColors.Morfonica;
                case "message_out":
                case "send":
                case "turn_done": return BandColors.Pasupare;
                case "turn_start": return BandColors.Morfonica;
                case "consolidate_done":
                case "sticker_collected":
                case "task_review": return BandColors.Hhw;
                case "selfcheck": return BandColors.Ras;
                default:
                    return (type ?? "").IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0 ? BandColors.Afterglow : ThemeManager.Current.RoseliaText;
            }
        }

        private void RenderEventFeed(ArrayList evs)
        {
            if (_feedPanel == null) return;
            string sig = evs.Count + ":" + (evs.Count > 0 ? BackendClient.GetStr(evs[evs.Count - 1] as Dictionary<string, object>, "tsMs", "") : "") + ":" + (ThemeManager.Current.IsDark ? "d" : "l");
            if (sig == _lastFeedSignature) return;
            _lastFeedSignature = sig;
            _feedPanel.Children.Clear();
            if (evs.Count == 0)
            {
                _feedPanel.Children.Add(Ui.Muted("(当前进程启动后暂无新事件；发送一条 QQ 消息即可在此实时看到收发与唤醒记录)"));
                return;
            }
            for (int i = evs.Count - 1; i >= 0; i--)
            {
                Dictionary<string, object> ev = evs[i] as Dictionary<string, object>;
                if (ev == null) continue;
                string type = BackendClient.GetStr(ev, "type", "event");
                DockPanel row = new DockPanel { Margin = new Thickness(6, 4, 6, 4) };
                TextBlock time = Ui.Text(FmtClock(BackendClient.GetDouble(ev, "tsMs", 0)), 11, FontWeights.Normal, "Bd.Muted");
                time.FontFamily = Ui.MonoFont;
                time.Margin = new Thickness(0, 0, 8, 0);
                time.VerticalAlignment = VerticalAlignment.Top;
                DockPanel.SetDock(time, Dock.Left);
                row.Children.Add(time);
                Border chip = Ui.Chip(type, EventColor(type));
                chip.VerticalAlignment = VerticalAlignment.Top;
                DockPanel.SetDock(chip, Dock.Left);
                row.Children.Add(chip);
                TextBlock sum = Ui.Text(BackendClient.GetStr(ev, "summary", ""), 12, FontWeights.Normal, "Bd.Text");
                row.Children.Add(sum);
                _feedPanel.Children.Add(row);
                Border sep = new Border { Height = 1, Opacity = 0.7, Margin = new Thickness(6, 0, 6, 0) };
                sep.SetResourceReference(Border.BackgroundProperty, "Bd.Border");
                _feedPanel.Children.Add(sep);
            }
        }

        private void RenderSelfCheck(Dictionary<string, object> sc)
        {
            if (_selfCheckGrid == null || sc == null) return;
            _lastSelfCheckData = sc;
            ArrayList checks = BackendClient.GetList(sc, "checks");
            if (checks.Count == 0) return;

            string overall = BackendClient.GetStr(sc, "overall", "unknown");
            string tone = overall == "healthy" ? "good" : ((overall == "action_required" || overall == "warning") ? "warn" : "bad");
            string label = overall == "healthy" ? "★ 全链路正常 HEALTHY"
                : (overall == "action_required" ? "★ 需扫码确认 ACTION REQUIRED"
                   : (overall == "warning" ? "★ 注意事项 WARNING" : "★ 链路异常 " + overall.ToUpperInvariant()));
            _selfCheckHead.Children.Clear();
            _selfCheckHead.Children.Add(Ui.ToneChip(label, tone));
            TextBlock time = Ui.Muted("巡检时间 " + FmtDateTime(BackendClient.GetDouble(sc, "tsMs", 0)));
            time.Margin = new Thickness(4, 0, 10, 0);
            _selfCheckHead.Children.Add(time);
            _selfCheckHead.Children.Add(Ui.Muted(BackendClient.GetStr(sc, "summary", "")));

            _selfCheckGrid.ClearAll();
            int shownCount = 0;
            for (int i = 0; i < checks.Count; i++)
            {
                Dictionary<string, object> c = checks[i] as Dictionary<string, object>;
                if (c == null) continue;
                string st = BackendClient.GetStr(c, "status", "warn");
                // In Simple Mode, hide technical green sub-check cards so users only see items needing attention!
                if (_isSimpleMode && st == "ok") continue;
                shownCount++;
                Color col = st == "ok" ? ThemeManager.Current.Good
                    : (st == "action_required" ? ThemeManager.Current.Star
                       : (st == "warn" ? ThemeManager.Current.Warn : ThemeManager.Current.Bad));
                StackPanel inner = new StackPanel();
                StackPanel titleRow = new StackPanel { Orientation = Orientation.Horizontal };
                Border lamp = Ui.Lamp(col, 9);
                lamp.Margin = new Thickness(0, 0, 7, 0);
                titleRow.Children.Add(lamp);
                TextBlock tt = Ui.Text(BackendClient.GetStr(c, "title", BackendClient.GetStr(c, "id", "")), 12.5, FontWeights.Black, "Bd.Text");
                tt.TextWrapping = TextWrapping.NoWrap;
                titleRow.Children.Add(tt);
                double ms = BackendClient.GetDouble(c, "latencyMs", BackendClient.GetDouble(c, "durationMs", -1));
                if (ms >= 0 && !_isSimpleMode)
                {
                    TextBlock msT = Ui.Muted("  " + Math.Round(ms) + "ms");
                    msT.FontFamily = Ui.MonoFont;
                    titleRow.Children.Add(msT);
                }
                inner.Children.Add(titleRow);
                TextBlock det = Ui.Text(BackendClient.GetStr(c, "detail", ""), 11.5, FontWeights.Normal, "Bd.Muted");
                det.Margin = new Thickness(0, 4, 0, 0);
                inner.Children.Add(det);

                Grid rowGrid = new Grid();
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                rowGrid.Children.Add(new Border { Background = ThemeManager.Brush(col) });
                Border pad = new Border { Padding = new Thickness(10, 8, 10, 9), Child = inner };
                Grid.SetColumn(pad, 1);
                rowGrid.Children.Add(pad);

                Border item = new Border
                {
                    CornerRadius = new CornerRadius(0),
                    BorderThickness = new Thickness(2),
                    Margin = new Thickness(0, 0, 10, 10),
                    SnapsToDevicePixels = true,
                    Child = rowGrid
                };
                item.SetResourceReference(Border.BackgroundProperty, "Bd.Card2");
                item.SetResourceReference(Border.BorderBrushProperty, "Bd.Border");
                _selfCheckGrid.AddChild(item);
            }
            _selfCheckGrid.Visibility = shownCount > 0 ? Visibility.Visible : Visibility.Collapsed;
            ArrayList healed = BackendClient.GetList(sc, "healedActions");
            _selfCheckHealed.Text = healed.Count > 0 ? ("✨ 自动修复：" + JoinList(healed)) : "";
            _selfCheckHealed.Visibility = healed.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private async Task RunManualSelfCheckAsync()
        {
            ShowToast("正在执行 5 层全链路主动自检与自动自愈...");
            try
            {
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["autoHeal"] = true;
                Dictionary<string, object> report = await _client.RequestJsonAsync(_client.GatewayBase, "/api/selfcheck", "POST", body, 12000);
                RenderSelfCheck(report);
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
                    ShowToast(overall == "healthy" ? "✅ 全链路 5 项自检全部通过！" : ("自检完成: " + BackendClient.GetStr(report, "summary", overall)));
                }
            }
            catch (Exception ex)
            {
                ShowToast("自检请求失败: " + ex.Message);
            }
        }

        private void RenderOverviewSpeakGroups()
        {
            if (_overviewSpeakHost == null) return;
            _overviewSpeakHost.Children.Clear();
            if (_allowGroups.Count == 0)
            {
                _overviewSpeakHost.Children.Add(Ui.Muted("当前尚未添加白名单 QQ 群。点右上角「管理白名单群」添加群号后，可在此一键勾选允许说话的群。"));
                return;
            }
            WrapPanel wp = Ui.Row();
            for (int i = 0; i < _allowGroups.Count; i++)
            {
                string gid = _allowGroups[i];
                wp.Children.Add(BuildSpeakTogglePill(gid, IsGroupSpeakChecked(gid), true));
            }
            _overviewSpeakHost.Children.Add(wp);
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

        private async Task SweepEpisodesNowAsync()
        {
            ShowToast("✦ 正在归档清理已完成与闲置的 QQ 后台会话...");
            try
            {
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["forceRetireIdle"] = true;
                Dictionary<string, object> res = await _client.RequestJsonAsync(_client.GatewayBase, "/api/episodes/sweep", "POST", body, 20000);
                await RefreshLiveStatusAsync(false);
                int cnt = BackendClient.GetInt(res, "sweptCount", 0);
                int inFlight = BackendClient.GetInt(res, "activeInFlightCount", 0);
                if (cnt > 0)
                {
                    ShowToast("✓ 已归档收起 " + cnt + " 条闲置/残留会话（记忆与思考记录均已完整保留）");
                }
                else if (inFlight > 0)
                {
                    ShowToast("✓ 历史残留已清空（当前有 " + inFlight + " 条对话正在回复中，回复完自动收起）");
                }
                else
                {
                    ShowToast("✓ 左侧对话栏已经非常干净啦，没有残留会话 ♪");
                }
            }
            catch (Exception ex)
            {
                ShowToast("清理会话失败: " + ex.Message);
            }
        }

        private async Task TriggerConsolidateAsync()
        {
            ShowToast("🌙 正在执行后台睡眠时间记忆整理...");
            try
            {
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["chatKey"] = GetSelectedChatKey();
                Dictionary<string, object> res = await _client.RequestJsonAsync(_client.GatewayBase, "/api/memory/consolidate", "POST", body, 60000);
                await RefreshAllTabsAsync();
                ShowToast("睡眠记忆整理完成：" + BackendClient.GetList(res, "runs").Count + " 个会话已处理");
            }
            catch (Exception ex)
            {
                ShowToast("睡眠整理失败: " + ex.Message);
            }
        }
    }
}
