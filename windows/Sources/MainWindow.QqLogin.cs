// QQ login tab: QR stage, quick-login account pills, joined-group whitelist toggles, kernel logs.
// Sidecar rule: in runtime.mode == "antigravity" the Gateway is owned by Antigravity's qq-gateway
// sidecar — this UI never spawns src/gateway/cli.mjs unless runtime.mode == "direct-llm".

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Forms = System.Windows.Forms;
using Path = System.Windows.Shapes.Path;

namespace AntigravityQQStudio
{
    public sealed partial class MainWindow
    {
        private Border _qrStateChip;
        private Grid _qrStageHost;
        private Image _qrImage;
        private StackPanel _qrOnlinePanel;
        private TextBlock _qrPlaceholder;
        private TextBlock _qrStateText;
        private TextBlock _qrHintText;
        private WrapPanel _quickLoginPanel;
        private WrapPanel _ntqqProfileChips;
        private TextBlock _qqAccountSummary;
        private StackPanel _groupsPanel;
        private TextBox _ntqqLogsBox;
        private string _lastGroupsSig = "";
        private string _lastQuickSig = "";
        private string _lastOnlineSig = "";
        private StackPanel _loginSpeakChecklistPanel;
        private readonly List<string> _allowGroups = new List<string>();
        private readonly List<string> _speakGroups = new List<string>();
        private bool _speakGroupsConfigured = false;
        private readonly Dictionary<string, string> _knownGroupNames = new Dictionary<string, string>();

        private UIElement BuildQqLoginTab()
        {
            Color band = BandColors.ForTab("qqlogin");
            StackPanel page = new StackPanel();
            page.Children.Add(DualPageTitle("QQ 扫码登录与群聊开关", "QQ 账号与登录", "BACKSTAGE PASS", band, "qqlogin"));

            // ----- Left: QR stage -----
            StackPanel left = new StackPanel();
            _qrStateText = Ui.Muted("用手机 QQ 扫码即可上线 · 直连本机官方 QQNT 内核");
            _qrStateText.TextAlignment = TextAlignment.Center;
            _qrStateText.HorizontalAlignment = HorizontalAlignment.Center;
            left.Children.Add(_qrStateText);

            _qrStageHost = new Grid { Width = 236, Height = 236 };
            _qrImage = new Image { Width = 220, Height = 220, Stretch = Stretch.Uniform };
            RenderOptions.SetBitmapScalingMode(_qrImage, BitmapScalingMode.NearestNeighbor);
            _qrPlaceholder = new TextBlock
            {
                Text = "点击下方「获取 / 刷新二维码」\n生成手机 QQ 扫码登录码",
                Foreground = ThemeManager.Brush(BandColors.Hex("#8A6A80")),
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold
            };
            _qrOnlinePanel = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Visibility = Visibility.Collapsed };
            _qrStageHost.Children.Add(_qrPlaceholder);
            _qrStageHost.Children.Add(_qrImage);
            _qrStageHost.Children.Add(_qrOnlinePanel);

            Border qrWhite = new Border
            {
                Width = 240,
                Height = 240,
                Background = Brushes.White,
                Child = _qrStageHost
            };
            Grid qrHolder = Ui.PixelFrame(qrWhite, BandColors.Popipa, BandColors.Hhw, "Bd.Card", new Thickness(8));
            qrHolder.HorizontalAlignment = HorizontalAlignment.Center;
            qrHolder.Margin = new Thickness(0, 14, 0, 12);
            left.Children.Add(qrHolder);

            _qrHintText = Ui.Muted("正在检测本地 QQ 登录服务...");
            _qrHintText.TextAlignment = TextAlignment.Center;
            _qrHintText.HorizontalAlignment = HorizontalAlignment.Center;
            _qrHintText.Margin = new Thickness(0, 0, 0, 12);
            left.Children.Add(_qrHintText);

            WrapPanel btnRow = Ui.Row();
            btnRow.HorizontalAlignment = HorizontalAlignment.Center;
            Button qrBtn = Ui.IconBtn("refresh", "获取 / 刷新二维码", "primary");
            qrBtn.Margin = new Thickness(4);
            qrBtn.Click += async delegate { await RequestQrCodeAsync(); };
            btnRow.Children.Add(qrBtn);
            Button restartBtn = DualBtn("重新连接", "重启内核", null);
            restartBtn.Margin = new Thickness(4);
            restartBtn.Click += async delegate { await PostNtqqActionAsync("/api/ntqq/restart", "正在重启无头 QQ 内核..."); };
            btnRow.Children.Add(restartBtn);
            Button stopBtn = Ui.Btn("停止内核", "danger");
            stopBtn.Margin = new Thickness(4);
            stopBtn.Click += async delegate
            {
                if (!await ConfirmAsync("确认内核操作", "确定要停止无头 QQ 内核吗？机器人将暂停收发消息。", "停止")) return;
                await PostNtqqActionAsync("/api/ntqq/stop", "已停止无头 QQ 内核");
            };
            btnRow.Children.Add(ProOnly(stopBtn));
            Button logoutBtn = DualBtn("退出换号", "退出登录", "danger");
            logoutBtn.Margin = new Thickness(4);
            logoutBtn.Click += async delegate
            {
                if (!await ConfirmAsync("退出 QQ 登录", "确定退出当前 QQ 并清除登录态吗？之后需要重新扫码。", "退出登录")) return;
                await PostNtqqActionAsync("/api/ntqq/logout", "已退出 QQ 登录");
            };
            btnRow.Children.Add(logoutBtn);
            left.Children.Add(btnRow);

            _quickLoginPanel = Ui.Row();
            _quickLoginPanel.HorizontalAlignment = HorizontalAlignment.Center;
            _quickLoginPanel.Margin = new Thickness(0, 12, 0, 0);
            left.Children.Add(_quickLoginPanel);

            _qrStateChip = Ui.ToneChip("检测中...", "warn");
            FrameworkElement leftCard = DualCard("手机 QQ 扫码登录", "自研无头 NTQQ 扫码登录", BandColors.Popipa, left, _qrStateChip);

            // ----- Right: runtime, groups, logs -----
            StackPanel rightBody = new StackPanel();
            _ntqqProfileChips = Ui.Row();
            _ntqqProfileChips.Margin = new Thickness(0, 0, 0, 8);
            rightBody.Children.Add(ProOnly(_ntqqProfileChips));
            _qqAccountSummary = Ui.Text("当前连接摘要：等待读取...", 12, FontWeights.SemiBold, "Bd.Muted");
            _qqAccountSummary.LineHeight = 20;
            rightBody.Children.Add(ProOnly(_qqAccountSummary));

            WrapPanel gwRow = Ui.Row();
            gwRow.Margin = new Thickness(0, 10, 0, 12);
            Button gwBtn = Ui.SmallBtn("检查 / 启动本地 Gateway", null);
            gwBtn.Click += async delegate { await CheckOrStartGatewayAsync(); };
            gwRow.Children.Add(gwBtn);
            Button wsBtn = Ui.SmallBtn("刷新协议连接状态", null);
            wsBtn.Click += async delegate { await RefreshLiveStatusAsync(true); };
            gwRow.Children.Add(wsBtn);
            rightBody.Children.Add(ProOnly(gwRow));

            TextBlock speakHdr = Ui.Text("白名单群聊 · 发言勾选（即使在白名单，也需勾选才会在群里说话）", 12.5, FontWeights.Black, "Bd.Primary");
            speakHdr.Margin = new Thickness(0, 0, 0, 6);
            rightBody.Children.Add(speakHdr);
            _loginSpeakChecklistPanel = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            rightBody.Children.Add(_loginSpeakChecklistPanel);

            TextBlock grpTitle = Ui.Text("已加入 QQ 群 · 先加白名单，再勾选是否允许群内说话", 13, FontWeights.Black, "Bd.Text");
            grpTitle.Margin = new Thickness(0, 0, 0, 8);
            RegisterDualText(grpTitle, "全部已加入的 QQ 群（先点「+ 加入白名单」，再勾选「允许说话」即可发言）", "已加入 QQ 群 · 白名单与群内发言双层开关");
            rightBody.Children.Add(grpTitle);
            _groupsPanel = new StackPanel();
            _groupsPanel.Children.Add(Ui.Muted("扫码上线后自动拉取已加入 QQ 群列表，可一键开启群白名单并勾选发言群。"));
            ScrollViewer gsv = Ui.Scroll(_groupsPanel);
            gsv.MaxHeight = 320;
            rightBody.Children.Add(gsv);

            StackPanel hdrBtns = new StackPanel { Orientation = Orientation.Horizontal };
            Button allOnBtn = Ui.SmallBtn("全选发言", null);
            allOnBtn.Click += async delegate { await SetAllWhitelistedSpeakAsync(true); };
            hdrBtns.Children.Add(allOnBtn);
            Button allOffBtn = Ui.SmallBtn("全部禁言", null);
            allOffBtn.Click += async delegate { await SetAllWhitelistedSpeakAsync(false); };
            hdrBtns.Children.Add(allOffBtn);
            Button refGroupsBtn = Ui.SmallBtn("刷新群列表", null);
            refGroupsBtn.Click += async delegate { await PostNtqqActionAsync("/api/ntqq/refresh-groups", "正在刷新已加入群列表..."); };
            hdrBtns.Children.Add(refGroupsBtn);
            Button refStBtn = Ui.SmallBtn("刷新状态", null);
            refStBtn.Margin = new Thickness(0);
            refStBtn.Click += async delegate { await LoadConfigAsync(); await RefreshNtqqAsync(); };
            hdrBtns.Children.Add(ProOnly(refStBtn));

            StackPanel right = new StackPanel();
            right.Children.Add(DualCard("群聊白名单与发言开关", "运行态 & 群白名单/发言开关", BandColors.Hhw, rightBody, hdrBtns));
            _ntqqLogsBox = Ui.Mono(0, true);
            _ntqqLogsBox.Height = 220;
            _ntqqLogsBox.Text = "等待日志...";
            right.Children.Add(ProOnly(Ui.Card("NTQQ 内核实时日志", BandColors.Mujica, _ntqqLogsBox, null)));

            page.Children.Add(Ui.Columns(leftCard, right, 1, 1.15));
            return Ui.Scroll(page);
        }

        private async Task CheckOrStartGatewayAsync()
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
                // Red line #3: never spawn a standalone Gateway in antigravity mode.
                ShowToast("Antigravity 模式下 Gateway 由 qq-gateway Sidecar 托管：请保持 Antigravity 开启并启用 qq-agent 插件");
                return;
            }
            _client.SpawnDetachedNode("src/gateway/cli.mjs", "start");
            await Task.Delay(900);
            await RefreshLiveStatusAsync(true);
        }

        private async Task RefreshNtqqAsync()
        {
            try
            {
                Dictionary<string, object> nt = await _client.RequestJsonAsync(_client.NtqqBase, "/api/ntqq/status", "GET", null, 4000);
                UpdateNtqqUi(nt);
            }
            catch
            {
                if (_qrHintText != null) _qrHintText.Text = "本地 127.0.0.1:3191 自研无头 NTQQ 守护进程未启动";
                SetDot(_dotQq, "bad");
                if (_lblQq != null) _lblQq.Text = "QQ 内核未启动";
            }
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
                    if (accts.Count > 0) await PostNtqqActionAsync("/api/ntqq/start", "正在自动唤醒无头 QQ 内核...");
                    else await RequestQrCodeAsync();
                }
            }
            catch { }
        }

        private static string NtqqStateLabel(string state, out string tone)
        {
            tone = "warn";
            switch (state)
            {
                case "online": tone = "good"; return "已在线";
                case "qr_ready": return "待扫码";
                case "qr_scanned": return "已扫码待确认";
                case "qr_expired": return "二维码过期";
                case "reconnecting": return "断线重连中";
                case "kicked": tone = "bad"; return "登录已失效";
                case "logging_in": return "登录中";
                case "quick_login": return "快速登录中";
                case "starting": return "启动中";
                case "session_init": return "初始化会话";
                case "stopped": tone = "muted"; return "已停止";
                case "offline": tone = "bad"; return "离线";
                case "error": tone = "bad"; return "异常";
                case "unavailable": tone = "bad"; return "未检测到本地 QQNT";
                default: return string.IsNullOrEmpty(state) ? "未知" : state;
            }
        }

        private void UpdateNtqqUi(Dictionary<string, object> nt)
        {
            if (nt == null || _qrStateText == null) return;
            string state = BackendClient.GetStr(nt, "state", "stopped");
            string stateText = BackendClient.GetStr(nt, "stateText", "");
            string lastError = BackendClient.GetStr(nt, "lastError", "");
            string uin = BackendClient.GetStr(nt, "selfUin", "");
            string nick = BackendClient.GetStr(nt, "selfNick", "");
            string engine = BackendClient.GetStr(nt, "engine", "win-ntqq");
            bool wsConn = BackendClient.GetBool(nt, "reverseWsConnected", false);
            bool online = state == "online";
            string tone;
            string stateLabel = NtqqStateLabel(state, out tone);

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
                    try { _trayIcon.ShowBalloonTip(5000, "⚠️ QQ 机器人掉线提醒", reason + "（打开主控台扫码即可恢复）", Forms.ToolTipIcon.Warning); }
                    catch { }
                }
            }

            SetDot(_dotQq, tone == "muted" ? "warn" : tone);
            _lblQq.Text = online ? ("QQ " + uin + (string.IsNullOrEmpty(nick) ? "" : " · " + nick)) : ("QQ " + stateLabel);
            if (_trayQqLine != null)
            {
                _trayQqLine.Text = online ? ("★ QQ 已在线: " + uin) : ((tone == "bad" ? "✕ QQ: " : "● QQ: ") + (string.IsNullOrEmpty(stateText) ? stateLabel : stateText));
            }

            Border chip = Ui.ToneChip(stateLabel, tone);
            if (_qrStateChip != null)
            {
                _qrStateChip.Background = chip.Background;
                _qrStateChip.BorderBrush = chip.BorderBrush;
                TextBlock tb = _qrStateChip.Child as TextBlock;
                TextBlock src = chip.Child as TextBlock;
                if (tb != null && src != null) { tb.Text = src.Text; tb.Foreground = src.Foreground; }
            }
            _qrStateText.Text = string.IsNullOrEmpty(stateText) ? "零 Docker · 免云端签名服 · 直连官方 QQNT 内核 (win-ntqq)" : stateText;

            if (online)
            {
                _qrHintText.Text = wsConn ? ("★ OneBot 反向 WS 已连接 " + BackendClient.GetStr(nt, "reverseWsUrl", "")) : ("⏳ 正在连接反向 WS " + BackendClient.GetStr(nt, "reverseWsUrl", ""));
            }
            else if (!string.IsNullOrEmpty(lastError) && stateText.IndexOf(lastError, StringComparison.Ordinal) < 0)
            {
                _qrHintText.Text = "⚠️ " + lastError;
            }
            else
            {
                _qrHintText.Text = "";
            }

            Dictionary<string, object> qr = BackendClient.GetObj(nt, "qr");
            string dataUrl = BackendClient.GetStr(qr, "pngDataUrl", "");
            if (online)
            {
                _qrImage.Source = null;
                _qrPlaceholder.Visibility = Visibility.Collapsed;
                _qrOnlinePanel.Visibility = Visibility.Visible;
                string sig = uin + "|" + nick;
                if (sig != _lastOnlineSig)
                {
                    _lastOnlineSig = sig;
                    _qrOnlinePanel.Children.Clear();
                    string avatarUrl = BackendClient.GetStr(nt, "avatarUrl", "");
                    if (!string.IsNullOrEmpty(avatarUrl))
                    {
                        Border av = new Border
                        {
                            Width = 100, Height = 100, CornerRadius = new CornerRadius(50),
                            BorderThickness = new Thickness(4), BorderBrush = ThemeManager.Brush(BandColors.Popipa),
                            HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 8),
                            Background = new ImageBrush(LoadRemoteImage(avatarUrl, 200)) { Stretch = Stretch.UniformToFill }
                        };
                        _qrOnlinePanel.Children.Add(av);
                    }
                    _qrOnlinePanel.Children.Add(new TextBlock { Text = string.IsNullOrEmpty(nick) ? uin : nick, FontSize = 16, FontWeight = FontWeights.Black, Foreground = ThemeManager.Brush(BandColors.Hex("#3B2443")), HorizontalAlignment = HorizontalAlignment.Center });
                    _qrOnlinePanel.Children.Add(new TextBlock { Text = "QQ " + uin, FontSize = 12, Foreground = ThemeManager.Brush(BandColors.Hex("#94728C")), HorizontalAlignment = HorizontalAlignment.Center });
                    _qrOnlinePanel.Children.Add(new TextBlock { Text = "★ ON STAGE ★", FontSize = 12.5, FontWeight = FontWeights.Black, Foreground = ThemeManager.Brush(BandColors.Popipa), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 0) });
                }
            }
            else
            {
                _lastOnlineSig = "";
                _qrOnlinePanel.Visibility = Visibility.Collapsed;
                if (!string.IsNullOrEmpty(dataUrl))
                {
                    BitmapImage bmp = DecodeDataUrl(dataUrl);
                    if (bmp != null)
                    {
                        _qrImage.Source = bmp;
                        _qrPlaceholder.Visibility = Visibility.Collapsed;
                    }
                    double expire = BackendClient.GetDouble(qr, "expireAtMs", 0);
                    if (expire > 0)
                    {
                        long left = (long)Math.Max(0, Math.Round((expire - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()) / 1000.0));
                        _qrHintText.Text = "二维码有效剩余约 " + left + " 秒 · 用手机 QQ 扫码后自动连接";
                    }
                }
                else
                {
                    _qrImage.Source = null;
                    _qrPlaceholder.Visibility = Visibility.Visible;
                    _qrPlaceholder.Text = string.IsNullOrEmpty(stateText) ? "点击下方「获取 / 刷新二维码」\n启动自研无头 NTQQ 内核" : stateText;
                }
            }

            RenderQuickLogin(BackendClient.GetList(nt, "quickLoginAccounts"));

            _ntqqProfileChips.Children.Clear();
            _ntqqProfileChips.Children.Add(Ui.ToneChip("engine " + engine, "info"));
            _ntqqProfileChips.Children.Add(Ui.ToneChip("QQNT " + BackendClient.GetStr(nt, "qqVersion", "-"), "primary"));
            _ntqqProfileChips.Children.Add(Ui.ToneChip("PID " + BackendClient.GetStr(nt, "pid", "-"), "primary"));
            _ntqqProfileChips.Children.Add(Ui.ToneChip("RSS " + BackendClient.GetStr(nt, "rssMb", "0") + " MB", "primary"));
            _ntqqProfileChips.Children.Add(Ui.ToneChip("反向WS " + (wsConn ? "已连" : "未连"), wsConn ? "good" : "warn"));

            _qqAccountSummary.Text = string.Format(
                "工作目录: {0}\n协议内核: {1} ({2})\n自研反向 WS: {3}\n当前账号: {4}",
                _client.ProjectRoot,
                engine,
                BackendClient.GetBool(nt, "available", false) ? "已就绪 · 直连官方 QQNT wrapper.node" : "未检测到本机官方 QQNT",
                BackendClient.GetStr(nt, "reverseWsUrl", "-"),
                string.IsNullOrEmpty(uin) ? "未登录" : (uin + " " + nick));

            RenderGroups(BackendClient.GetList(nt, "groups"));

            ArrayList logs = BackendClient.GetList(nt, "logs");
            if (logs.Count > 0)
            {
                StringBuilder sb = new StringBuilder();
                int start = Math.Max(0, logs.Count - 40);
                for (int i = start; i < logs.Count; i++)
                {
                    Dictionary<string, object> item = logs[i] as Dictionary<string, object>;
                    if (item == null) continue;
                    sb.Append("[").Append(FmtClock(BackendClient.GetDouble(item, "tsMs", 0))).Append("] ")
                      .Append(BackendClient.GetStr(item, "level", "info").ToUpperInvariant()).Append(": ")
                      .AppendLine(BackendClient.GetStr(item, "message", ""));
                }
                string txt = sb.ToString();
                if (_ntqqLogsBox.Text != txt)
                {
                    _ntqqLogsBox.Text = txt;
                    _ntqqLogsBox.ScrollToEnd();
                }
            }

            if (!_autoLoginSwitchDone)
            {
                _autoLoginSwitchDone = true;
                if ((state == "qr_ready" || state == "qr_expired" || state == "kicked" || state == "stopped" || state == "offline") && _activeTab == "overview")
                {
                    SwitchTab("qqlogin");
                    ShowToast("QQ 尚未登录，已为你切换到扫码页面 ★");
                }
            }
        }

        private void RenderQuickLogin(ArrayList accts)
        {
            StringBuilder sigB = new StringBuilder();
            for (int i = 0; i < accts.Count; i++)
            {
                Dictionary<string, object> a = accts[i] as Dictionary<string, object>;
                if (a != null) sigB.Append(BackendClient.GetStr(a, "uin", "")).Append(',');
            }
            string sig = sigB.ToString();
            if (sig == _lastQuickSig) return;
            _lastQuickSig = sig;
            _quickLoginPanel.Children.Clear();
            if (accts.Count == 0) return;
            TextBlock lbl = Ui.Text("快速登录：", 12, FontWeights.Black, "Bd.Muted");
            lbl.Margin = new Thickness(0, 0, 6, 0);
            _quickLoginPanel.Children.Add(lbl);
            for (int i = 0; i < accts.Count; i++)
            {
                Dictionary<string, object> a = accts[i] as Dictionary<string, object>;
                if (a == null) continue;
                string uin = BackendClient.GetStr(a, "uin", "");
                string nick = BackendClient.GetStr(a, "nickName", uin);
                string face = BackendClient.GetStr(a, "faceUrl", "");
                StackPanel content = new StackPanel { Orientation = Orientation.Horizontal };
                if (!string.IsNullOrEmpty(face))
                {
                    Border avatar = new Border { Width = 24, Height = 24, Margin = new Thickness(0, 0, 8, 0), BorderBrush = ThemeManager.Brush(ThemeManager.Current.Ink), BorderThickness = new Thickness(2) };
                    avatar.Background = new ImageBrush(LoadRemoteImage(face, 64)) { Stretch = Stretch.UniformToFill };
                    content.Children.Add(avatar);
                }
                else
                {
                    content.Children.Add(Ui.Avatar(nick, BandColors.ForKey(uin), 26));
                }
                content.Children.Add(new TextBlock { Text = nick + " (" + uin + ")", VerticalAlignment = VerticalAlignment.Center });
                Button pill = Ui.Btn("", null);
                pill.Content = content;
                pill.Padding = new Thickness(5, 4, 12, 4);
                pill.Margin = new Thickness(0, 4, 8, 4);
                string capturedUin = uin;
                pill.Click += async delegate { await QuickLoginAsync(capturedUin); };
                _quickLoginPanel.Children.Add(pill);
            }
        }

        private bool IsGroupSpeakChecked(string gid)
        {
            if (string.IsNullOrEmpty(gid) || !_allowGroups.Contains(gid)) return false;
            if (!_speakGroupsConfigured) return true;
            return _speakGroups.Contains(gid);
        }

        private List<string> EffectiveSpeakGroupsList()
        {
            List<string> res = new List<string>();
            for (int i = 0; i < _allowGroups.Count; i++)
            {
                string g = _allowGroups[i];
                if (IsGroupSpeakChecked(g) && !res.Contains(g)) res.Add(g);
            }
            return res;
        }

        private string FormatGroupLabel(string gid)
        {
            string nm;
            if (_knownGroupNames.TryGetValue(gid, out nm) && !string.IsNullOrEmpty(nm) && nm != gid)
            {
                return nm + " (" + gid + ")";
            }
            return "群 " + gid;
        }

        private void RenderAllGroupSpeakPanels()
        {
            RenderLoginWhitelistChecklist();
            RenderOverviewSpeakGroups();
            RenderSettingsSpeakGroups(null);
        }

        private void RenderLoginWhitelistChecklist()
        {
            if (_loginSpeakChecklistPanel == null) return;
            _loginSpeakChecklistPanel.Children.Clear();
            if (_allowGroups.Count == 0)
            {
                _loginSpeakChecklistPanel.Children.Add(Ui.Well(Ui.Muted("当前白名单还没有任何 QQ 群。在下方列表点「+ 加入白名单」或在常用设置填群号后，即可在此勾选允许说话的群。")));
                return;
            }
            WrapPanel wp = Ui.Row();
            for (int i = 0; i < _allowGroups.Count; i++)
            {
                string gid = _allowGroups[i];
                bool speak = IsGroupSpeakChecked(gid);
                wp.Children.Add(BuildSpeakTogglePill(gid, speak, true));
            }
            _loginSpeakChecklistPanel.Children.Add(Ui.Well(wp));
        }

        private Border BuildSpeakTogglePill(string gid, bool speak, bool immediateSave)
        {
            CheckBox cb = new CheckBox
            {
                IsChecked = speak,
                Content = FormatGroupLabel(gid) + (speak ? " · 允许说话" : " · 仅旁听(禁言)"),
                Margin = new Thickness(0),
                Foreground = ThemeManager.Brush(speak ? ThemeManager.Current.Good : ThemeManager.Current.Muted),
                FontWeight = FontWeights.Bold
            };
            string capGid = gid;
            if (immediateSave)
            {
                cb.Click += async delegate
                {
                    bool want = cb.IsChecked == true;
                    await SetGroupSpeakAsync(capGid, want);
                };
            }
            else
            {
                cb.Click += delegate
                {
                    bool want = cb.IsChecked == true;
                    OnDraftSettingsSpeakToggled(capGid, want);
                };
            }
            Border pill = new Border
            {
                CornerRadius = new CornerRadius(Ui.CurrentKind == SkinStyleKind.AnimeDiary ? 16 : ThemeManager.Current.WellRadius),
                BorderThickness = new Thickness(1.5),
                Padding = new Thickness(11, 5, 13, 5),
                Margin = new Thickness(0, 3, 8, 3),
                SnapsToDevicePixels = true,
                Child = cb
            };
            pill.SetResourceReference(Border.BackgroundProperty, speak ? "Bd.Popover" : "Bd.Card2");
            pill.BorderBrush = ThemeManager.Brush(speak ? ThemeManager.Current.Good : ThemeManager.Current.Border);
            return pill;
        }

        private void RenderGroups(ArrayList groups)
        {
            StringBuilder sigB = new StringBuilder();
            for (int i = 0; i < groups.Count; i++)
            {
                Dictionary<string, object> g = groups[i] as Dictionary<string, object>;
                if (g != null)
                {
                    string gid0 = BackendClient.GetStr(g, "groupId", "");
                    string gnm0 = BackendClient.GetStr(g, "groupName", gid0);
                    if (!string.IsNullOrEmpty(gid0) && !string.IsNullOrEmpty(gnm0)) _knownGroupNames[gid0] = gnm0;
                    sigB.Append(gid0).Append(':').Append(BackendClient.GetInt(g, "memberCount", 0)).Append(',');
                }
            }
            RenderAllGroupSpeakPanels();
            sigB.Append('|').Append(string.Join(",", _allowGroups.ToArray()))
                .Append('|').Append(_speakGroupsConfigured ? "1:" : "0:").Append(string.Join(",", EffectiveSpeakGroupsList().ToArray()))
                .Append('|').Append(ThemeManager.SkinId);
            string sig = sigB.ToString();
            if (sig == _lastGroupsSig) return;
            _lastGroupsSig = sig;

            _groupsPanel.Children.Clear();
            if (groups.Count == 0)
            {
                _groupsPanel.Children.Add(Ui.Muted("扫码上线后自动拉取已加入 QQ 群列表，可一键加入白名单并勾选发言群。"));
                return;
            }
            for (int i = 0; i < groups.Count; i++)
            {
                Dictionary<string, object> g = groups[i] as Dictionary<string, object>;
                if (g == null) continue;
                string gid = BackendClient.GetStr(g, "groupId", "");
                string gname = BackendClient.GetStr(g, "groupName", gid);
                bool on = _allowGroups.Contains(gid);
                bool speak = on && IsGroupSpeakChecked(gid);
                DockPanel row = new DockPanel();
                StackPanel rightControls = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                string capturedGid = gid;
                if (on)
                {
                    CheckBox speakChk = new CheckBox
                    {
                        IsChecked = speak,
                        Content = speak ? "允许说话" : "仅旁听(禁言)",
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(6, 0, 8, 0),
                        Foreground = ThemeManager.Brush(speak ? ThemeManager.Current.Good : ThemeManager.Current.Warn)
                    };
                    speakChk.Click += async delegate { await SetGroupSpeakAsync(capturedGid, speakChk.IsChecked == true); };
                    rightControls.Children.Add(speakChk);
                }
                Button toggle = Ui.SmallBtn(on ? "移出白名单" : "+ 加入白名单", on ? null : "primary");
                toggle.Margin = new Thickness(4, 0, 0, 0);
                toggle.Click += async delegate { await ToggleGroupWhitelistAsync(capturedGid); };
                rightControls.Children.Add(toggle);
                DockPanel.SetDock(rightControls, Dock.Right);
                row.Children.Add(rightControls);

                StackPanel info = new StackPanel { Orientation = Orientation.Horizontal };
                info.Children.Add(Ui.Avatar(gname, BandColors.ForKey(gid), 32));
                StackPanel txt = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                TextBlock nm = Ui.Text(gname, 12.5, FontWeights.Black, "Bd.Text");
                nm.TextWrapping = TextWrapping.NoWrap;
                nm.TextTrimming = TextTrimming.CharacterEllipsis;
                txt.Children.Add(nm);
                string subStatus = on ? (speak ? " · ✓ 白名单+允许说话" : " · 🔇 白名单旁听(未勾选说话)") : "";
                txt.Children.Add(Ui.Muted(gid + " · " + BackendClient.GetInt(g, "memberCount", 0) + " 人" + subStatus));
                info.Children.Add(txt);
                row.Children.Add(info);
                Border well = Ui.Well(row);
                if (on)
                {
                    well.BorderBrush = ThemeManager.Brush(ThemeManager.WithAlpha(speak ? ThemeManager.Current.Good : ThemeManager.Current.Warn, 175));
                }
                _groupsPanel.Children.Add(well);
            }
        }

        private async Task SetGroupSpeakAsync(string gid, bool canSpeak)
        {
            if (!_allowGroups.Contains(gid)) return;
            List<string> nextSpeak = EffectiveSpeakGroupsList();
            if (canSpeak) { if (!nextSpeak.Contains(gid)) nextSpeak.Add(gid); }
            else { nextSpeak.Remove(gid); }
            await SaveGroupSpeakSelectionAsync(_allowGroups, nextSpeak,
                canSpeak ? ("✅ 已勾选群 " + gid + "：允许在群里说话") : ("🔇 已取消勾选群 " + gid + "：保留白名单旁听，不在群里说话"));
        }

        private async Task SetAllWhitelistedSpeakAsync(bool canSpeak)
        {
            if (_allowGroups.Count == 0) { ShowToast("当前白名单还没有群聊 ♪"); return; }
            List<string> nextSpeak = canSpeak ? new List<string>(_allowGroups) : new List<string>();
            await SaveGroupSpeakSelectionAsync(_allowGroups, nextSpeak,
                canSpeak ? "✅ 已勾选全部白名单群允许说话" : "🔇 已将全部白名单群设为仅旁听（禁言）");
        }

        private async Task SaveGroupSpeakSelectionAsync(List<string> nextGroups, List<string> nextSpeak, string toastMsg)
        {
            try
            {
                Dictionary<string, object> allow = new Dictionary<string, object>();
                allow["groups"] = nextGroups.ToArray();
                allow["speakGroups"] = nextSpeak.ToArray();
                Dictionary<string, object> patch = new Dictionary<string, object>();
                patch["allow"] = allow;
                Dictionary<string, object> res = await _client.RequestJsonAsync(_client.GatewayBase, "/api/config", "POST", patch, 6000);
                if (BackendClient.GetBool(res, "ok", false))
                {
                    _allowGroups.Clear();
                    _allowGroups.AddRange(nextGroups);
                    _speakGroups.Clear();
                    _speakGroups.AddRange(nextSpeak);
                    _speakGroupsConfigured = true;
                    _lastGroupsSig = "";
                    RenderAllGroupSpeakPanels();
                    ShowToast(toastMsg);
                    await LoadConfigAsync();
                    await RefreshNtqqAsync();
                    await RefreshLiveStatusAsync(false);
                }
                else
                {
                    ShowToast("群发言设置保存失败: " + BackendClient.GetStr(res, "error", ""));
                }
            }
            catch (Exception ex)
            {
                ShowToast("群发言设置保存失败: " + ex.Message);
            }
        }

        private async Task ToggleGroupWhitelistAsync(string gid)
        {
            List<string> nextGroups = new List<string>(_allowGroups);
            List<string> nextSpeak = EffectiveSpeakGroupsList();
            bool adding = !nextGroups.Contains(gid);
            if (adding)
            {
                nextGroups.Add(gid);
                // Per user requirement: even if a group is added to whitelist, it must be explicitly checked to speak!
                nextSpeak.Remove(gid);
            }
            else
            {
                nextGroups.Remove(gid);
                nextSpeak.Remove(gid);
            }
            await SaveGroupSpeakSelectionAsync(
                nextGroups,
                nextSpeak,
                adding
                    ? ("已加入白名单: " + gid + "（默认仅旁听，勾选「允许说话」后才会在群里发言）")
                    : ("已移出群白名单: " + gid)
            );
        }

        private async Task QuickLoginAsync(string uin)
        {
            ShowToast("正在快速登录 " + uin);
            try
            {
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["uin"] = uin;
                Dictionary<string, object> snap = await _client.RequestJsonAsync(_client.NtqqBase, "/api/ntqq/quick-login", "POST", body, 10000);
                UpdateNtqqUi(snap);
            }
            catch (Exception ex)
            {
                ShowToast("快速登录失败: " + ex.Message);
            }
        }

        private async Task RequestQrCodeAsync()
        {
            ShowToast("正在向无头 QQ 内核请求登录二维码...");
            try
            {
                Dictionary<string, object> snap = await _client.RequestJsonAsync(_client.NtqqBase, "/api/ntqq/qrcode", "POST", new Dictionary<string, object>(), 10000);
                UpdateNtqqUi(snap);
                if (!BackendClient.GetBool(snap, "ok", true)) ShowToast(BackendClient.GetStr(snap, "error", "无法获取二维码"));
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

        private static BitmapImage LoadRemoteImage(string url, int decodeWidth)
        {
            try
            {
                BitmapImage img = new BitmapImage();
                img.BeginInit();
                img.UriSource = new Uri(url, UriKind.Absolute);
                img.DecodePixelWidth = decodeWidth;
                img.CacheOption = BitmapCacheOption.OnLoad;
                img.EndInit();
                return img;
            }
            catch
            {
                return null;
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
    }
}
