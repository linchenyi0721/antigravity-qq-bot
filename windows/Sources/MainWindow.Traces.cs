// Traces tab: per-turn list + structured detail (token KPIs, colour token strip, sent bubbles,
// thinking dialog boxes, collapsible prompt sections, tool calls, raw prompt). C# 5 only.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AntigravityQQStudio
{
    public sealed partial class MainWindow
    {
        private ComboBox _traceKindCombo;
        private CheckBox _traceAllChatsChk;
        private ListBox _traceListBox;
        private StackPanel _traceDetail;
        private readonly List<string> _traceIds = new List<string>();
        private string _selectedTraceId = "";
        private string _detailShownId = "";
        private string _traceListSig = "";
        private bool _suppressTraceSelect;

        // ---------- shared pill sub-tab helpers (also used by the memory tab) ----------
        private Border BuildSubTabs(string[] keys, string[] labels, Color band, Dictionary<string, Button> store, Action<string> onSelect)
        {
            WrapPanel wp = new WrapPanel();
            for (int i = 0; i < keys.Length; i++)
            {
                Button b = new Button();
                b.Style = Ui.StyleOf("Bd.SubTab");
                b.Content = labels[i];
                string k = keys[i];
                b.Click += delegate { SetSubTabActive(store, k, band); onSelect(k); };
                store[k] = b;
                wp.Children.Add(b);
            }
            Border pill = new Border
            {
                CornerRadius = new CornerRadius(ThemeManager.Current.WellRadius),
                BorderThickness = new Thickness(1.5),
                Padding = new Thickness(3),
                Margin = new Thickness(0, 0, 0, 12),
                HorizontalAlignment = HorizontalAlignment.Left,
                SnapsToDevicePixels = true,
                Child = wp
            };
            pill.SetResourceReference(Border.BackgroundProperty, "Bd.BarTrack");
            pill.SetResourceReference(Border.BorderBrushProperty, "Bd.Border");
            if (keys.Length > 0) SetSubTabActive(store, keys[0], band);
            return pill;
        }

        private static void SetSubTabActive(Dictionary<string, Button> store, string key, Color band)
        {
            foreach (KeyValuePair<string, Button> kv in store)
            {
                bool on = kv.Key == key;
                kv.Value.Tag = on ? "active" : "idle";
                if (on)
                {
                    kv.Value.Background = ThemeManager.Brush(band);
                    kv.Value.Foreground = ThemeManager.Brush(BandColors.Hex("#090B1B"));
                }
                else
                {
                    kv.Value.SetResourceReference(Control.BackgroundProperty, "Bd.KeyBg");
                    kv.Value.SetResourceReference(Control.ForegroundProperty, "Bd.Muted");
                }
            }
        }

        private UIElement BuildTracesTab()
        {
            Color band = BandColors.ForTab("traces");
            DockPanel root = new DockPanel();

            StackPanel top = new StackPanel();
            top.Children.Add(Ui.PageTitle("思考过程与上下文", "BACKSTAGE TRACES", band, "traces"));
            WrapPanel filters = Ui.Row();
            filters.Margin = new Thickness(0, 0, 0, 12);
            _traceKindCombo = Ui.Combo(190, false, new string[] { "全部回合 (聊天+整理)", "仅群聊回复回合", "仅睡眠记忆整理" });
            _traceKindCombo.SelectedIndex = 0;
            _traceKindCombo.Margin = new Thickness(0, 0, 12, 0);
            _traceKindCombo.SelectionChanged += async delegate { _traceListSig = ""; await LoadTracesAsync(); };
            filters.Children.Add(_traceKindCombo);
            _traceAllChatsChk = new CheckBox { Content = "显示全部会话", IsChecked = true, Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
            _traceAllChatsChk.Checked += async delegate { _traceListSig = ""; await LoadTracesAsync(); };
            _traceAllChatsChk.Unchecked += async delegate { _traceListSig = ""; await LoadTracesAsync(); };
            filters.Children.Add(_traceAllChatsChk);
            Button reload = Ui.Btn("刷新轨迹", null);
            reload.Click += async delegate { _traceListSig = ""; await LoadTracesAsync(); };
            filters.Children.Add(reload);
            TextBlock hint = Ui.Muted("展示每轮真实发送给模型的上下文分区、思考过程 (CoT) 与工具调用链。");
            hint.VerticalAlignment = VerticalAlignment.Center;
            filters.Children.Add(hint);
            top.Children.Add(filters);
            DockPanel.SetDock(top, Dock.Top);
            root.Children.Add(top);

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(340) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _traceListBox = new ListBox { Padding = new Thickness(0, 0, 6, 0) };
            _traceListBox.SelectionChanged += async delegate
            {
                if (_suppressTraceSelect) return;
                int idx = _traceListBox.SelectedIndex;
                if (idx < 0 || idx >= _traceIds.Count) return;
                _selectedTraceId = _traceIds[idx];
                await LoadTraceDetailAsync(_selectedTraceId, false);
            };
            Grid.SetColumn(_traceListBox, 0);
            g.Children.Add(_traceListBox);

            _traceDetail = new StackPanel();
            _traceDetail.Children.Add(Ui.Muted("在左侧点击任意一次回合，即可查看完整「思考过程」、「发送上下文」和「Token 构成」。"));
            FrameworkElement detailCard = Ui.Card(null, BandColors.Roselia, _traceDetail, null);
            ScrollViewer rightSv = Ui.Scroll(detailCard);
            Grid.SetColumn(rightSv, 2);
            g.Children.Add(rightSv);
            root.Children.Add(g);
            return root;
        }

        private async Task LoadTracesAsync()
        {
            try
            {
                bool allChats = _traceAllChatsChk != null && _traceAllChatsChk.IsChecked == true;
                string query = "/api/traces?limit=50" + (allChats ? "" : ("&chatKey=" + Uri.EscapeDataString(GetSelectedChatKey())));
                int kindIdx = _traceKindCombo != null ? _traceKindCombo.SelectedIndex : 0;
                if (kindIdx == 1) query += "&kind=reply";
                else if (kindIdx == 2) query += "&kind=consolidate";
                Dictionary<string, object> res = await _client.RequestJsonAsync(_client.GatewayBase, query, "GET", null, 5000);
                ArrayList traces = BackendClient.GetList(res, "traces");

                StringBuilder sig = new StringBuilder();
                for (int i = 0; i < traces.Count; i++)
                {
                    Dictionary<string, object> t = traces[i] as Dictionary<string, object>;
                    if (t != null) sig.Append(BackendClient.GetStr(t, "id", "")).Append(',');
                }
                sig.Append(ThemeManager.Current.IsDark ? "d" : "l");
                if (sig.ToString() == _traceListSig) return;
                _traceListSig = sig.ToString();

                _suppressTraceSelect = true;
                _traceListBox.Items.Clear();
                _traceIds.Clear();
                int restoreIdx = 0;
                for (int i = 0; i < traces.Count; i++)
                {
                    Dictionary<string, object> t = traces[i] as Dictionary<string, object>;
                    if (t == null) continue;
                    string tid = BackendClient.GetStr(t, "id", "");
                    if (tid == _selectedTraceId) restoreIdx = _traceIds.Count;
                    _traceIds.Add(tid);
                    _traceListBox.Items.Add(BuildTraceListItem(t));
                }
                _suppressTraceSelect = false;
                if (_traceIds.Count > 0)
                {
                    _traceListBox.SelectedIndex = restoreIdx;
                    _selectedTraceId = _traceIds[restoreIdx];
                    await LoadTraceDetailAsync(_selectedTraceId, false);
                }
                else
                {
                    _traceListBox.Items.Add(Ui.Muted("当前会话还没有回合轨迹。群聊触发一次回复或运行睡眠整理后会出现在这里。"));
                    _traceDetail.Children.Clear();
                    _traceDetail.Children.Add(Ui.Muted("(暂无回合轨迹，发送一条 QQ 消息触发回复后自动展示)"));
                    _detailShownId = "";
                }
            }
            catch
            {
                _suppressTraceSelect = false;
            }
        }

        private UIElement BuildTraceListItem(Dictionary<string, object> t)
        {
            string kind = BackendClient.GetStr(t, "kind", "reply");
            int tok = BackendClient.GetInt(t, "actualInputTokens", BackendClient.GetInt(t, "estPromptTokens", 0));
            int cache = BackendClient.GetInt(t, "actualCacheReadTokens", BackendClient.GetInt(t, "estCachedTokens", 0));
            StackPanel sp = new StackPanel();
            DockPanel meta = new DockPanel();
            TextBlock time = Ui.Muted(FmtDateTime(BackendClient.GetDouble(t, "tsMs", 0)));
            time.FontSize = 11;
            DockPanel.SetDock(time, Dock.Right);
            meta.Children.Add(time);
            StackPanel metaLeft = new StackPanel { Orientation = Orientation.Horizontal };
            metaLeft.Children.Add(Ui.ToneChip(kind, kind == "consolidate" ? "warn" : "roselia"));
            TextBlock turn = Ui.Muted("#" + BackendClient.GetInt(t, "turnIndex", 1) + (BackendClient.GetBool(t, "reusedEpisode", false) ? " · DELTA" : " · NEW"));
            turn.FontSize = 11;
            metaLeft.Children.Add(turn);
            meta.Children.Add(metaLeft);
            sp.Children.Add(meta);
            TextBlock title = Ui.Text(BackendClient.GetStr(t, "triggerSummary", BackendClient.GetStr(t, "chatKey", "")), 12.5, FontWeights.Black, "Bd.Text");
            title.TextWrapping = TextWrapping.NoWrap;
            title.TextTrimming = TextTrimming.CharacterEllipsis;
            title.Margin = new Thickness(0, 4, 0, 4);
            sp.Children.Add(title);
            TextBlock foot = Ui.Muted(BackendClient.GetStr(t, "model", "") + " · in:" + tok + " + cache:" + cache + " (" + Pct(cache, tok + cache) + "%) · " + BackendClient.GetInt(t, "thinkingCount", 0) + " 思考");
            foot.FontSize = 11;
            sp.Children.Add(foot);
            return sp;
        }

        private async Task LoadTraceDetailAsync(string id, bool force)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (!force && id == _detailShownId) return;
            try
            {
                Dictionary<string, object> res = await _client.RequestJsonAsync(_client.GatewayBase, "/api/traces/" + Uri.EscapeDataString(id), "GET", null, 5000);
                Dictionary<string, object> tr = BackendClient.GetObj(res, "trace");
                if (tr == null) return;
                _detailShownId = id;
                RenderTraceDetail(tr);
            }
            catch { }
        }

        private void RenderTraceDetail(Dictionary<string, object> tr)
        {
            _traceDetail.Children.Clear();
            int tokIn = BackendClient.GetInt(tr, "actualInputTokens", BackendClient.GetInt(tr, "estPromptTokens", 0));
            int tokCache = BackendClient.GetInt(tr, "actualCacheReadTokens", BackendClient.GetInt(tr, "estCachedTokens", 0));
            bool isReal = tr.ContainsKey("actualInputTokens") && tr["actualInputTokens"] != null;
            string tokOut = BackendClient.GetStr(tr, "actualOutputTokens", "-");

            DockPanel head = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
            TextBlock when = Ui.Muted(FmtDateTime(BackendClient.GetDouble(tr, "tsMs", 0)) + " · 耗时 " + BackendClient.GetInt(tr, "latencyMs", 0) + "ms");
            DockPanel.SetDock(when, Dock.Right);
            head.Children.Add(when);
            WrapPanel hl = Ui.Row();
            TextBlock ck = Ui.Text(BackendClient.GetStr(tr, "chatKey", ""), 13.5, FontWeights.Black, "Bd.Text");
            ck.Margin = new Thickness(0, 0, 8, 0);
            hl.Children.Add(ck);
            hl.Children.Add(Ui.ToneChip(BackendClient.GetStr(tr, "model", ""), "roselia"));
            hl.Children.Add(Ui.ToneChip(BackendClient.GetBool(tr, "reusedEpisode", false) ? ("复用 Episode #" + BackendClient.GetInt(tr, "turnIndex", 1)) : "新 Episode #1", "good"));
            head.Children.Add(hl);
            _traceDetail.Children.Add(head);

            UniformGridCompat kpis = new UniformGridCompat(4);
            TextBlock v;
            kpis.AddChild(Ui.Ticket(out v, isReal ? "新增输入 Token" : "估算新增 Token", BandColors.Roselia));
            v.FontSize = 15.5; v.Text = tokIn.ToString(CultureInfo.InvariantCulture); v.ToolTip = v.Text;
            kpis.AddChild(Ui.Ticket(out v, isReal ? "前缀缓存命中" : "估算缓存前缀", BandColors.Pasupare));
            v.FontSize = 15.5; v.Text = tokCache + " (" + Pct(tokCache, tokIn + tokCache) + "%)"; v.ToolTip = v.Text;
            kpis.AddChild(Ui.Ticket(out v, "输出 Token", BandColors.Popipa));
            v.FontSize = 15.5; v.Text = tokOut; v.ToolTip = v.Text;
            string conv = BackendClient.GetStr(tr, "conversationId", "");
            kpis.AddChild(Ui.Ticket(out v, "会话 ID", BandColors.Hhw));
            v.FontSize = 15.5; v.Text = conv.Length > 8 ? conv.Substring(0, 8) : (conv.Length > 0 ? conv : "-"); v.ToolTip = conv;
            _traceDetail.Children.Add(kpis);

            // Token composition strip + legend
            ArrayList sections = BackendClient.GetList(tr, "promptSections");
            double total = 0;
            for (int i = 0; i < sections.Count; i++) total += BackendClient.GetDouble(sections[i] as Dictionary<string, object>, "tokensEst", 0);
            if (total <= 0) total = 1;
            Grid strip = new Grid { Height = 10 };
            WrapPanel legend = Ui.Row();
            legend.Margin = new Thickness(0, 6, 0, 10);
            for (int i = 0; i < sections.Count; i++)
            {
                Dictionary<string, object> s = sections[i] as Dictionary<string, object>;
                double te = BackendClient.GetDouble(s, "tokensEst", 0);
                Color c = BandColors.Palette[i % BandColors.Palette.Length];
                strip.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(2.5, te / total * 100.0), GridUnitType.Star) });
                Border seg = new Border { Background = ThemeManager.Brush(c), Margin = new Thickness(0, 0, 2, 0), ToolTip = BackendClient.GetStr(s, "name", "") + ": " + te + " tok" };
                Grid.SetColumn(seg, i);
                strip.Children.Add(seg);
                legend.Children.Add(Ui.Chip(BackendClient.GetStr(s, "name", "") + " · " + te, c));
            }
            Border stripWrap = new Border { CornerRadius = new CornerRadius(0), BorderThickness = new Thickness(2), Padding = new Thickness(2), ClipToBounds = true, Child = strip, Margin = new Thickness(0, 4, 0, 0) };
            stripWrap.SetResourceReference(Border.BorderBrushProperty, "Bd.CardEdge");
            stripWrap.SetResourceReference(Border.BackgroundProperty, "Bd.BarTrack");
            _traceDetail.Children.Add(stripWrap);
            _traceDetail.Children.Add(legend);

            ArrayList sent = BackendClient.GetList(tr, "sentMessages");
            for (int i = 0; i < sent.Count; i++)
            {
                object m = sent[i];
                string text = m as string;
                Dictionary<string, object> md = m as Dictionary<string, object>;
                if (text == null && md != null) text = BackendClient.GetStr(md, "text", BackendClient.GetStr(md, "content", BackendClient.PrettyJson(md)));
                _traceDetail.Children.Add(Ui.Bubble("★ 已发往 QQ", text ?? "", true));
            }

            ArrayList thinking = BackendClient.GetList(tr, "thinking");
            ArrayList tools = BackendClient.GetList(tr, "toolCalls");
            StackPanel paneThink = new StackPanel();
            StackPanel paneCtx = new StackPanel();
            StackPanel paneTools = new StackPanel();
            StackPanel paneRaw = new StackPanel();

            if (thinking.Count == 0)
            {
                paneThink.Children.Add(Ui.Muted("本轮未从 Antigravity transcript 捕获到思考块（可能是离线模拟或模型未输出 thinking）。"));
            }
            for (int i = 0; i < thinking.Count; i++)
            {
                Dictionary<string, object> th = thinking[i] as Dictionary<string, object>;
                if (th == null) continue;
                paneThink.Children.Add(BuildThoughtBox(
                    "思考步骤 #" + (i + 1) + " · " + BackendClient.GetStr(th, "model", BackendClient.GetStr(tr, "model", "")),
                    "in:" + BackendClient.GetInt(th, "inputTokens", 0) + " · cache:" + BackendClient.GetInt(th, "cacheReadTokens", 0) + " · out:" + BackendClient.GetInt(th, "outputTokens", 0),
                    BackendClient.GetStr(th, "thinking", "")));
            }
            for (int i = 0; i < sections.Count; i++)
            {
                Dictionary<string, object> s = sections[i] as Dictionary<string, object>;
                paneCtx.Children.Add(Ui.Collapsible(
                    "[" + BackendClient.GetStr(s, "name", "") + "]",
                    BackendClient.GetInt(s, "chars", 0) + " 字符 · ~" + BackendClient.GetInt(s, "tokensEst", 0) + " tok",
                    BandColors.Palette[i % BandColors.Palette.Length],
                    BackendClient.GetStr(s, "content", ""),
                    false));
            }
            if (sections.Count == 0) paneCtx.Children.Add(Ui.Muted("本轮无分段上下文记录。"));
            if (tools.Count == 0) paneTools.Children.Add(Ui.Muted("本轮无记录到的工具调用。"));
            for (int i = 0; i < tools.Count; i++)
            {
                Dictionary<string, object> tc = tools[i] as Dictionary<string, object>;
                if (tc == null) continue;
                StackPanel tsp = new StackPanel();
                WrapPanel th = Ui.Row();
                th.Children.Add(Ui.ToneChip(BackendClient.GetStr(tc, "name", ""), "info"));
                th.Children.Add(Ui.Muted("step #" + BackendClient.GetStr(tc, "stepIndex", "?")));
                tsp.Children.Add(th);
                TextBox args = Ui.Mono(0, true);
                args.Text = BackendClient.PrettyJson(tc.ContainsKey("args") ? tc["args"] : null);
                args.MaxHeight = 260;
                args.Margin = new Thickness(0, 8, 0, 0);
                tsp.Children.Add(args);
                paneTools.Children.Add(Ui.Well(tsp));
            }
            TextBox raw = Ui.Mono(0, true);
            raw.Text = BackendClient.GetStr(tr, "promptSent", "");
            raw.Height = 460;
            paneRaw.Children.Add(raw);

            Dictionary<string, UIElement> panes = new Dictionary<string, UIElement>();
            panes["think"] = paneThink;
            panes["ctx"] = paneCtx;
            panes["tools"] = paneTools;
            panes["raw"] = paneRaw;
            Dictionary<string, Button> store = new Dictionary<string, Button>();
            Border tabs = BuildSubTabs(
                new string[] { "think", "ctx", "tools", "raw" },
                new string[] { "★ 思考过程 (" + thinking.Count + ")", "◆ 发送上下文 (" + sections.Count + " 段)", "▶ 工具调用 (" + tools.Count + ")", "◈ 原始 Prompt" },
                BandColors.Roselia, store,
                delegate(string key)
                {
                    foreach (KeyValuePair<string, UIElement> kv in panes) kv.Value.Visibility = kv.Key == key ? Visibility.Visible : Visibility.Collapsed;
                });
            tabs.Margin = new Thickness(0, 4, 0, 12);
            _traceDetail.Children.Add(tabs);
            foreach (KeyValuePair<string, UIElement> kv in panes)
            {
                kv.Value.Visibility = kv.Key == "think" ? Visibility.Visible : Visibility.Collapsed;
                _traceDetail.Children.Add(kv.Value);
            }
        }

        // Theme-adaptive Thinking Box: 9-slice RPG Dialogue + LV.999 + Pixel Tail ONLY in PixelStage;
        // clean modern card, cute diary note, or tactical HUD trace block in the other 4 themes!
        private UIElement BuildThoughtBox(string speaker, string meta, string body)
        {
            SkinStyleKind sk = Ui.CurrentKind;
            StackPanel boxBody = new StackPanel();
            DockPanel hdr = new DockPanel();
            if (sk == SkinStyleKind.PixelStage)
            {
                Image lvPlate = PixelArt.Icon("badgeLv999", 78, 13);
                DockPanel.SetDock(lvPlate, Dock.Right);
                hdr.Children.Add(lvPlate);
            }
            else
            {
                string badgeText = sk == SkinStyleKind.CyberTerminal ? "[TRACE.STEP]" : (sk == SkinStyleKind.AnimeDiary ? "✿ 思考便签" : "THINKING");
                Border chip = Ui.Chip(badgeText, sk == SkinStyleKind.AnimeDiary ? ThemeManager.Current.Primary : BandColors.ForTab("traces"));
                chip.Margin = new Thickness(0);
                DockPanel.SetDock(chip, Dock.Right);
                hdr.Children.Add(chip);
            }

            StackPanel spk = new StackPanel { Orientation = Orientation.Horizontal };
            if (sk == SkinStyleKind.PixelStage)
            {
                Image heart = PixelArt.Icon("heart", 13, 13);
                heart.Margin = new Thickness(0, 0, 7, 0);
                spk.Children.Add(heart);
            }
            else if (sk == SkinStyleKind.AnimeDiary)
            {
                spk.Children.Add(new TextBlock
                {
                    Text = "♡ ",
                    Foreground = ThemeManager.Brush(ThemeManager.Current.Primary),
                    FontWeight = FontWeights.Bold,
                    VerticalAlignment = VerticalAlignment.Center
                });
            }
            else if (sk == SkinStyleKind.CyberTerminal)
            {
                spk.Children.Add(new TextBlock
                {
                    Text = "// ",
                    FontFamily = Ui.MonoFont,
                    Foreground = ThemeManager.Brush(ThemeManager.Current.Primary),
                    FontWeight = FontWeights.Black,
                    VerticalAlignment = VerticalAlignment.Center
                });
            }
            else
            {
                Border dot = Ui.Lamp(BandColors.ForTab("traces"), 7);
                dot.Margin = new Thickness(0, 0, 7, 0);
                spk.Children.Add(dot);
            }
            TextBlock spkTxt = Ui.Text(speaker, 11.5, sk == SkinStyleKind.ModernGlass ? FontWeights.Bold : FontWeights.Black, "Bd.Text");
            if (sk == SkinStyleKind.PixelStage || sk == SkinStyleKind.CyberTerminal) spkTxt.FontFamily = Ui.MonoFont;
            spk.Children.Add(spkTxt);
            hdr.Children.Add(spk);

            Border hdrBar = new Border
            {
                Padding = new Thickness(12, 6, 12, 6),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Child = hdr
            };
            hdrBar.SetResourceReference(Border.BackgroundProperty, "Bd.DialogHdr");
            hdrBar.SetResourceReference(Border.BorderBrushProperty, "Bd.Border");
            boxBody.Children.Add(hdrBar);

            StackPanel inner = new StackPanel { Margin = new Thickness(12, 8, 12, 10) };
            TextBlock m = Ui.Muted(meta);
            m.FontFamily = Ui.MonoFont;
            m.Margin = new Thickness(0, 0, 0, 6);
            inner.Children.Add(m);
            TextBox content = new TextBox
            {
                Text = body ?? "",
                IsReadOnly = true,
                TextWrapping = TextWrapping.Wrap,
                BorderThickness = new Thickness(0),
                Background = Brushes.Transparent,
                Padding = new Thickness(0),
                FontFamily = sk == SkinStyleKind.AnimeDiary ? Ui.SansFont : Ui.MonoFont,
                FontSize = 12
            };
            content.SetResourceReference(TextBox.ForegroundProperty, "Bd.CodeText");
            inner.Children.Add(content);
            boxBody.Children.Add(inner);

            Color rimCol = sk == SkinStyleKind.PixelStage ? BandColors.Roselia : ThemeManager.Current.BorderStrong;
            Color gemCol = sk == SkinStyleKind.PixelStage ? BandColors.Popipa : BandColors.ForTab("traces");
            Grid framed = Ui.PixelFrame(boxBody, rimCol, gemCol, "Bd.Card2", new Thickness(0));
            StackPanel wrap = new StackPanel { Margin = new Thickness(0, 8, 0, 12) };
            wrap.Children.Add(framed);
            if (sk == SkinStyleKind.PixelStage)
            {
                Image tail = PixelArt.Icon("tail", 20, 12);
                tail.HorizontalAlignment = HorizontalAlignment.Right;
                tail.Margin = new Thickness(0, -2, 22, 0);
                wrap.Children.Add(tail);
            }
            return wrap;
        }
    }
}
