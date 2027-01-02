// Settings tab: whitelist / owner / names, social sliders, model presets, reverse-WS transport,
// tool sandbox & Windows Computer Use toggles with live CUA health chips. C# 5 only.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace AntigravityQQStudio
{
    public sealed partial class MainWindow
    {
        private static readonly string[] TransportValues = new string[] { "reverse-ws", "auto", "forward-ws", "both" };
        private static readonly string[] ChatModels = new string[] { "gemini-helium-low", "gemini-helium-medium", "gemini-helium-high", "gemini-helium-xhigh", "gemini-4-carbon-high", "gemini-4-neon-high", "flash" };
        private static readonly string[] ConsModels = new string[] { "gemini-helium-medium", "gemini-helium-high", "gemini-helium-low", "flash_lite" };
        private static readonly string[] TtsTriggerValues = new string[] { "on-demand", "auto" };
        private static readonly string[] TtsProviderValues = new string[] { "edge-neural", "gpt-sovits", "windows-sapi" };
        private static readonly string[] TtsEdgeVoiceIds = new string[] { "zh-CN-XiaoyiNeural", "zh-CN-XiaoxiaoNeural", "zh-CN-XiaoshuangNeural", "ja-JP-NanamiNeural" };
        private static readonly string[] TtsLangValues = new string[] { "zh", "ja", "auto" };
        private static readonly string[] StickerSendModeValues = new string[] { "mixed", "pure_only", "with_text" };
        private static readonly string[] TaskAccessValues = new string[] { "owner", "allowlist", "off" };

        private TextBox _cfgOwnerBox, _cfgGroupsBox, _cfgPrivateBox, _cfgDenyUsersBox, _cfgBotNamesBox;
        private ComboBox _cfgModelBox, _cfgConsModelBox, _cfgTransportCombo;
        private TextBox _cfgRevPortBox, _cfgRevPathBox, _cfgMaxEpTurnsBox, _cfgMaxWakesHrBox, _cfgMaxSendsMinBox;
        private Slider _cfgActiveProb, _cfgAmbientProb;
        private TextBlock _cfgActiveProbLbl, _cfgAmbientProbLbl;
        private CheckBox _cfgPersonaDrivenChk, _cfgProactiveChk, _cfgWebSearchChk, _cfgBrowserChk, _cfgCuaChk, _cfgCuaGroupChk, _cfgKeepAwakeChk, _cfgArchiveEpChk;
        private CheckBox _cfgTtsEnabledChk, _cfgTtsFallbackChk;
        private ComboBox _cfgTtsTriggerCombo, _cfgTtsProviderCombo, _cfgTtsEdgeVoiceCombo, _cfgSovitsLangCombo;
        private TextBox _cfgTtsRateBox, _cfgTtsPitchBox, _cfgSovitsUrlBox, _cfgSovitsRefBox, _cfgSovitsPromptBox, _ttsPreviewBox;
        private StackPanel _boxTtsEdge, _boxTtsSovits;
        private TextBlock _ttsPreviewStatus;
        private MediaPlayer _ttsMediaPlayer;
        private CheckBox _cfgStkEnabledChk, _cfgStkAllowFacesChk, _cfgStkAutoCollectChk;
        private Slider _cfgStkProb, _cfgStkCooldown;
        private TextBlock _cfgStkProbLbl, _cfgStkCooldownLbl, _stkStatsLbl, _stkStatusText;
        private ComboBox _cfgStkSendModeCombo;
        private TextBox _cfgStkMaxLibBox, _stkImportPathBox, _stkSearchBox;
        private WrapPanel _stkGalleryWrap;
        private WrapPanel _cuaChips;
        private TextBlock _cuaHint;
        private StackPanel _settingsSpeakPanel;
        private ComboBox _cfgTaskAccessCombo;
        private TextBox _cfgTaskLimitBox;
        private TextBlock _lblTaskUsage, _lblLastTask, _lblReviewHeading;
        private StackPanel _taskReviewsPanel;
        private int _lastKnownTaskPending = -1;
        private readonly List<string> _draftSpeakGroups = new List<string>();
        private readonly Dictionary<string, Button> _skinSwatchBtns = new Dictionary<string, Button>();

        private UIElement BuildSettingsTab()
        {
            Color band = BandColors.ForTab("settings");
            StackPanel page = new StackPanel();
            page.Children.Add(DualPageTitle("常用设置（皮肤、管理员、群名单与说话频率）", "QQ 与系统配置", "MIXING CONSOLE", band, "settings"));

            // ----- Visual 1-Click Architectural Skin Switcher Card -----
            UniformGridCompat skinWrap = new UniformGridCompat(3);
            _skinSwatchBtns.Clear();
            for (int si = 0; si < ThemeManager.Skins.Length; si++)
            {
                SkinSpec sp = ThemeManager.Skins[si];
                StackPanel cardCol = new StackPanel();
                StackPanel topRow = new StackPanel { Orientation = Orientation.Horizontal };
                Border dot = new Border
                {
                    Width = 10,
                    Height = 10,
                    CornerRadius = new CornerRadius(Ui.CurrentKind == SkinStyleKind.ModernGlass || Ui.CurrentKind == SkinStyleKind.AnimeDiary ? 5 : 0),
                    Background = ThemeManager.Brush(sp.Swatch),
                    Margin = new Thickness(0, 0, 7, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                topRow.Children.Add(dot);
                topRow.Children.Add(Ui.Text(sp.FullName, 12.5, FontWeights.Bold, "Bd.Text"));
                cardCol.Children.Add(topRow);
                TextBlock desc = Ui.Muted(sp.StyleSummary);
                desc.FontSize = 11;
                desc.Margin = new Thickness(17, 3, 0, 0);
                cardCol.Children.Add(desc);

                Button sb = Ui.Btn("", null);
                sb.HorizontalContentAlignment = HorizontalAlignment.Left;
                sb.Content = cardCol;
                sb.Padding = new Thickness(12, 8, 12, 8);
                sb.Margin = new Thickness(0, 0, 8, 8);
                string capId = sp.Id;
                sb.Click += delegate { ApplySkinChoice(capId); };
                _skinSwatchBtns[sp.Id] = sb;
                skinWrap.AddChild(sb);
            }
            RefreshSkinSwatchesVisual();
            page.Children.Add(DualCard(
                "🎨 界面主题与看板挂件切换（纯净无小人 / 软萌团子喵 / 赛博战术雷达 / 千早爱音像素舞台）",
                "🎨 界面主题与专属看板引擎 (布局材质、标题品牌、像素舞台与左下角看板挂件整套联动切换)",
                BandColors.Mujica, skinWrap, null));

            // ----- Standalone Verified Tasks & Local Forwarding Approval Center -----
            StackPanel taskBody = new StackPanel();
            _cfgTaskAccessCombo = Ui.Combo(0, false, new string[]
            {
                "仅主人（安全默认 · 仅 ownerQQ 可触发独立任务）",
                "所有白名单群成员和好友（含群内每位成员）",
                "关闭独立任务"
            });
            _cfgTaskAccessCombo.SelectedIndex = 0;
            _cfgTaskLimitBox = Ui.Input("24", 0);
            taskBody.Children.Add(Ui.Columns(
                Ui.Field("谁可以发起独立任务", _cfgTaskAccessCombo),
                Ui.Field("每小时新建对话上限 (1~120)", _cfgTaskLimitBox),
                1.4, 1));

            TextBlock taskHint = Ui.Muted("普通聊天沿用主模型；检索和分析自动分流 Neon / Carbon 的 Low·Medium；简单计数直接查本机 SQLite 归档。群内操作电脑须本人 @ 机器人并点名应用，任务只执行已绑定动作，不开放全部桌面工具。");
            taskHint.LineHeight = 19;
            taskHint.Margin = new Thickness(0, 2, 0, 6);
            taskBody.Children.Add(taskHint);

            _lblLastTask = Ui.Text("还没有执行独立任务", 12, FontWeights.SemiBold, "Bd.Primary");
            _lblLastTask.Margin = new Thickness(0, 0, 0, 10);
            taskBody.Children.Add(_lblLastTask);

            DockPanel revHdr = new DockPanel { Margin = new Thickness(0, 2, 0, 6) };
            Button btnRefreshRev = Ui.SmallBtn("刷新待确认", null);
            btnRefreshRev.Margin = new Thickness(0);
            btnRefreshRev.Click += async delegate { await LoadTaskReviewsAsync(); };
            DockPanel.SetDock(btnRefreshRev, Dock.Right);
            revHdr.Children.Add(btnRefreshRev);
            _lblReviewHeading = Ui.Text("需主人确认 · 0", 12.5, FontWeights.Black, "Bd.Text");
            _lblReviewHeading.VerticalAlignment = VerticalAlignment.Center;
            revHdr.Children.Add(_lblReviewHeading);
            taskBody.Children.Add(revHdr);

            TextBlock revRule = Ui.Muted("只有明确号码和原文的白名单请求可以确认代发，例如「发给 QQ 号码：原文」。付款、删改、系统设置由你亲自接手，10 分钟后自动过期。");
            revRule.LineHeight = 18;
            revRule.Margin = new Thickness(0, 0, 0, 8);
            taskBody.Children.Add(revRule);

            _taskReviewsPanel = new StackPanel();
            _taskReviewsPanel.Children.Add(Ui.Muted("暂无需要处理的请求"));
            Border revWell = Ui.Well(_taskReviewsPanel);
            revWell.Margin = new Thickness(0);
            taskBody.Children.Add(revWell);

            _lblTaskUsage = Ui.Muted("近一小时 0 / 24 · 运行中 0");
            page.Children.Add(DualCard(
                "独立任务与需主人确认代发（检索/分析自动分流 · 跨人传话须主人本机确认）",
                "独立核实任务分流 (TaskRunner · Neon/Carbon) & 本机主人确认代发中心",
                BandColors.Morfonica, taskBody, _lblTaskUsage));

            // ----- Engine & CUA health (Pro Only) -----
            StackPanel engL = new StackPanel();
            WrapPanel tr = Ui.Row();
            _cfgTransportCombo = Ui.Combo(320, false, new string[]
            {
                "reverse-ws（推荐 · 内置自研无头 NTQQ 引擎）",
                "auto（默认 · 自动启用自研反向 WS 直连）",
                "forward-ws（外部正向 WS+HTTP 兼容模式）",
                "both（同时启用）"
            });
            _cfgTransportCombo.SelectedIndex = 0;
            tr.Children.Add(Ui.Field("自研反向 WS 传输模式", _cfgTransportCombo));
            _cfgRevPortBox = Ui.Input("", 110);
            tr.Children.Add(Ui.Field("反向 WS 端口", _cfgRevPortBox));
            engL.Children.Add(tr);
            _cfgRevPathBox = Ui.Input("/onebot/v11/ws", 0);
            engL.Children.Add(Ui.Field("反向 WS 路径", _cfgRevPathBox));
            WrapPanel engBtns = Ui.Row();
            Button goLogin = Ui.SmallBtn("前往「QQ 扫码登录」面板", null);
            goLogin.Click += delegate { SwitchTab("qqlogin"); };
            engBtns.Children.Add(goLogin);
            Button restart = Ui.SmallBtn("重启 NTQQ 内核", null);
            restart.Click += async delegate { await PostNtqqActionAsync("/api/ntqq/restart", "正在重启无头 QQ 内核..."); };
            engBtns.Children.Add(restart);
            engL.Children.Add(engBtns);

            StackPanel engR = new StackPanel();
            engR.Children.Add(Ui.Text("桌面操控权限 & 息屏防休眠状态", 12.5, FontWeights.Black, "Bd.Muted"));
            _cuaChips = Ui.Row();
            _cuaChips.Margin = new Thickness(0, 8, 0, 8);
            _cuaChips.Children.Add(Ui.ToneChip("WinCuaHelper: 检测中...", "warn"));
            engR.Children.Add(_cuaChips);
            _cuaHint = Ui.Muted("内置原生 NTQQ 引擎直连本机反向 WS，无需第三方签名服或 Docker。开启防息屏保活后，物理屏幕亮度调至 0 也可保持会话活跃以执行桌面操控。");
            _cuaHint.LineHeight = 19;
            engR.Children.Add(_cuaHint);

            Button reCheck = Ui.SmallBtn("重新自检", null);
            reCheck.Click += async delegate { await RefreshLiveStatusAsync(true); };
            page.Children.Add(ProOnly(Ui.Card("原生 NTQQ 协议引擎 & 桌面操控 (Computer Use) 实时自检", BandColors.Morfonica, Ui.Columns(engL, engR, 1, 1), reCheck)));

            // ----- Whitelist & social -----
            StackPanel wl = new StackPanel();
            _cfgOwnerBox = Ui.Input("", 0);
            _cfgBotNamesBox = Ui.Input("", 0);
            wl.Children.Add(Ui.Columns(
                DualField("主人 / 管理员 QQ 号", "管理员 QQ (ownerQQ)", _cfgOwnerBox),
                DualField("机器人的名字（被叫名字触发回复）", "机器人称呼关键词（逗号分隔）", _cfgBotNamesBox), 1, 1));
            _cfgGroupsBox = Ui.Input("", 0);
            _cfgGroupsBox.TextChanged += delegate { RenderSettingsSpeakGroups(SplitQqIdCsv(_cfgGroupsBox.Text)); };
            wl.Children.Add(DualField("白名单 QQ 群号（多个群用逗号隔开，加进白名单后还需在下方勾选才会说话）", "允许群白名单 allow.groups（英文逗号分隔，留空拒绝所有群）", _cfgGroupsBox));

            StackPanel speakCardInner = new StackPanel();
            DockPanel speakHdrRow = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            StackPanel speakMiniBtns = new StackPanel { Orientation = Orientation.Horizontal };
            Button sAllOn = Ui.SmallBtn("全选", null);
            sAllOn.Padding = new Thickness(7, 2, 7, 2);
            sAllOn.Click += delegate
            {
                string[] ids = SplitQqIdCsv(_cfgGroupsBox.Text);
                _draftSpeakGroups.Clear();
                for (int i = 0; i < ids.Length; i++) if (!_draftSpeakGroups.Contains(ids[i])) _draftSpeakGroups.Add(ids[i]);
                RenderSettingsSpeakGroups(ids);
            };
            speakMiniBtns.Children.Add(sAllOn);
            Button sAllOff = Ui.SmallBtn("全不选", null);
            sAllOff.Padding = new Thickness(7, 2, 7, 2);
            sAllOff.Margin = new Thickness(0);
            sAllOff.Click += delegate
            {
                _draftSpeakGroups.Clear();
                RenderSettingsSpeakGroups(SplitQqIdCsv(_cfgGroupsBox.Text));
            };
            speakMiniBtns.Children.Add(sAllOff);
            DockPanel.SetDock(speakMiniBtns, Dock.Right);
            speakHdrRow.Children.Add(speakMiniBtns);
            TextBlock speakLbl = Ui.Text("白名单群聊发言勾选（勾选后才允许在群里说话，未勾选仅静默旁听）：", 12, FontWeights.Black, "Bd.Primary");
            speakLbl.VerticalAlignment = VerticalAlignment.Center;
            speakHdrRow.Children.Add(speakLbl);
            speakCardInner.Children.Add(speakHdrRow);
            _settingsSpeakPanel = new StackPanel();
            speakCardInner.Children.Add(_settingsSpeakPanel);
            Border speakWell = Ui.Well(speakCardInner);
            speakWell.Margin = new Thickness(0, 0, 12, 10);
            wl.Children.Add(speakWell);
            _cfgPrivateBox = Ui.Input("", 0);
            wl.Children.Add(DualField("允许私聊的好友 QQ 号（留空则只有管理员能私聊）", "允许私聊白名单（英文逗号分隔，留空则仅允许管理员私聊）", _cfgPrivateBox));
            _cfgDenyUsersBox = Ui.Input("", 0);
            wl.Children.Add(DualField("不理睬的群友黑名单（填不想让她搭理的 QQ 号）", "群友黑名单（不回复指定 QQ 号消息，即使群内 @ 也不理会）", _cfgDenyUsersBox));

            _cfgMaxWakesHrBox = Ui.Input("", 0);
            _cfgMaxSendsMinBox = Ui.Input("", 0);
            wl.Children.Add(ProOnly(Ui.Columns(Ui.Field("每小时最大唤醒次数", _cfgMaxWakesHrBox), Ui.Field("每分钟最大发送条数 (防刷屏)", _cfgMaxSendsMinBox), 1, 1)));

            // One-Click Reply Frequency Preset Bar!
            WrapPanel freqBar = Ui.Row();
            TextBlock freqLbl = Ui.Muted("群里说话频率一键预设：");
            freqLbl.VerticalAlignment = VerticalAlignment.Center;
            freqLbl.Margin = new Thickness(0, 0, 8, 0);
            freqBar.Children.Add(freqLbl);
            Button pQuiet = Ui.SmallBtn("安静高冷 (仅被@才回)", null);
            pQuiet.Click += delegate { ApplyTalkPreset("quiet"); };
            freqBar.Children.Add(pQuiet);
            Button pBal = Ui.SmallBtn("自然适中 (推荐)", null);
            pBal.Click += delegate { ApplyTalkPreset("balanced"); };
            freqBar.Children.Add(pBal);
            Button pLive = Ui.SmallBtn("元气话痨 (爱接话)", null);
            pLive.Margin = new Thickness(0);
            pLive.Click += delegate { ApplyTalkPreset("lively"); };
            freqBar.Children.Add(pLive);
            Border freqWell = Ui.Well(freqBar);
            freqWell.Margin = new Thickness(0, 4, 12, 10);
            wl.Children.Add(freqWell);

            wl.Children.Add(Ui.Columns(
                BuildSliderField("大家聊嗨时的接话积极度 (0~1)", out _cfgActiveProb, out _cfgActiveProbLbl),
                BuildSliderField("平时随便插话概率 (0=仅被叫才回)", out _cfgAmbientProb, out _cfgAmbientProbLbl), 1, 1));
            _cfgPersonaDrivenChk = new CheckBox { Content = "按人设性格自动调节群聊活跃度" };
            _cfgProactiveChk = new CheckBox { Content = "群里冷场较久时允许主动找话题" };
            wl.Children.Add(_cfgPersonaDrivenChk);
            wl.Children.Add(_cfgProactiveChk);
            FrameworkElement wlCard = DualCard("基础资料、群白名单与黑名单", "QQ 白名单、称呼与安全限流", BandColors.Popipa, wl, null);

            // ----- Models & tools -----
            StackPanel md = new StackPanel();
            _cfgModelBox = Ui.Combo(0, true, ChatModels);
            md.Children.Add(DualField("回复模型档位（日常推荐默认 gemini-helium-low，回复最快）", "聊天主模型 (推荐 gemini-helium-low：极速回复 · 可手动输入其它模型名)", _cfgModelBox));
            _cfgConsModelBox = Ui.Combo(0, true, ConsModels);
            md.Children.Add(ProOnly(Ui.Field("睡眠记忆整理模型 (推荐 gemini-helium-medium：提炼精准且省配额)", _cfgConsModelBox)));
            _cfgMaxEpTurnsBox = Ui.Input("", 120);
            _cfgMaxEpTurnsBox.HorizontalAlignment = HorizontalAlignment.Left;
            md.Children.Add(ProOnly(Ui.Field("单 Episode 最大复用轮数", _cfgMaxEpTurnsBox)));
            _cfgWebSearchChk = new CheckBox { Content = "允许上网查资料（问新闻、百科、天气时可联网搜索）" };
            _cfgBrowserChk = new CheckBox { Content = "允许打开群友发的网页链接看内容" };
            _cfgKeepAwakeChk = new CheckBox { Content = "挂机防休眠（防止电脑自动睡眠锁屏导致机器人断线）" };
            _cfgArchiveEpChk = new CheckBox { Content = "聊完后自动归档收起后台会话（保持左侧对话列表干净清爽）", IsChecked = true };
            _cfgCuaChk = new CheckBox { Content = "允许 Windows 原生桌面操控 Computer Use (仅限管理员授权)" };
            _cfgCuaGroupChk = new CheckBox { Content = "允许管理员在白名单群聊中 @机器人 触发单回合桌面操控" };
            md.Children.Add(_cfgWebSearchChk);
            md.Children.Add(_cfgBrowserChk);
            md.Children.Add(_cfgKeepAwakeChk);
            md.Children.Add(_cfgArchiveEpChk);
            md.Children.Add(ProOnly(_cfgCuaChk));
            md.Children.Add(ProOnly(_cfgCuaGroupChk));

            TextBlock mmTip = Ui.Muted("提示：机器人已原生支持「看图片/视频听原声/拆合并转发」、「AI 自动偷表情包斗图」、「听语音条/MP3」与「发 QQ 语音条」♪");
            mmTip.Margin = new Thickness(0, 10, 0, 0);
            mmTip.LineHeight = 19;
            md.Children.Add(SimpleOnly(mmTip));
            FrameworkElement mdCard = DualCard("回复速度与实用能力开关", "模型与工具沙箱权限", BandColors.Roselia, md, null);

            page.Children.Add(Ui.Columns(wlCard, mdCard, 1, 1));

            // ----- QQ Native Voice (PTT) & Girl TTS / GPT-SoVITS Card -----
            StackPanel ttsL = new StackPanel();
            _cfgTtsTriggerCombo = Ui.Combo(0, false, new string[]
            {
                "仅按需触发（说「发个语音 / 说句话听听 / 唱一句」才发）",
                "智能混合（被要求必发 + 平时短句也可发语音）"
            });
            _cfgTtsTriggerCombo.SelectedIndex = 0;
            _cfgTtsProviderCombo = Ui.Combo(0, false, new string[]
            {
                "内置微软神经网络少女音（免配置开箱即用）",
                "GPT-SoVITS 本地原声克隆（接入任意角色语音模型）",
                "本地系统离线语音 (Windows SAPI)"
            });
            _cfgTtsProviderCombo.SelectedIndex = 0;
            _cfgTtsProviderCombo.SelectionChanged += delegate { SyncTtsProviderVisibility(); };
            ttsL.Children.Add(Ui.Columns(
                Ui.Field("什么时候发语音条", _cfgTtsTriggerCombo),
                Ui.Field("语音合成引擎", _cfgTtsProviderCombo), 1, 1));

            _boxTtsEdge = new StackPanel();
            _cfgTtsEdgeVoiceCombo = Ui.Combo(0, false, new string[]
            {
                "晓伊 · 元气活泼少女音（推荐 · 高中女生感）",
                "晓晓 · 清亮自然少女音",
                "晓双 · 灵动甜美萌系音",
                "七海 · 日系动漫少女音（适合日语台词）"
            });
            _cfgTtsEdgeVoiceCombo.SelectedIndex = 0;
            _boxTtsEdge.Children.Add(Ui.Field("微软少女音色选择", _cfgTtsEdgeVoiceCombo));
            _cfgTtsRateBox = Ui.Input("+4%", 0);
            _cfgTtsPitchBox = Ui.Input("+5Hz", 0);
            _boxTtsEdge.Children.Add(ProOnly(Ui.Columns(
                Ui.Field("语速微调 (如 +4%)", _cfgTtsRateBox),
                Ui.Field("音调微调 (如 +5Hz)", _cfgTtsPitchBox), 1, 1)));
            ttsL.Children.Add(_boxTtsEdge);

            _boxTtsSovits = new StackPanel { Visibility = Visibility.Collapsed };
            _cfgSovitsUrlBox = Ui.Input("http://127.0.0.1:9880", 0);
            _cfgSovitsLangCombo = Ui.Combo(0, false, new string[] { "中文 (zh)", "日语 (ja)", "自动 (auto)" });
            _cfgSovitsLangCombo.SelectedIndex = 0;
            _boxTtsSovits.Children.Add(Ui.Columns(
                Ui.Field("GPT-SoVITS 服务地址", _cfgSovitsUrlBox),
                Ui.Field("合成语种", _cfgSovitsLangCombo), 2, 1));
            _cfgSovitsRefBox = Ui.Input("", 0);
            _boxTtsSovits.Children.Add(Ui.Field("参考音频路径 (.wav，可选，填角色 3~10 秒干声路径即可克隆)", _cfgSovitsRefBox));
            _cfgSovitsPromptBox = Ui.Input("", 0);
            _boxTtsSovits.Children.Add(Ui.Field("参考音频对应台词 (可选)", _cfgSovitsPromptBox));
            _cfgTtsFallbackChk = new CheckBox { Content = "GPT-SoVITS 未启动时自动回退微软少女音（防止发不出消息）", IsChecked = true };
            _boxTtsSovits.Children.Add(ProOnly(_cfgTtsFallbackChk));
            ttsL.Children.Add(_boxTtsSovits);

            StackPanel ttsR = new StackPanel();
            string defaultTtsSample = Ui.CurrentKind == SkinStyleKind.PixelStage
                ? "你好呀！我是千早爱音，今天也要一起开心聊天哦！"
                : "你好呀！今天也要一起开心聊天哦！";
            _ttsPreviewBox = Ui.Input(defaultTtsSample, 0);
            ttsR.Children.Add(Ui.Field("快速试听 & 一键发测试语音条", _ttsPreviewBox));
            WrapPanel ttsBtns = Ui.Row();
            Button btnListen = Ui.Btn("▶ 本机试听音色", "primary");
            btnListen.Click += async delegate { await TestTtsPreviewAsync(false); };
            ttsBtns.Children.Add(btnListen);
            Button btnSendOwner = Ui.Btn("★ 发测试语音到管理员 QQ", null);
            btnSendOwner.Click += async delegate { await TestTtsPreviewAsync(true); };
            ttsBtns.Children.Add(btnSendOwner);
            ttsR.Children.Add(ttsBtns);
            _ttsPreviewStatus = Ui.Muted("提示：在群里或私聊对她说「发个语音」「说句话听听」「唱一句」，她就会用带动态声波的原生 QQ 语音条回复你 ♪");
            _ttsPreviewStatus.Margin = new Thickness(0, 10, 0, 0);
            _ttsPreviewStatus.LineHeight = 19;
            ttsR.Children.Add(_ttsPreviewStatus);

            _cfgTtsEnabledChk = new CheckBox { Content = "启用发送 QQ 语音条", IsChecked = true, Margin = new Thickness(0) };
            page.Children.Add(DualCard(
                "QQ 语音条发送与少女音色（对她说「发个语音 / 说句话听听」即可触发）",
                "TTS 原生 QQ 语音条引擎 (微软神经网络少女音 + GPT-SoVITS 本地原声克隆)",
                BandColors.Pasupare, Ui.Columns(ttsL, ttsR, 1.15, 1), _cfgTtsEnabledChk));

            // ----- QQ Native Animated Stickers, System Yellow Faces, AI Auto-Steal & Visual Gallery Card -----
            StackPanel stkL = new StackPanel();
            _cfgStkAllowFacesChk = new CheckBox
            {
                Content = "允许发送 QQ 自带表情（系统小黄豆，如斜眼笑 / 汪汪；关闭后绝不发小黄豆）",
                IsChecked = true,
                Margin = new Thickness(0, 0, 0, 6)
            };
            stkL.Children.Add(_cfgStkAllowFacesChk);
            _cfgStkAutoCollectChk = new CheckBox
            {
                Content = "启用 AI 自动审图偷表情包（自动过滤涉黄/引战/二维码/真人隐私照与长截图）",
                IsChecked = true,
                Margin = new Thickness(0, 0, 0, 8)
            };
            stkL.Children.Add(_cfgStkAutoCollectChk);
            stkL.Children.Add(Ui.Columns(
                BuildSliderField("平时发表情包积极度概率 (0~1)", out _cfgStkProb, out _cfgStkProbLbl),
                BuildIntSliderField("斗图冷却秒数 (0~300s 防刷屏)", 0, 300, 5, "s", out _cfgStkCooldown, out _cfgStkCooldownLbl),
                1, 1));

            _cfgStkSendModeCombo = Ui.Combo(0, false, new string[]
            {
                "图文混发 + 偶尔单甩纯表情包（推荐 · 最像真人）",
                "仅单甩纯表情包（不挂在文字后面，斗图感最强）",
                "仅配在文字回复后面（不单独只发一张图）"
            });
            _cfgStkSendModeCombo.SelectedIndex = 0;
            _cfgStkMaxLibBox = Ui.Input("200", 0);
            stkL.Children.Add(Ui.Columns(
                Ui.Field("纯图 / 图文混发风格", _cfgStkSendModeCombo),
                ProOnly(Ui.Field("图库最大容量", _cfgStkMaxLibBox)),
                2, 1));

            DockPanel stkImpRow = new DockPanel { Margin = new Thickness(0, 2, 12, 6) };
            StackPanel stkImpBtns = new StackPanel { Orientation = Orientation.Horizontal };
            Button btnPickFiles = Ui.SmallBtn("+ 选择图片导入...", null);
            btnPickFiles.Click += async delegate { await PickAndImportStickerFilesAsync(); };
            stkImpBtns.Children.Add(btnPickFiles);
            Button btnImpPath = Ui.SmallBtn("导入路径", null);
            btnImpPath.Margin = new Thickness(0);
            btnImpPath.Click += async delegate { await ImportStickerDirectoryPathAsync(); };
            stkImpBtns.Children.Add(btnImpPath);
            DockPanel.SetDock(stkImpBtns, Dock.Right);
            stkImpRow.Children.Add(stkImpBtns);
            _stkImportPathBox = Ui.Input("", 0);
            _stkImportPathBox.Margin = new Thickness(0, 0, 8, 0);
            stkImpRow.Children.Add(_stkImportPathBox);
            stkL.Children.Add(Ui.Field("手动导入本地表情包图片或文件夹（可选）", stkImpRow));

            _stkStatusText = Ui.Muted("提示：开启 AI 自动偷图后，群里或私聊好玩的动画表情会在空闲时自动识图打标签入库；点右侧表情卡片上的「删」会同时拉黑该图，永远不会再重复偷进来。");
            _stkStatusText.LineHeight = 19;
            _stkStatusText.Margin = new Thickness(0, 4, 12, 0);
            stkL.Children.Add(_stkStatusText);

            StackPanel stkR = new StackPanel();
            DockPanel stkTopBar = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            WrapPanel stkActBtns = Ui.Row();
            Button btnStkTest = Ui.SmallBtn("★ 发测试表情包到管理员 QQ", "primary");
            btnStkTest.Click += async delegate { await TestStickerSendAsync(""); };
            stkActBtns.Children.Add(btnStkTest);
            Button btnStkRefresh = Ui.SmallBtn("刷新 / 立即审图", null);
            btnStkRefresh.Margin = new Thickness(0);
            btnStkRefresh.Click += async delegate { await AuditAndReloadStickersAsync(); };
            stkActBtns.Children.Add(btnStkRefresh);
            DockPanel.SetDock(stkActBtns, Dock.Right);
            stkTopBar.Children.Add(stkActBtns);
            _stkStatsLbl = Ui.Text("已入库 0 张 · 待审 0 张", 12, FontWeights.Black, "Bd.Primary");
            _stkStatsLbl.VerticalAlignment = VerticalAlignment.Center;
            stkTopBar.Children.Add(_stkStatsLbl);
            stkR.Children.Add(stkTopBar);

            DockPanel stkFilterRow = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            Button btnStkFilter = Ui.SmallBtn("筛选", null);
            btnStkFilter.Margin = new Thickness(6, 0, 0, 0);
            btnStkFilter.Click += async delegate { await LoadStickerGalleryAsync(); };
            DockPanel.SetDock(btnStkFilter, Dock.Right);
            stkFilterRow.Children.Add(btnStkFilter);
            _stkSearchBox = Ui.Input("", 0);
            _stkSearchBox.KeyDown += async delegate(object sender, KeyEventArgs ke)
            {
                if (ke.Key == Key.Enter) await LoadStickerGalleryAsync();
            };
            stkFilterRow.Children.Add(_stkSearchBox);
            stkR.Children.Add(Ui.Field("按情绪标签或画面关键词筛选（如：得意、急了、问号）", stkFilterRow));

            _stkGalleryWrap = new WrapPanel();
            ScrollViewer stkScroll = new ScrollViewer
            {
                Content = _stkGalleryWrap,
                MaxHeight = 270,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };
            Border stkWell = Ui.Well(stkScroll);
            stkWell.Margin = new Thickness(0);
            stkR.Children.Add(stkWell);

            _cfgStkEnabledChk = new CheckBox { Content = "启用表情包收发与斗图", IsChecked = true, Margin = new Thickness(0) };
            page.Children.Add(DualCard(
                "表情包斗图与 AI 自动偷图（自动把好玩的群友表情包审图入库，随时预览删改）",
                "原生 QQ 动画表情收发引擎 (AI 视觉安全审图偷图 + MD5 零 Token 语义缓存 + 概率/冷却/混发控制)",
                BandColors.Hhw, Ui.Columns(stkL, stkR, 1.05, 1.15), _cfgStkEnabledChk));

            WrapPanel saveRow = Ui.Row();
            saveRow.Margin = new Thickness(0, 0, 0, 20);
            Button save = Ui.Btn("★ 保存设置并立即生效", "primary");
            save.Click += async delegate { await SaveSettingsAsync(); };
            saveRow.Children.Add(save);
            TextBlock note = Ui.Muted("点击保存后无需重启，立即生效 ★");
            RegisterDualText(note, "点击保存后无需重启，立即生效 ★", "白名单、管理员 QQ、模型、称呼、限流与防息屏保活立即热生效；修改反向 WS 端口或路径后需重启网关与 NTQQ 内核。");
            note.VerticalAlignment = VerticalAlignment.Center;
            saveRow.Children.Add(note);
            page.Children.Add(saveRow);
            return Ui.Scroll(page);
        }

        private void ApplyTalkPreset(string kind)
        {
            if (kind == "quiet")
            {
                _cfgPersonaDrivenChk.IsChecked = false;
                _cfgProactiveChk.IsChecked = false;
                _cfgActiveProb.Value = 0.35;
                _cfgAmbientProb.Value = 0.0;
                _cfgMaxWakesHrBox.Text = "80";
                _cfgMaxSendsMinBox.Text = "10";
                ShowToast("已选「安静高冷」预设（点下方保存设置生效）");
            }
            else if (kind == "lively")
            {
                _cfgPersonaDrivenChk.IsChecked = false;
                _cfgProactiveChk.IsChecked = true;
                _cfgActiveProb.Value = 0.95;
                _cfgAmbientProb.Value = 0.60;
                _cfgMaxWakesHrBox.Text = "180";
                _cfgMaxSendsMinBox.Text = "16";
                ShowToast("已选「元气话痨」预设（点下方保存设置生效）");
            }
            else
            {
                _cfgPersonaDrivenChk.IsChecked = true;
                _cfgProactiveChk.IsChecked = false;
                _cfgActiveProb.Value = 0.80;
                _cfgAmbientProb.Value = 0.25;
                _cfgMaxWakesHrBox.Text = "120";
                _cfgMaxSendsMinBox.Text = "12";
                ShowToast("已选「自然适中」推荐预设（点下方保存设置生效）");
            }
        }

        private FrameworkElement BuildSliderField(string label, out Slider slider, out TextBlock valueLbl)
        {
            DockPanel row = new DockPanel();
            TextBlock v = Ui.Text("0.00", 12.5, FontWeights.Black, "Bd.Primary");
            v.TextWrapping = TextWrapping.NoWrap;
            Border vb = new Border { CornerRadius = new CornerRadius(ThemeManager.Current.InputRadius), BorderThickness = new Thickness(1), Padding = new Thickness(8, 2, 8, 2), Margin = new Thickness(10, 0, 0, 0), Child = v, VerticalAlignment = VerticalAlignment.Center };
            vb.SetResourceReference(Border.BackgroundProperty, "Bd.BarTrack");
            vb.SetResourceReference(Border.BorderBrushProperty, "Bd.CardEdge");
            DockPanel.SetDock(vb, Dock.Right);
            row.Children.Add(vb);
            Slider s = new Slider { Minimum = 0, Maximum = 1, SmallChange = 0.05, LargeChange = 0.1, TickFrequency = 0.05, IsSnapToTickEnabled = true };
            TextBlock capturedV = v;
            s.ValueChanged += delegate { capturedV.Text = s.Value.ToString("0.00", CultureInfo.InvariantCulture); };
            row.Children.Add(s);
            slider = s;
            valueLbl = v;
            return Ui.Field(label, row);
        }

        private FrameworkElement BuildIntSliderField(string label, double min, double max, double step, string unitSuffix, out Slider slider, out TextBlock valueLbl)
        {
            DockPanel row = new DockPanel();
            TextBlock v = Ui.Text("0" + unitSuffix, 12.5, FontWeights.Black, "Bd.Primary");
            v.TextWrapping = TextWrapping.NoWrap;
            Border vb = new Border { CornerRadius = new CornerRadius(ThemeManager.Current.InputRadius), BorderThickness = new Thickness(1), Padding = new Thickness(8, 2, 8, 2), Margin = new Thickness(10, 0, 0, 0), Child = v, VerticalAlignment = VerticalAlignment.Center };
            vb.SetResourceReference(Border.BackgroundProperty, "Bd.BarTrack");
            vb.SetResourceReference(Border.BorderBrushProperty, "Bd.CardEdge");
            DockPanel.SetDock(vb, Dock.Right);
            row.Children.Add(vb);
            Slider s = new Slider { Minimum = min, Maximum = max, SmallChange = step, LargeChange = step * 3, TickFrequency = step, IsSnapToTickEnabled = true };
            TextBlock capturedV = v;
            string capUnit = unitSuffix ?? "";
            s.ValueChanged += delegate { capturedV.Text = Math.Round(s.Value).ToString(CultureInfo.InvariantCulture) + capUnit; };
            row.Children.Add(s);
            slider = s;
            valueLbl = v;
            return Ui.Field(label, row);
        }

        private void RenderCuaChips(bool helperOk, bool locked, bool awakeActive, int pid)
        {
            if (_cuaChips == null) return;
            _cuaChips.Children.Clear();
            _cuaChips.Children.Add(Ui.ToneChip("WinCuaHelper: " + (helperOk ? "已就绪 (UIAutomation)" : "未编译 (运行 build-win.ps1)"), helperOk ? "good" : "warn"));
            _cuaChips.Children.Add(Ui.ToneChip("锁屏状态: " + (locked ? "已锁屏 (CUA 不可用)" : "桌面已解锁"), locked ? "bad" : "good"));
            _cuaChips.Children.Add(Ui.ToneChip("防息屏保活: " + (awakeActive ? ("运行中" + (pid > 0 ? " PID " + pid : "")) : (_isKeepAwakeEnabled ? "待启动" : "未启用")), awakeActive ? "good" : (_isKeepAwakeEnabled ? "warn" : "muted")));
            _cuaChips.Children.Add(Ui.ToneChip("桌面操控: " + (_isCuaEnabled ? "已开启" : "已关闭"), _isCuaEnabled ? "info" : "muted"));
        }

        private static void SelectComboValue(ComboBox cb, string value)
        {
            if (cb == null) return;
            if (cb.IsEditable)
            {
                cb.Text = value ?? "";
                return;
            }
            for (int i = 0; i < cb.Items.Count; i++)
            {
                if (cb.Items[i] != null && cb.Items[i].ToString() == value) { cb.SelectedIndex = i; return; }
            }
        }

        private async Task LoadConfigAsync()
        {
            try
            {
                Dictionary<string, object> res = await _client.RequestJsonAsync(_client.GatewayBase, "/api/config", "GET", null, 5000);
                Dictionary<string, object> cfg = BackendClient.GetObj(res, "config");
                if (cfg == null) return;

                Dictionary<string, object> allow = BackendClient.GetObj(cfg, "allow");
                Dictionary<string, object> deny = BackendClient.GetObj(cfg, "deny");
                ArrayList grps = BackendClient.GetList(allow, "groups");
                _allowGroups.Clear();
                for (int i = 0; i < grps.Count; i++) if (grps[i] != null) _allowGroups.Add(grps[i].ToString());
                object rawSpeakObj = (allow != null && allow.ContainsKey("speakGroups")) ? allow["speakGroups"] : null;
                _speakGroups.Clear();
                if (rawSpeakObj is ArrayList)
                {
                    _speakGroupsConfigured = true;
                    ArrayList spkArr = (ArrayList)rawSpeakObj;
                    for (int i = 0; i < spkArr.Count; i++) if (spkArr[i] != null) _speakGroups.Add(spkArr[i].ToString());
                }
                else
                {
                    _speakGroupsConfigured = false;
                }
                RenderOverviewSpeakGroups();
                RenderLoginWhitelistChecklist();

                bool editing = _tabViews.ContainsKey("settings") && _tabViews["settings"].IsKeyboardFocusWithin;
                if (!editing)
                {
                    _draftSpeakGroups.Clear();
                    _draftSpeakGroups.AddRange(EffectiveSpeakGroupsList());
                    _cfgOwnerBox.Text = BackendClient.GetStr(cfg, "ownerQQ", "");
                    _cfgGroupsBox.Text = JoinList(grps);
                    RenderSettingsSpeakGroups(SplitQqIdCsv(_cfgGroupsBox.Text));
                    _cfgPrivateBox.Text = JoinList(BackendClient.GetList(allow, "private"));
                    _cfgDenyUsersBox.Text = JoinList(BackendClient.GetList(deny, "users"));
                    _cfgBotNamesBox.Text = JoinList(BackendClient.GetList(cfg, "botNames"));

                    Dictionary<string, object> rt = BackendClient.GetObj(cfg, "runtime");
                    SelectComboValue(_cfgModelBox, BackendClient.GetStr(rt, "model", "gemini-helium-low"));
                    SelectComboValue(_cfgConsModelBox, BackendClient.GetStr(rt, "consolidatorModel", "gemini-helium-medium"));
                    _cfgMaxEpTurnsBox.Text = BackendClient.GetInt(rt, "maxEpisodeTurns", 6).ToString(CultureInfo.InvariantCulture);
                    _cfgWebSearchChk.IsChecked = BackendClient.GetBool(rt, "allowWebSearch", true);
                    _cfgBrowserChk.IsChecked = BackendClient.GetBool(rt, "allowBrowser", true);
                    _cfgCuaChk.IsChecked = BackendClient.GetBool(rt, "allowComputerUse", false);
                    _cfgCuaGroupChk.IsChecked = BackendClient.GetBool(rt, "computerUseAllowOwnerGroupAt", true);
                    _cfgKeepAwakeChk.IsChecked = BackendClient.GetBool(rt, "keepDisplayAwake", false);
                    _cfgArchiveEpChk.IsChecked = BackendClient.GetBool(rt, "archiveRetiredEpisodes", true);

                    Dictionary<string, object> rtTasks = BackendClient.GetObj(rt, "tasks");
                    if (_cfgTaskAccessCombo != null)
                    {
                        int taIdx = Array.IndexOf(TaskAccessValues, BackendClient.GetStr(rtTasks, "access", "owner"));
                        _cfgTaskAccessCombo.SelectedIndex = taIdx >= 0 ? taIdx : 0;
                    }
                    if (_cfgTaskLimitBox != null)
                    {
                        _cfgTaskLimitBox.Text = BackendClient.GetInt(rtTasks, "maxPerHour", 24).ToString(CultureInfo.InvariantCulture);
                    }
                    await LoadTaskReviewsAsync();

                    Dictionary<string, object> ob = BackendClient.GetObj(cfg, "onebot");
                    string trn = BackendClient.GetStr(ob, "transport", "reverse-ws");
                    int tIdx = Array.IndexOf(TransportValues, trn);
                    _cfgTransportCombo.SelectedIndex = tIdx >= 0 ? tIdx : 0;
                    Dictionary<string, object> rev = BackendClient.GetObj(ob, "reverseWs");
                    _cfgRevPortBox.Text = BackendClient.GetInt(rev, "port", 3021).ToString(CultureInfo.InvariantCulture);
                    _cfgRevPathBox.Text = BackendClient.GetStr(rev, "path", "/onebot/v11/ws");

                    Dictionary<string, object> social = BackendClient.GetObj(cfg, "social");
                    Dictionary<string, object> rl = BackendClient.GetObj(social, "rateLimit");
                    _cfgPersonaDrivenChk.IsChecked = BackendClient.GetBool(social, "personaDrivenEngagement", true);
                    _cfgProactiveChk.IsChecked = BackendClient.GetBool(social, "proactiveEnabled", false);
                    _cfgActiveProb.Value = BackendClient.GetDouble(social, "activeReplyProbability", 0.85);
                    _cfgAmbientProb.Value = BackendClient.GetDouble(social, "ambientReplyProbability", 0.38);
                    _cfgActiveProbLbl.Text = _cfgActiveProb.Value.ToString("0.00", CultureInfo.InvariantCulture);
                    _cfgAmbientProbLbl.Text = _cfgAmbientProb.Value.ToString("0.00", CultureInfo.InvariantCulture);
                    _cfgMaxWakesHrBox.Text = BackendClient.GetInt(rl, "maxWakesPerHour", 240).ToString(CultureInfo.InvariantCulture);
                    _cfgMaxSendsMinBox.Text = BackendClient.GetInt(rl, "maxSendsPerMinute", 32).ToString(CultureInfo.InvariantCulture);

                    Dictionary<string, object> tts = BackendClient.GetObj(cfg, "tts");
                    Dictionary<string, object> gs = BackendClient.GetObj(tts, "gptSovits");
                    _cfgTtsEnabledChk.IsChecked = BackendClient.GetBool(tts, "enabled", true);
                    int trigIdx = Array.IndexOf(TtsTriggerValues, BackendClient.GetStr(tts, "triggerMode", "on-demand"));
                    _cfgTtsTriggerCombo.SelectedIndex = trigIdx >= 0 ? trigIdx : 0;
                    int provIdx = Array.IndexOf(TtsProviderValues, BackendClient.GetStr(tts, "provider", "edge-neural"));
                    _cfgTtsProviderCombo.SelectedIndex = provIdx >= 0 ? provIdx : 0;
                    int voiceIdx = Array.IndexOf(TtsEdgeVoiceIds, BackendClient.GetStr(tts, "edgeVoice", "zh-CN-XiaoyiNeural"));
                    _cfgTtsEdgeVoiceCombo.SelectedIndex = voiceIdx >= 0 ? voiceIdx : 0;
                    _cfgTtsRateBox.Text = BackendClient.GetStr(tts, "rate", "+4%");
                    _cfgTtsPitchBox.Text = BackendClient.GetStr(tts, "pitch", "+5Hz");
                    _cfgTtsFallbackChk.IsChecked = BackendClient.GetBool(tts, "fallbackToEdge", true);
                    _cfgSovitsUrlBox.Text = BackendClient.GetStr(gs, "endpoint", "http://127.0.0.1:9880");
                    _cfgSovitsRefBox.Text = BackendClient.GetStr(gs, "refAudioPath", "");
                    _cfgSovitsPromptBox.Text = BackendClient.GetStr(gs, "promptText", "");
                    int langIdx = Array.IndexOf(TtsLangValues, BackendClient.GetStr(gs, "textLang", "zh"));
                    _cfgSovitsLangCombo.SelectedIndex = langIdx >= 0 ? langIdx : 0;
                    SyncTtsProviderVisibility();

                    Dictionary<string, object> stk = BackendClient.GetObj(cfg, "stickers");
                    if (_cfgStkEnabledChk != null)
                    {
                        _cfgStkEnabledChk.IsChecked = BackendClient.GetBool(stk, "enabled", true);
                        if (_cfgStkAllowFacesChk != null) _cfgStkAllowFacesChk.IsChecked = BackendClient.GetBool(stk, "allowSystemFaces", true);
                        _cfgStkAutoCollectChk.IsChecked = BackendClient.GetBool(stk, "autoCollect", true);
                        _cfgStkProb.Value = BackendClient.GetDouble(stk, "replyProbability", 0.28);
                        _cfgStkProbLbl.Text = _cfgStkProb.Value.ToString("0.00", CultureInfo.InvariantCulture);
                        _cfgStkCooldown.Value = BackendClient.GetInt(stk, "cooldownSec", 45);
                        _cfgStkCooldownLbl.Text = Math.Round(_cfgStkCooldown.Value).ToString(CultureInfo.InvariantCulture) + "s";
                        int smIdx = Array.IndexOf(StickerSendModeValues, BackendClient.GetStr(stk, "sendMode", "mixed"));
                        _cfgStkSendModeCombo.SelectedIndex = smIdx >= 0 ? smIdx : 0;
                        _cfgStkMaxLibBox.Text = BackendClient.GetInt(stk, "maxLibrarySize", 200).ToString(CultureInfo.InvariantCulture);
                        await LoadStickerGalleryAsync();
                    }
                }

                // Pick a sensible default chat key on first launch.
                if (GetSelectedChatKey() == "group:123456789")
                {
                    string firstValidGroup = "";
                    for (int gi = 0; gi < grps.Count; gi++)
                    {
                        string cand = grps[gi] != null ? grps[gi].ToString().Trim() : "";
                        if (cand.Length >= 5) { firstValidGroup = cand; break; }
                    }
                    if (!string.IsNullOrEmpty(firstValidGroup)) SetSelectedChatKey("group:" + firstValidGroup);
                    else
                    {
                        string ownerVal = BackendClient.GetStr(cfg, "ownerQQ", "").Trim();
                        ArrayList privs = BackendClient.GetList(allow, "private");
                        if (!string.IsNullOrEmpty(ownerVal)) SetSelectedChatKey("private:" + ownerVal);
                        else if (privs.Count > 0) SetSelectedChatKey("private:" + privs[0]);
                    }
                }
            }
            catch { }
        }

        private static string[] SplitQqIdCsv(string raw)
        {
            string[] rawParts = SplitCsv(raw);
            List<string> clean = new List<string>();
            for (int i = 0; i < rawParts.Length; i++)
            {
                string s = rawParts[i] != null ? rawParts[i].Trim() : "";
                if (!string.IsNullOrEmpty(s) && s != "0") clean.Add(s);
            }
            return clean.ToArray();
        }

        private void RefreshSkinSwatchesVisual()
        {
            foreach (KeyValuePair<string, Button> kv in _skinSwatchBtns)
            {
                bool active = kv.Key == ThemeManager.SkinId;
                kv.Value.BorderThickness = new Thickness(2);
                kv.Value.BorderBrush = ThemeManager.Brush(active ? ThemeManager.Current.Primary : ThemeManager.Current.Ink);
                if (active) kv.Value.SetResourceReference(Control.BackgroundProperty, "Bd.Popover");
                else kv.Value.SetResourceReference(Control.BackgroundProperty, "Bd.KeyBg");
            }
        }

        private void OnDraftSettingsSpeakToggled(string gid, bool want)
        {
            if (want) { if (!_draftSpeakGroups.Contains(gid)) _draftSpeakGroups.Add(gid); }
            else { _draftSpeakGroups.Remove(gid); }
            RenderSettingsSpeakGroups(SplitQqIdCsv(_cfgGroupsBox != null ? _cfgGroupsBox.Text : ""));
        }

        private void RenderSettingsSpeakGroups(string[] explicitIds)
        {
            if (_settingsSpeakPanel == null) return;
            string[] ids = explicitIds ?? (_cfgGroupsBox != null ? SplitQqIdCsv(_cfgGroupsBox.Text) : _allowGroups.ToArray());
            _settingsSpeakPanel.Children.Clear();
            if (ids.Length == 0)
            {
                _settingsSpeakPanel.Children.Add(Ui.Muted("先在上方输入框填写白名单群号（或在「QQ 扫码与群开关」点 + 加入白名单），此处会出现各群的「允许说话」勾选框。"));
                return;
            }
            WrapPanel wp = Ui.Row();
            for (int i = 0; i < ids.Length; i++)
            {
                string gid = ids[i];
                bool speak = _draftSpeakGroups.Contains(gid);
                wp.Children.Add(BuildSpeakTogglePill(gid, speak, false));
            }
            _settingsSpeakPanel.Children.Add(wp);
        }

        private async Task SaveSettingsAsync()
        {
            try
            {
                string[] nextGroups = SplitQqIdCsv(_cfgGroupsBox.Text);
                List<string> validSpeak = new List<string>();
                for (int i = 0; i < nextGroups.Length; i++)
                {
                    if (_draftSpeakGroups.Contains(nextGroups[i]) && !validSpeak.Contains(nextGroups[i]))
                    {
                        validSpeak.Add(nextGroups[i]);
                    }
                }
                Dictionary<string, object> allow = new Dictionary<string, object>();
                allow["groups"] = nextGroups;
                allow["speakGroups"] = validSpeak.ToArray();
                allow["private"] = SplitQqIdCsv(_cfgPrivateBox.Text);
                Dictionary<string, object> deny = new Dictionary<string, object>();
                deny["users"] = SplitQqIdCsv(_cfgDenyUsersBox.Text);

                int revPort;
                if (!int.TryParse(_cfgRevPortBox.Text.Trim(), out revPort) || revPort <= 0) revPort = 3021;
                Dictionary<string, object> rev = new Dictionary<string, object>();
                rev["port"] = revPort;
                string revPath = (_cfgRevPathBox.Text ?? "").Trim();
                rev["path"] = string.IsNullOrEmpty(revPath) ? "/onebot/v11/ws" : revPath;
                Dictionary<string, object> ob = new Dictionary<string, object>();
                int tIdx = _cfgTransportCombo.SelectedIndex;
                ob["transport"] = TransportValues[tIdx >= 0 && tIdx < TransportValues.Length ? tIdx : 0];
                ob["reverseWs"] = rev;

                int maxEp;
                if (!int.TryParse(_cfgMaxEpTurnsBox.Text.Trim(), out maxEp) || maxEp <= 0) maxEp = 6;
                Dictionary<string, object> rt = new Dictionary<string, object>();
                rt["model"] = string.IsNullOrEmpty((_cfgModelBox.Text ?? "").Trim()) ? "gemini-helium-low" : _cfgModelBox.Text.Trim();
                rt["consolidatorModel"] = string.IsNullOrEmpty((_cfgConsModelBox.Text ?? "").Trim()) ? "gemini-helium-medium" : _cfgConsModelBox.Text.Trim();
                rt["maxEpisodeTurns"] = maxEp;
                rt["allowWebSearch"] = _cfgWebSearchChk.IsChecked == true;
                rt["allowBrowser"] = _cfgBrowserChk.IsChecked == true;
                rt["allowComputerUse"] = _cfgCuaChk.IsChecked == true;
                rt["computerUseAllowOwnerGroupAt"] = _cfgCuaGroupChk.IsChecked == true;
                rt["keepDisplayAwake"] = _cfgKeepAwakeChk.IsChecked == true;
                rt["archiveRetiredEpisodes"] = _cfgArchiveEpChk.IsChecked == true;
                if (_cfgTaskAccessCombo != null && _cfgTaskLimitBox != null)
                {
                    int taIdx = _cfgTaskAccessCombo.SelectedIndex;
                    int taskLimit;
                    if (!int.TryParse((_cfgTaskLimitBox.Text ?? "").Trim(), out taskLimit)) taskLimit = 24;
                    taskLimit = Math.Max(1, Math.Min(120, taskLimit));
                    Dictionary<string, object> tasksPatch = new Dictionary<string, object>();
                    tasksPatch["access"] = (taIdx >= 0 && taIdx < TaskAccessValues.Length) ? TaskAccessValues[taIdx] : "owner";
                    tasksPatch["maxPerHour"] = taskLimit;
                    rt["tasks"] = tasksPatch;
                }

                int maxWakesHr;
                if (!int.TryParse(_cfgMaxWakesHrBox.Text.Trim(), out maxWakesHr)) maxWakesHr = 240;
                int maxSendsMin;
                if (!int.TryParse(_cfgMaxSendsMinBox.Text.Trim(), out maxSendsMin)) maxSendsMin = 32;
                Dictionary<string, object> rl = new Dictionary<string, object>();
                rl["maxWakesPerHour"] = Math.Max(1, maxWakesHr);
                rl["maxSendsPerMinute"] = Math.Max(1, maxSendsMin);

                Dictionary<string, object> social = new Dictionary<string, object>();
                social["personaDrivenEngagement"] = _cfgPersonaDrivenChk.IsChecked == true;
                social["proactiveEnabled"] = _cfgProactiveChk.IsChecked == true;
                social["activeReplyProbability"] = Math.Round(Math.Max(0.0, Math.Min(1.0, _cfgActiveProb.Value)), 2);
                social["ambientReplyProbability"] = Math.Round(Math.Max(0.0, Math.Min(1.0, _cfgAmbientProb.Value)), 2);
                social["rateLimit"] = rl;

                Dictionary<string, object> patch = new Dictionary<string, object>();
                patch["ownerQQ"] = (_cfgOwnerBox.Text ?? "").Trim();
                patch["allow"] = allow;
                patch["deny"] = deny;
                patch["botNames"] = SplitCsv(_cfgBotNamesBox.Text);
                patch["onebot"] = ob;
                patch["runtime"] = rt;
                patch["social"] = social;
                patch["tts"] = BuildTtsPatchFromUi();
                patch["stickers"] = BuildStickersPatchFromUi();

                Dictionary<string, object> r = await _client.RequestJsonAsync(_client.GatewayBase, "/api/config", "POST", patch, 6000);
                if (BackendClient.GetBool(r, "ok", false))
                {
                    ShowToast("系统配置已保存并热生效 ★");
                    Keyboard.ClearFocus();
                    await LoadConfigAsync();
                    await RefreshLiveStatusAsync(false);
                }
                else
                {
                    ShowToast("保存配置失败: " + BackendClient.GetStr(r, "error", ""));
                }
            }
            catch (Exception ex)
            {
                ShowToast("保存配置失败: " + ex.Message);
            }
        }
        private void SyncTtsProviderVisibility()
        {
            if (_cfgTtsProviderCombo == null || _boxTtsEdge == null || _boxTtsSovits == null) return;
            int idx = _cfgTtsProviderCombo.SelectedIndex;
            string prov = (idx >= 0 && idx < TtsProviderValues.Length) ? TtsProviderValues[idx] : "edge-neural";
            _boxTtsEdge.Visibility = prov == "edge-neural" ? Visibility.Visible : Visibility.Collapsed;
            _boxTtsSovits.Visibility = prov == "gpt-sovits" ? Visibility.Visible : Visibility.Collapsed;
        }

        private Dictionary<string, object> BuildTtsPatchFromUi()
        {
            int trigIdx = _cfgTtsTriggerCombo != null ? _cfgTtsTriggerCombo.SelectedIndex : 0;
            int provIdx = _cfgTtsProviderCombo != null ? _cfgTtsProviderCombo.SelectedIndex : 0;
            int vIdx = _cfgTtsEdgeVoiceCombo != null ? _cfgTtsEdgeVoiceCombo.SelectedIndex : 0;
            int lIdx = _cfgSovitsLangCombo != null ? _cfgSovitsLangCombo.SelectedIndex : 0;
            string lang = (lIdx >= 0 && lIdx < TtsLangValues.Length) ? TtsLangValues[lIdx] : "zh";

            Dictionary<string, object> gs = new Dictionary<string, object>();
            string url = (_cfgSovitsUrlBox.Text ?? "").Trim();
            gs["endpoint"] = string.IsNullOrEmpty(url) ? "http://127.0.0.1:9880" : url;
            gs["refAudioPath"] = (_cfgSovitsRefBox.Text ?? "").Trim();
            gs["promptText"] = (_cfgSovitsPromptBox.Text ?? "").Trim();
            gs["promptLang"] = lang;
            gs["textLang"] = lang;

            Dictionary<string, object> tts = new Dictionary<string, object>();
            tts["enabled"] = _cfgTtsEnabledChk.IsChecked == true;
            tts["triggerMode"] = (trigIdx >= 0 && trigIdx < TtsTriggerValues.Length) ? TtsTriggerValues[trigIdx] : "on-demand";
            tts["provider"] = (provIdx >= 0 && provIdx < TtsProviderValues.Length) ? TtsProviderValues[provIdx] : "edge-neural";
            tts["edgeVoice"] = (vIdx >= 0 && vIdx < TtsEdgeVoiceIds.Length) ? TtsEdgeVoiceIds[vIdx] : "zh-CN-XiaoyiNeural";
            string rate = (_cfgTtsRateBox.Text ?? "").Trim();
            string pitch = (_cfgTtsPitchBox.Text ?? "").Trim();
            tts["rate"] = string.IsNullOrEmpty(rate) ? "+4%" : rate;
            tts["pitch"] = string.IsNullOrEmpty(pitch) ? "+5Hz" : pitch;
            tts["fallbackToEdge"] = _cfgTtsFallbackChk.IsChecked == true;
            tts["gptSovits"] = gs;
            return tts;
        }

        private async Task TestTtsPreviewAsync(bool sendToOwner)
        {
            string txt = (_ttsPreviewBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(txt)) { ShowToast("请先输入一句试听台词 ♪"); return; }
            _ttsPreviewStatus.Text = sendToOwner ? "正在合成语音并发送原生 QQ 语音条到管理员私聊..." : "正在合成试听语音...";
            try
            {
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["text"] = txt;
                body["ttsOverride"] = BuildTtsPatchFromUi();
                body["sendToOwner"] = sendToOwner;
                Dictionary<string, object> res = await _client.RequestJsonAsync(_client.GatewayBase, "/api/tts/test", "POST", body, 28000);
                if (!BackendClient.GetBool(res, "ok", false))
                {
                    string err = BackendClient.GetStr(res, "error", "未知错误");
                    _ttsPreviewStatus.Text = "⚠️ 试听失败：" + err;
                    ShowToast("语音试听失败: " + err);
                    return;
                }
                if (sendToOwner)
                {
                    string ck = BackendClient.GetStr(res, "sentToChatKey", "管理员私聊");
                    _ttsPreviewStatus.Text = "✅ 已向 " + ck + " 发送原生 QQ 语音条！打开手机 QQ 即可点击收听 ♪";
                    ShowToast("已发送测试 QQ 语音条到管理员私聊 ★");
                    return;
                }
                string b64 = BackendClient.GetStr(res, "audioBase64", "");
                string mime = BackendClient.GetStr(res, "mimeType", "audio/mpeg");
                if (!string.IsNullOrEmpty(b64))
                {
                    string ext = mime.IndexOf("wav", StringComparison.OrdinalIgnoreCase) >= 0 ? ".wav" : ".mp3";
                    string tmpDir = System.IO.Path.GetTempPath();
                    if (_ttsMediaPlayer != null) { try { _ttsMediaPlayer.Stop(); _ttsMediaPlayer.Close(); } catch { } }
                    try
                    {
                        string[] oldFiles = System.IO.Directory.GetFiles(tmpDir, "agy_qq_tts_preview_*");
                        for (int i = 0; i < oldFiles.Length; i++) { try { System.IO.File.Delete(oldFiles[i]); } catch { } }
                    }
                    catch { }
                    string tmpFile = System.IO.Path.Combine(tmpDir, "agy_qq_tts_preview_" + DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture) + ext);
                    System.IO.File.WriteAllBytes(tmpFile, Convert.FromBase64String(b64));
                    _ttsMediaPlayer = new MediaPlayer();
                    _ttsMediaPlayer.Open(new Uri(tmpFile, UriKind.Absolute));
                    _ttsMediaPlayer.Play();
                    _ttsPreviewStatus.Text = "♪ 正在通过电脑扬声器播放试听（引擎：" + BackendClient.GetStr(res, "providerUsed", "edge-neural") + "）";
                    ShowToast("正在播放少女音色试听 ♪");
                }
            }
            catch (Exception ex)
            {
                _ttsPreviewStatus.Text = "⚠️ 试听异常：" + ex.Message;
                ShowToast("语音试听失败: " + ex.Message);
            }
        }

        private Dictionary<string, object> BuildStickersPatchFromUi()
        {
            Dictionary<string, object> stk = new Dictionary<string, object>();
            if (_cfgStkEnabledChk == null) return stk;
            int smIdx = _cfgStkSendModeCombo != null ? _cfgStkSendModeCombo.SelectedIndex : 0;
            int maxLib;
            if (!int.TryParse((_cfgStkMaxLibBox.Text ?? "").Trim(), out maxLib) || maxLib < 20) maxLib = 200;
            stk["enabled"] = _cfgStkEnabledChk.IsChecked == true;
            stk["allowSystemFaces"] = _cfgStkAllowFacesChk == null || _cfgStkAllowFacesChk.IsChecked == true;
            stk["autoCollect"] = _cfgStkAutoCollectChk.IsChecked == true;
            stk["replyProbability"] = Math.Round(Math.Max(0.0, Math.Min(1.0, _cfgStkProb.Value)), 2);
            stk["cooldownSec"] = (int)Math.Round(Math.Max(0.0, Math.Min(600.0, _cfgStkCooldown.Value)));
            stk["sendMode"] = (smIdx >= 0 && smIdx < StickerSendModeValues.Length) ? StickerSendModeValues[smIdx] : "mixed";
            stk["maxLibrarySize"] = maxLib;
            return stk;
        }

        private async Task LoadStickerGalleryAsync()
        {
            if (_stkGalleryWrap == null) return;
            try
            {
                string q = _stkSearchBox != null ? (_stkSearchBox.Text ?? "").Trim() : "";
                string path = "/api/stickers?status=approved&limit=100&query=" + Uri.EscapeDataString(q);
                Dictionary<string, object> res = await _client.RequestJsonAsync(_client.GatewayBase, path, "GET", null, 6000);
                if (!BackendClient.GetBool(res, "ok", false)) return;

                Dictionary<string, object> st = BackendClient.GetObj(res, "stats");
                int approved = BackendClient.GetInt(st, "approved", 0);
                int blocked = BackendClient.GetInt(st, "blocked", 0);
                int pending = BackendClient.GetInt(res, "pendingAuditCount", 0);
                if (_stkStatsLbl != null)
                {
                    _stkStatsLbl.Text = string.Format(CultureInfo.InvariantCulture, "已入库 {0} 张 · 待审 {1} 张 · 已拉黑 {2} 张", approved, pending, blocked);
                }

                _stkGalleryWrap.Children.Clear();
                ArrayList list = BackendClient.GetList(res, "stickers");
                if (list.Count == 0)
                {
                    TextBlock empty = Ui.Muted("图库暂时还是空的～开启左侧「AI 自动审图偷表情包」后她在聊天里看到好玩的图会自动收进来，也可以点左侧「+ 选择图片导入...」喂给她 ♪");
                    empty.Margin = new Thickness(6);
                    empty.LineHeight = 19;
                    _stkGalleryWrap.Children.Add(empty);
                    return;
                }

                for (int i = 0; i < list.Count; i++)
                {
                    Dictionary<string, object> it = list[i] as Dictionary<string, object>;
                    if (it == null) continue;
                    string md5 = BackendClient.GetStr(it, "md5", "");
                    if (string.IsNullOrEmpty(md5)) continue;
                    string caption = BackendClient.GetStr(it, "caption", "");
                    string tagsText = BackendClient.GetStr(it, "tagsText", "");
                    string srcChat = BackendClient.GetStr(it, "sourceChat", "");
                    int usedCnt = BackendClient.GetInt(it, "usedCount", 0);

                    StackPanel cardInner = new StackPanel();
                    Border imgBox = new Border
                    {
                        Height = 86,
                        CornerRadius = new CornerRadius(6),
                        Margin = new Thickness(0, 0, 0, 4),
                        ClipToBounds = true
                    };
                    imgBox.SetResourceReference(Border.BackgroundProperty, "Bd.BarTrack");
                    try
                    {
                        string imgUrl = _client.GatewayBase + "/api/stickers/image?md5=" + Uri.EscapeDataString(md5)
                            + "&token=" + Uri.EscapeDataString(_client.ControlToken ?? "");
                        BitmapImage bi = new BitmapImage();
                        bi.BeginInit();
                        bi.UriSource = new Uri(imgUrl, UriKind.Absolute);
                        bi.CacheOption = BitmapCacheOption.OnLoad;
                        bi.DecodePixelWidth = 140;
                        bi.EndInit();
                        Image img = new Image
                        {
                            Source = bi,
                            Stretch = Stretch.Uniform,
                            MaxHeight = 82,
                            HorizontalAlignment = HorizontalAlignment.Center,
                            VerticalAlignment = VerticalAlignment.Center
                        };
                        imgBox.Child = img;
                    }
                    catch { }
                    cardInner.Children.Add(imgBox);

                    TextBlock capLbl = Ui.Text(string.IsNullOrEmpty(caption) ? ("表情 " + (md5.Length >= 6 ? md5.Substring(0, 6) : md5)) : caption, 11, FontWeights.Bold, "Bd.Text");
                    capLbl.TextTrimming = TextTrimming.CharacterEllipsis;
                    capLbl.TextWrapping = TextWrapping.NoWrap;
                    capLbl.ToolTip = string.IsNullOrEmpty(caption) ? md5 : caption;
                    cardInner.Children.Add(capLbl);

                    TextBox tagBox = Ui.Input(tagsText, 0);
                    tagBox.FontSize = 11;
                    tagBox.Padding = new Thickness(5, 2, 5, 2);
                    tagBox.Margin = new Thickness(0, 4, 0, 4);
                    tagBox.ToolTip = "编辑情绪/梗标签（逗号分隔，回车或移开焦点自动保存）";
                    string capMd5 = md5;
                    string origTags = tagsText;
                    TextBox capturedBox = tagBox;
                    tagBox.LostFocus += async delegate
                    {
                        string curVal = (capturedBox.Text ?? "").Trim();
                        if (curVal != origTags)
                        {
                            origTags = curVal;
                            await UpdateStickerTagsAsync(capMd5, curVal);
                        }
                    };
                    tagBox.KeyDown += async delegate(object s, KeyEventArgs ke)
                    {
                        if (ke.Key == Key.Enter)
                        {
                            string curVal = (capturedBox.Text ?? "").Trim();
                            origTags = curVal;
                            await UpdateStickerTagsAsync(capMd5, curVal);
                        }
                    };
                    cardInner.Children.Add(tagBox);

                    DockPanel botRow = new DockPanel();
                    StackPanel miniBtns = new StackPanel { Orientation = Orientation.Horizontal };
                    Button bTest = Ui.SmallBtn("测", null);
                    bTest.Padding = new Thickness(5, 1, 5, 1);
                    bTest.FontSize = 10.5;
                    bTest.ToolTip = "发这张表情包到管理员私聊测试";
                    bTest.Click += async delegate { await TestStickerSendAsync(capMd5); };
                    miniBtns.Children.Add(bTest);

                    Button bDel = Ui.SmallBtn("删", "danger");
                    bDel.Padding = new Thickness(5, 1, 5, 1);
                    bDel.FontSize = 10.5;
                    bDel.Margin = new Thickness(0);
                    bDel.ToolTip = "删除并拉黑（以后不再重复偷入这张图）";
                    bDel.Click += async delegate { await DeleteStickerItemAsync(capMd5); };
                    miniBtns.Children.Add(bDel);
                    DockPanel.SetDock(miniBtns, Dock.Right);
                    botRow.Children.Add(miniBtns);

                    TextBlock metaLbl = Ui.Muted((srcChat == "local_import" ? "导入" : "偷图") + "·" + usedCnt.ToString(CultureInfo.InvariantCulture) + "次");
                    metaLbl.FontSize = 10;
                    metaLbl.VerticalAlignment = VerticalAlignment.Center;
                    botRow.Children.Add(metaLbl);
                    cardInner.Children.Add(botRow);

                    Border itemCard = new Border
                    {
                        Width = 148,
                        CornerRadius = new CornerRadius(ThemeManager.Current.InputRadius),
                        BorderThickness = new Thickness(1),
                        Padding = new Thickness(6),
                        Margin = new Thickness(0, 0, 8, 8),
                        Child = cardInner
                    };
                    itemCard.SetResourceReference(Border.BackgroundProperty, "Bd.KeyBg");
                    itemCard.SetResourceReference(Border.BorderBrushProperty, "Bd.CardEdge");
                    _stkGalleryWrap.Children.Add(itemCard);
                }
            }
            catch { }
        }

        private async Task UpdateStickerTagsAsync(string md5, string tags)
        {
            try
            {
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["md5"] = md5;
                body["tags"] = tags;
                Dictionary<string, object> r = await _client.RequestJsonAsync(_client.GatewayBase, "/api/stickers/update", "POST", body, 5000);
                if (BackendClient.GetBool(r, "ok", false)) ShowToast("表情包标签已更新 ★");
            }
            catch { }
        }

        private async Task DeleteStickerItemAsync(string md5)
        {
            try
            {
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["md5"] = md5;
                Dictionary<string, object> r = await _client.RequestJsonAsync(_client.GatewayBase, "/api/stickers/delete", "POST", body, 5000);
                if (BackendClient.GetBool(r, "ok", false))
                {
                    ShowToast("已删除并拉黑该表情包（不会再重复偷入）");
                    await LoadStickerGalleryAsync();
                }
            }
            catch { }
        }

        private async Task PickAndImportStickerFilesAsync()
        {
            try
            {
                OpenFileDialog dlg = new OpenFileDialog();
                dlg.Title = "选择要导入的表情包图片（支持多选 GIF / PNG / JPG / WebP）";
                dlg.Filter = "表情包图片 (*.gif;*.png;*.jpg;*.jpeg;*.webp)|*.gif;*.png;*.jpg;*.jpeg;*.webp|所有文件 (*.*)|*.*";
                dlg.Multiselect = true;
                if (dlg.ShowDialog(this) != true) return;

                int okCount = 0;
                string[] files = dlg.FileNames;
                for (int i = 0; i < files.Length; i++)
                {
                    Dictionary<string, object> body = new Dictionary<string, object>();
                    body["path"] = files[i];
                    Dictionary<string, object> r = await _client.RequestJsonAsync(_client.GatewayBase, "/api/stickers/import", "POST", body, 10000);
                    if (BackendClient.GetBool(r, "ok", false)) okCount += BackendClient.GetInt(r, "importedCount", 1);
                }
                ShowToast("已成功导入 " + okCount.ToString(CultureInfo.InvariantCulture) + " 张表情包 ★");
                await LoadStickerGalleryAsync();
            }
            catch (Exception ex)
            {
                ShowToast("导入表情包失败: " + ex.Message);
            }
        }

        private async Task ImportStickerDirectoryPathAsync()
        {
            string p = _stkImportPathBox != null ? (_stkImportPathBox.Text ?? "").Trim() : "";
            if (string.IsNullOrEmpty(p)) { ShowToast("请先输入本地表情包文件夹或图片路径（或点「+ 选择图片导入...」）"); return; }
            try
            {
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["path"] = p;
                Dictionary<string, object> r = await _client.RequestJsonAsync(_client.GatewayBase, "/api/stickers/import", "POST", body, 15000);
                if (!BackendClient.GetBool(r, "ok", false))
                {
                    ShowToast("导入失败: " + BackendClient.GetStr(r, "error", ""));
                    return;
                }
                int cnt = BackendClient.GetInt(r, "importedCount", 1);
                _stkImportPathBox.Text = "";
                ShowToast("已成功导入 " + cnt.ToString(CultureInfo.InvariantCulture) + " 张表情包 ★");
                await LoadStickerGalleryAsync();
            }
            catch (Exception ex)
            {
                ShowToast("导入失败: " + ex.Message);
            }
        }

        private async Task TestStickerSendAsync(string md5)
        {
            if (_stkStatusText != null) _stkStatusText.Text = "正在向管理员私聊发送原生无边框 QQ 动画表情...";
            try
            {
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["md5"] = md5 ?? "";
                body["stickersOverride"] = BuildStickersPatchFromUi();
                Dictionary<string, object> r = await _client.RequestJsonAsync(_client.GatewayBase, "/api/stickers/test", "POST", body, 25000);
                if (!BackendClient.GetBool(r, "ok", false))
                {
                    string err = BackendClient.GetStr(r, "error", "发送失败");
                    if (_stkStatusText != null) _stkStatusText.Text = "⚠️ " + err;
                    ShowToast("表情包测试失败: " + err);
                    return;
                }
                string ck = BackendClient.GetStr(r, "sentToChatKey", "管理员私聊");
                if (_stkStatusText != null) _stkStatusText.Text = "✅ 已向 " + ck + " 发送原生无边框 QQ 动画表情！打开手机/电脑 QQ 即可查看 ♪";
                ShowToast("已发送测试 QQ 动画表情到管理员私聊 ★");
                await LoadStickerGalleryAsync();
            }
            catch (Exception ex)
            {
                if (_stkStatusText != null) _stkStatusText.Text = "⚠️ 测试异常：" + ex.Message;
                ShowToast("表情包测试失败: " + ex.Message);
            }
        }

        private async Task AuditAndReloadStickersAsync()
        {
            try
            {
                await _client.RequestJsonAsync(_client.GatewayBase, "/api/stickers/audit-now", "POST", new Dictionary<string, object>(), 25000);
                await LoadStickerGalleryAsync();
                ShowToast("表情包图库已刷新 ★");
            }
            catch { }
        }

        internal static string FormatTaskPlanDesc(Dictionary<string, object> p)
        {
            if (p == null) return "";
            string rawKind = BackendClient.GetStr(p, "kind", "");
            string kindLabel = rawKind;
            switch (rawKind)
            {
                case "chat": kindLabel = "普通聊天"; break;
                case "summary": kindLabel = "聊天摘要"; break;
                case "numbers": kindLabel = "数字统计"; break;
                case "search": kindLabel = "联网检索"; break;
                case "url": kindLabel = "网页阅读"; break;
                case "analysis": kindLabel = "分析"; break;
                case "desktop": kindLabel = "指定应用"; break;
                case "stats": kindLabel = "消息统计"; break;
                case "document": kindLabel = "指定资料"; break;
                case "approval": kindLabel = "交给主人确认"; break;
                case "clarify": kindLabel = "需要补充或权限不足"; break;
            }
            List<string> parts = new List<string>();
            if (!string.IsNullOrEmpty(kindLabel)) parts.Add(kindLabel);
            string app = BackendClient.GetStr(p, "app", "");
            if (!string.IsNullOrEmpty(app)) parts.Add(app);
            string model = BackendClient.GetStr(p, "model", "");
            if (!string.IsNullOrEmpty(model)) parts.Add(model);
            return string.Join(" · ", parts.ToArray());
        }

        private void RenderTaskRuntimeStatus(Dictionary<string, object> tasks)
        {
            if (tasks == null) return;
            Dictionary<string, object> budget = BackendClient.GetObj(tasks, "budget");
            ArrayList active = BackendClient.GetList(tasks, "active");
            Dictionary<string, object> last = BackendClient.GetObj(tasks, "last");
            int pending = BackendClient.GetInt(tasks, "pending", 0);

            if (_lblTaskUsage != null)
            {
                _lblTaskUsage.Text = string.Format(
                    CultureInfo.InvariantCulture,
                    "近一小时 {0} / {1} · 运行中 {2}",
                    BackendClient.GetInt(budget, "used", 0),
                    BackendClient.GetInt(budget, "limit", 24),
                    active.Count);
            }
            if (_lblLastTask != null)
            {
                if (active.Count > 0)
                {
                    List<string> actNames = new List<string>();
                    for (int i = 0; i < active.Count; i++)
                    {
                        string d = FormatTaskPlanDesc(active[i] as Dictionary<string, object>);
                        if (!string.IsNullOrEmpty(d)) actNames.Add(d);
                    }
                    _lblLastTask.Text = "正在执行：" + string.Join("，", actNames.ToArray());
                }
                else if (last != null && last.Count > 0)
                {
                    List<string> lp = new List<string>();
                    lp.Add("最近一次");
                    string ld = FormatTaskPlanDesc(last);
                    if (!string.IsNullOrEmpty(ld)) lp.Add(ld);
                    string reqM = BackendClient.GetStr(last, "requestedModel", "");
                    lp.Add(string.IsNullOrEmpty(reqM) ? "本机" : reqM);
                    string actM = BackendClient.GetStr(last, "actualModel", "");
                    if (!string.IsNullOrEmpty(actM)) lp.Add("实际 " + actM);
                    string st = BackendClient.GetStr(last, "state", "");
                    if (!string.IsNullOrEmpty(st)) lp.Add(st);
                    double elSec = BackendClient.GetDouble(last, "elapsedMs", 0) / 1000.0;
                    lp.Add(elSec.ToString("0.0", CultureInfo.InvariantCulture) + " 秒");
                    lp.Add(BackendClient.GetBool(last, "delivered", false) ? "已送达" : "未确认送达");
                    _lblLastTask.Text = string.Join(" · ", lp.ToArray());
                }
                else
                {
                    _lblLastTask.Text = "还没有执行独立任务";
                }
            }
            if (_lblReviewHeading != null)
            {
                _lblReviewHeading.Text = "需主人确认 · " + pending.ToString(CultureInfo.InvariantCulture);
            }
            if (_navTaskBadge != null)
            {
                _navTaskBadge.Text = pending > 0 ? ("(" + pending.ToString(CultureInfo.InvariantCulture) + " 待处理)") : "";
            }
            if (_lastKnownTaskPending != pending && _activeTab == "settings")
            {
                Fire(LoadTaskReviewsAsync());
            }
            _lastKnownTaskPending = pending;
        }

        private async Task LoadTaskReviewsAsync()
        {
            if (_taskReviewsPanel == null) return;
            try
            {
                Dictionary<string, object> data = await _client.RequestJsonAsync(_client.GatewayBase, "/api/tasks/reviews", "GET", null, 5000);
                if (!BackendClient.GetBool(data, "ok", false))
                {
                    _taskReviewsPanel.Children.Clear();
                    _taskReviewsPanel.Children.Add(Ui.Muted("无法读取待确认请求，请点击刷新重试。"));
                    return;
                }
                _taskReviewsPanel.Children.Clear();
                ArrayList pending = BackendClient.GetList(data, "pending");
                if (pending.Count == 0)
                {
                    _taskReviewsPanel.Children.Add(Ui.Muted("暂无需要处理的请求"));
                    return;
                }
                for (int i = 0; i < pending.Count; i++)
                {
                    Dictionary<string, object> item = pending[i] as Dictionary<string, object>;
                    if (item == null) continue;
                    string itemId = BackendClient.GetStr(item, "id", "");
                    string ck = BackendClient.GetStr(item, "chatKey", "");
                    string uid = BackendClient.GetStr(item, "userId", "");
                    double expMs = BackendClient.GetDouble(item, "expiresAtMs", 0);
                    string reqText = BackendClient.GetStr(item, "request", "");
                    Dictionary<string, object> draft = BackendClient.GetObj(item, "draft");

                    StackPanel row = new StackPanel();
                    row.Children.Add(Ui.Muted(ck + " · 发起人 " + uid + " · " + FmtClock(expMs) + " 截止"));
                    TextBlock reqBox = Ui.Text(reqText, 12, FontWeights.Normal, "Bd.CodeText");
                    reqBox.FontFamily = Ui.MonoFont;
                    reqBox.Margin = new Thickness(0, 5, 0, 6);
                    row.Children.Add(reqBox);

                    WrapPanel btns = Ui.Row();
                    if (draft != null)
                    {
                        string target = BackendClient.GetStr(draft, "target", "");
                        string draftTxt = BackendClient.GetStr(draft, "text", "");
                        row.Children.Add(Ui.Text("收件人 " + target, 12, FontWeights.Black, "Bd.Primary"));
                        TextBlock dtBox = Ui.Text(draftTxt, 12.5, FontWeights.SemiBold, "Bd.Text");
                        dtBox.Margin = new Thickness(0, 4, 0, 8);
                        row.Children.Add(dtBox);

                        Button btnSend = Ui.SmallBtn("核对并发送", "primary");
                        string capIdS = itemId;
                        Dictionary<string, object> capDraft = draft;
                        WrapPanel capBtnsS = btns;
                        btnSend.Click += async delegate { await DecideTaskReviewAsync(capIdS, "send", capDraft, capBtnsS); };
                        btns.Children.Add(btnSend);
                    }

                    Button btnTake = Ui.SmallBtn("我来接手", null);
                    string capIdT = itemId;
                    WrapPanel capBtnsT = btns;
                    btnTake.Click += async delegate { await DecideTaskReviewAsync(capIdT, "takeover", null, capBtnsT); };
                    btns.Children.Add(btnTake);

                    Button btnDeny = Ui.SmallBtn("拒绝", "danger");
                    btnDeny.Margin = new Thickness(0);
                    string capIdD = itemId;
                    WrapPanel capBtnsD = btns;
                    btnDeny.Click += async delegate { await DecideTaskReviewAsync(capIdD, "deny", null, capBtnsD); };
                    btns.Children.Add(btnDeny);

                    row.Children.Add(btns);

                    Border card = new Border
                    {
                        CornerRadius = new CornerRadius(ThemeManager.Current.InputRadius),
                        BorderThickness = new Thickness(1),
                        Padding = new Thickness(10, 8, 10, 8),
                        Margin = new Thickness(0, 0, 0, i == pending.Count - 1 ? 0 : 8),
                        Child = row
                    };
                    card.SetResourceReference(Border.BackgroundProperty, "Bd.Card2");
                    card.SetResourceReference(Border.BorderBrushProperty, "Bd.Border");
                    _taskReviewsPanel.Children.Add(card);
                }
            }
            catch
            {
                _taskReviewsPanel.Children.Clear();
                _taskReviewsPanel.Children.Add(Ui.Muted("无法读取待确认请求，请点击刷新重试。"));
            }
        }

        private async Task DecideTaskReviewAsync(string id, string decision, Dictionary<string, object> draft, WrapPanel btns)
        {
            Dictionary<string, object> body = new Dictionary<string, object>();
            body["id"] = id;
            body["decision"] = decision;
            if (decision == "send" && draft != null)
            {
                string target = BackendClient.GetStr(draft, "target", "");
                string text = BackendClient.GetStr(draft, "text", "");
                bool ok = await ConfirmAsync("核对并发送代发消息", "确认发送到 " + target + "？\n\n原文：\n" + text, "确认发送");
                if (!ok) return;
                body["target"] = target;
                body["text"] = text;
            }
            if (btns != null)
            {
                for (int i = 0; i < btns.Children.Count; i++)
                {
                    Control ctl = btns.Children[i] as Control;
                    if (ctl != null) ctl.IsEnabled = false;
                }
            }
            try
            {
                Dictionary<string, object> r = await _client.RequestJsonAsync(_client.GatewayBase, "/api/tasks/reviews", "POST", body, 10000);
                if (BackendClient.GetBool(r, "ok", false))
                {
                    ShowToast(decision == "send" ? "✅ 已确认并送达目标会话" : "✓ 已处理（未发送代发消息）");
                }
                else
                {
                    ShowToast("处理失败: " + BackendClient.GetStr(r, "error", "未知错误"));
                }
            }
            catch
            {
                ShowToast("状态未确认，请先核对记录");
            }
            await LoadTaskReviewsAsync();
            await RefreshLiveStatusAsync(false);
        }
    }
}
