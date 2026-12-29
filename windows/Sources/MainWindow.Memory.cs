// Memory tab: full parity with the WebUI — 5 sub-panels (core blocks, bi-temporal facts with
// single-fact forget, member profile editor, affinity +/- & form, slang CRUD) + recall debugger.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AntigravityQQStudio
{
    public sealed partial class MainWindow
    {
        private UIElement _memoryView;
        private readonly Dictionary<string, UIElement> _memPanes = new Dictionary<string, UIElement>();
        private readonly Dictionary<string, Button> _memTabs = new Dictionary<string, Button>();

        private TextBox _coreGroupBox;
        private TextBox _coreNotesBox;
        private TextBlock _coreGroupCap;
        private TextBlock _coreNotesCap;
        private PenlightBar _coreGroupBar;
        private PenlightBar _coreNotesBar;

        private CheckBox _showHistFactsChk;
        private Border _addFactForm;
        private TextBox _newFactEntity;
        private ComboBox _newFactKind;
        private TextBox _newFactSalience;
        private TextBox _newFactSupersede;
        private TextBox _newFactContent;
        private StackPanel _factsPanel;

        private UniformGridCompat _membersGrid;
        private UniformGridCompat _affinityGrid;
        private TextBox _affUserId, _affName, _affRelation, _affMood, _affScore;
        private UniformGridCompat _slangGrid;
        private TextBox _slangTerm, _slangMeaning;

        private TextBox _recallQueryBox;
        private CheckBox _recallRawChk;
        private CheckBox _recallHistChk;
        private TextBox _recallResultBox;
        private ArrayList _lastFactsData;

        private UIElement BuildMemoryTab()
        {
            Color band = BandColors.ForTab("memory");
            StackPanel page = new StackPanel();
            page.Children.Add(DualPageTitle("记忆与群友好感度", "四层记忆管理", "MEMORY CARTRIDGE", band, "memory"));
            page.Children.Add(BuildSubTabs(
                new string[] { "core", "facts", "members", "affinity", "slang", "recall" },
                new string[] { "★ 群印象笔记", "◆ 记住的事", "♪ 认识的群友", "♥ 好感度", "◈ 群黑话", "▶ 召回调试" },
                band, _memTabs,
                delegate(string key)
                {
                    foreach (KeyValuePair<string, UIElement> kv in _memPanes) kv.Value.Visibility = kv.Key == key ? Visibility.Visible : Visibility.Collapsed;
                }));
            if (_memTabs.ContainsKey("recall")) ProOnly(_memTabs["recall"]);

            _memPanes["core"] = BuildCorePane();
            _memPanes["facts"] = BuildFactsPane();
            _memPanes["members"] = BuildMembersPane();
            _memPanes["affinity"] = BuildAffinityPane();
            _memPanes["slang"] = BuildSlangPane();
            _memPanes["recall"] = BuildRecallPane();
            foreach (KeyValuePair<string, UIElement> kv in _memPanes)
            {
                kv.Value.Visibility = kv.Key == "core" ? Visibility.Visible : Visibility.Collapsed;
                page.Children.Add(kv.Value);
            }
            _memoryView = Ui.Scroll(page);
            return _memoryView;
        }

        private UIElement BuildCorePane()
        {
            StackPanel wrap = new StackPanel();
            TextBlock tip = Ui.Muted("提示：机器人平时会自动记住聊天内容；你也可以在这里直接用中文写下希望她一直记住的群背景或近期备忘。");
            tip.Margin = new Thickness(0, 0, 0, 10);
            wrap.Children.Add(SimpleOnly(tip));

            StackPanel g = new StackPanel();
            _coreGroupCap = Ui.Muted("0 / 1200 字符");
            _coreGroupBar = new PenlightBar();
            _coreGroupBox = Ui.Mono(170, false);
            Button saveG = DualBtn("保存群背景印象", "保存 group_core", "primary");
            saveG.HorizontalAlignment = HorizontalAlignment.Left;
            saveG.Margin = new Thickness(0, 10, 0, 0);
            saveG.Click += async delegate { await SaveCoreBlockAsync("group_core", _coreGroupBox.Text); };
            g.Children.Add(_coreGroupCap);
            g.Children.Add(_coreGroupBar);
            g.Children.Add(_coreGroupBox);
            g.Children.Add(saveG);
            FrameworkElement c1 = DualCard("长期群背景印象（希望她一直记住的群设定）", "Tier 1A · group_core (群核心记忆 · 硬上限)", BandColors.Pasupare, g, null);

            StackPanel n = new StackPanel();
            _coreNotesCap = Ui.Muted("0 / 500 字符");
            _coreNotesBar = new PenlightBar();
            _coreNotesBox = Ui.Mono(170, false);
            Button saveN = DualBtn("保存近期备忘", "保存 working_notes", "primary");
            saveN.HorizontalAlignment = HorizontalAlignment.Left;
            saveN.Margin = new Thickness(0, 10, 0, 0);
            saveN.Click += async delegate { await SaveCoreBlockAsync("working_notes", _coreNotesBox.Text); };
            n.Children.Add(_coreNotesCap);
            n.Children.Add(_coreNotesBar);
            n.Children.Add(_coreNotesBox);
            n.Children.Add(saveN);
            FrameworkElement c2 = DualCard("近期小备忘（临时记事，随时更新）", "Tier 1B · working_notes (短期工作备忘)", BandColors.Ras, n, null);
            wrap.Children.Add(Ui.Columns(c1, c2, 1, 1));
            return wrap;
        }

        private UIElement BuildFactsPane()
        {
            StackPanel body = new StackPanel();
            _addFactForm = new Border { CornerRadius = new CornerRadius(0), BorderThickness = new Thickness(2), Padding = new Thickness(12), Margin = new Thickness(0, 0, 0, 12), Visibility = Visibility.Collapsed };
            _addFactForm.SetResourceReference(Border.BackgroundProperty, "Bd.Card2");
            _addFactForm.SetResourceReference(Border.BorderBrushProperty, "Bd.BorderStrong");
            StackPanel form = new StackPanel();
            WrapPanel r1 = Ui.Row();
            _newFactEntity = Ui.Input("", 280);
            _newFactKind = Ui.Combo(140, false, new string[] { "fact", "preference", "event", "impression", "relationship", "episode" });
            _newFactKind.SelectedIndex = 0;
            _newFactSalience = Ui.Input("0.8", 80);
            _newFactSupersede = Ui.Input("", 170);
            r1.Children.Add(Ui.Field("entity_id (留空=当前会话)", _newFactEntity));
            r1.Children.Add(Ui.Field("类型 kind", _newFactKind));
            r1.Children.Add(Ui.Field("权重 salience", _newFactSalience));
            r1.Children.Add(Ui.Field("可选: 替代旧事实 ID", _newFactSupersede));
            form.Children.Add(ProOnly(r1));

            TextBlock simpleHint = Ui.Muted("写下一句想让机器人记住的事（例如：群主最喜欢喝冰美式）：");
            simpleHint.Margin = new Thickness(0, 0, 0, 6);
            form.Children.Add(SimpleOnly(simpleHint));
            DockPanel r2 = new DockPanel();
            Button submit = DualBtn("添加记忆", "写入事实", "primary");
            submit.Margin = new Thickness(8, 0, 0, 0);
            submit.Click += async delegate { await AddManualFactAsync(); };
            DockPanel.SetDock(submit, Dock.Right);
            r2.Children.Add(submit);
            _newFactContent = Ui.Input("", 0);
            r2.Children.Add(_newFactContent);
            form.Children.Add(r2);
            _addFactForm.Child = form;
            body.Children.Add(_addFactForm);

            _factsPanel = new StackPanel();
            body.Children.Add(_factsPanel);

            StackPanel hdr = new StackPanel { Orientation = Orientation.Horizontal };
            _showHistFactsChk = new CheckBox { Content = "显示已替代历史", IsChecked = true, Margin = new Thickness(0, 0, 10, 0) };
            _showHistFactsChk.Checked += async delegate { await LoadMemoryOverviewAsync(false); };
            _showHistFactsChk.Unchecked += async delegate { await LoadMemoryOverviewAsync(false); };
            hdr.Children.Add(ProOnly(_showHistFactsChk));
            Button toggle = DualBtn("+ 添加一条记忆", "+ 手动新增事实", null);
            toggle.Padding = new Thickness(9, 3, 9, 3);
            toggle.FontSize = 11.5;
            toggle.Margin = new Thickness(0);
            toggle.Click += delegate { _addFactForm.Visibility = _addFactForm.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible; };
            hdr.Children.Add(toggle);
            return DualCard("机器人记住的事情（写错了可点右侧「遗忘」删掉）", "Tier 2 · 双时态原子事实库 (Mem0 + Graphiti)", BandColors.Roselia, body, hdr);
        }

        private UIElement BuildMembersPane()
        {
            _membersGrid = new UniformGridCompat(2);
            return DualCard("认识的群友印象卡（记录每位群友的特点与称呼）", "群友画像卡 (仅对当前活跃发言者按需注入，节省 Token)", BandColors.Morfonica, _membersGrid, null);
        }

        private UIElement BuildAffinityPane()
        {
            StackPanel body = new StackPanel();
            WrapPanel form = Ui.Row();
            _affUserId = Ui.Input("", 120);
            _affName = Ui.Input("", 120);
            _affRelation = Ui.Input("", 160);
            _affMood = Ui.Input("", 120);
            _affScore = Ui.Input("", 80);
            form.Children.Add(Ui.Field("QQ 号", _affUserId));
            form.Children.Add(Ui.Field("昵称 (可选)", _affName));
            form.Children.Add(Ui.Field("关系标签 (如好友/搭档)", _affRelation));
            form.Children.Add(Ui.Field("当前情绪", _affMood));
            form.Children.Add(Ui.Field("分数 0-100", _affScore));
            Button save = Ui.Btn("保存设定", "primary");
            save.VerticalAlignment = VerticalAlignment.Bottom;
            save.Margin = new Thickness(0, 0, 0, 10);
            save.Click += async delegate { await SaveAffinityFormAsync(); };
            form.Children.Add(save);
            body.Children.Add(Ui.Well(form));
            _affinityGrid = new UniformGridCompat(2);
            _affinityGrid.Margin = new Thickness(0, 6, 0, 0);
            body.Children.Add(_affinityGrid);
            return Ui.Card("好感度与关系状态 (Affinity · 0-100 · AI 对话时自动小幅更新)", BandColors.Popipa, body, null);
        }

        private UIElement BuildSlangPane()
        {
            StackPanel body = new StackPanel();
            DockPanel form = new DockPanel();
            Button add = Ui.Btn("+ 新增黑话", "primary");
            add.VerticalAlignment = VerticalAlignment.Bottom;
            add.Margin = new Thickness(0, 0, 0, 10);
            add.Click += async delegate { await SubmitSlangAsync(); };
            DockPanel.SetDock(add, Dock.Right);
            form.Children.Add(add);
            _slangTerm = Ui.Input("", 200);
            FrameworkElement f1 = Ui.Field("黑话 / 简称（如：开黑、约饭）", _slangTerm);
            DockPanel.SetDock(f1, Dock.Left);
            form.Children.Add(f1);
            _slangMeaning = Ui.Input("", 0);
            form.Children.Add(Ui.Field("释义与用法说明", _slangMeaning));
            body.Children.Add(Ui.Well(form));
            _slangGrid = new UniformGridCompat(2);
            _slangGrid.Margin = new Thickness(0, 6, 0, 0);
            body.Children.Add(_slangGrid);
            return Ui.Card("群黑话与圈内梗词典 (按文本命中自动按需注入，不占常驻 Token)", BandColors.Hhw, body, null);
        }

        private UIElement BuildRecallPane()
        {
            StackPanel body = new StackPanel();
            DockPanel row = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            StackPanel right = new StackPanel { Orientation = Orientation.Horizontal };
            _recallRawChk = new CheckBox { Content = "含原始聊天", IsChecked = true, Margin = new Thickness(10, 0, 10, 0) };
            _recallHistChk = new CheckBox { Content = "含历史替代", Margin = new Thickness(0, 0, 10, 0) };
            Button go = Ui.Btn("立即召回", "primary");
            go.Margin = new Thickness(0);
            go.Click += async delegate { await RunMemoryRecallAsync(); };
            right.Children.Add(_recallRawChk);
            right.Children.Add(_recallHistChk);
            right.Children.Add(go);
            DockPanel.SetDock(right, Dock.Right);
            row.Children.Add(right);
            _recallQueryBox = Ui.Input("", 0);
            _recallQueryBox.ToolTip = "输入中文关键词或问题（如：火锅、电子工程、猫、某位群友）";
            row.Children.Add(_recallQueryBox);
            body.Children.Add(row);
            _recallResultBox = Ui.Mono(0, true);
            _recallResultBox.Height = 380;
            _recallResultBox.Text = "输入查询词测试混合召回...";
            body.Children.Add(_recallResultBox);
            return Ui.Card("混合认知召回调试 (CJK FTS5 + 语义向量 + 时间衰减)", BandColors.Ras, body, null);
        }

        // ---------------- data ----------------
        private async Task LoadMemoryOverviewAsync(bool fromPoll)
        {
            if (fromPoll && _memoryView != null && _memoryView.IsKeyboardFocusWithin) return;
            try
            {
                bool showHist = _showHistFactsChk == null || _showHistFactsChk.IsChecked == true;
                string ck = Uri.EscapeDataString(GetSelectedChatKey());
                Dictionary<string, object> res = await _client.RequestJsonAsync(_client.GatewayBase, "/api/memory/overview?chatKey=" + ck + "&includeHistorical=" + (showHist ? "1" : "0"), "GET", null, 5000);
                string resolvedCk = BackendClient.GetStr(res, "chatKey", "");
                if (!string.IsNullOrEmpty(resolvedCk) && GetSelectedChatKey() == "group:123456789" && resolvedCk != "group:123456789")
                {
                    SetSelectedChatKey(resolvedCk);
                }

                Dictionary<string, object> cb = BackendClient.GetObj(res, "coreBlocks");
                Dictionary<string, object> gc = BackendClient.GetObj(cb, "group_core");
                Dictionary<string, object> wn = BackendClient.GetObj(cb, "working_notes");
                if (!_coreGroupBox.IsKeyboardFocused) _coreGroupBox.Text = BackendClient.GetStr(gc, "content", "");
                if (!_coreNotesBox.IsKeyboardFocused) _coreNotesBox.Text = BackendClient.GetStr(wn, "content", "");
                int gcChars = BackendClient.GetInt(gc, "chars", 0), gcMax = BackendClient.GetInt(gc, "maxChars", 1200);
                int wnChars = BackendClient.GetInt(wn, "chars", 0), wnMax = BackendClient.GetInt(wn, "maxChars", 500);
                _coreGroupCap.Text = gcChars + " / " + gcMax + " 字符";
                _coreNotesCap.Text = wnChars + " / " + wnMax + " 字符";
                _coreGroupBar.SetPercent(Pct(gcChars, Math.Max(1, gcMax)));
                _coreNotesBar.SetPercent(Pct(wnChars, Math.Max(1, wnMax)));

                RenderFacts(BackendClient.GetList(res, "facts"));
                RenderAffinities(BackendClient.GetList(res, "affinities"));
                RenderSlang(BackendClient.GetList(res, "slang"));
                if (!(fromPoll && _membersGrid.IsKeyboardFocusWithin)) RenderMembers(BackendClient.GetList(res, "members"));
            }
            catch { }
        }

        private void RenderFacts(ArrayList facts)
        {
            _lastFactsData = facts;
            _factsPanel.Children.Clear();
            if (facts == null || facts.Count == 0)
            {
                _factsPanel.Children.Add(Ui.Muted("暂无长期事实记录。平时多聊几句会自动记住，也可点击右上角「+ 添加一条记忆」。"));
                return;
            }
            int rendered = 0;
            for (int i = 0; i < facts.Count; i++)
            {
                Dictionary<string, object> f = facts[i] as Dictionary<string, object>;
                if (f == null) continue;
                bool hist = f.ContainsKey("validUntilMs") && f["validUntilMs"] != null;
                if (_isSimpleMode && hist) continue;
                rendered++;
                string id = BackendClient.GetStr(f, "id", "");
                StackPanel sp = new StackPanel();
                DockPanel top = new DockPanel();
                if (!hist)
                {
                    Button forget = Ui.SmallBtn("遗忘", "danger");
                    forget.Margin = new Thickness(8, 0, 0, 0);
                    string capturedId = id;
                    forget.Click += async delegate { await ForgetFactAsync(capturedId); };
                    DockPanel.SetDock(forget, Dock.Right);
                    top.Children.Add(forget);
                }
                WrapPanel chips = Ui.Row();
                if (_isSimpleMode)
                {
                    chips.Children.Add(Ui.ToneChip("★ 记住的事", "primary"));
                }
                else
                {
                    chips.Children.Add(Ui.ToneChip(BackendClient.GetStr(f, "kind", "fact"), "info"));
                    chips.Children.Add(Ui.ToneChip(BackendClient.GetStr(f, "entityId", "group"), "good"));
                    chips.Children.Add(hist ? Ui.ToneChip("已替代 → " + BackendClient.GetStr(f, "supersededBy", "forgotten"), "bad") : Ui.ToneChip("有效", "primary"));
                    chips.Children.Add(Ui.Muted("ID: " + id + " · 权重 " + BackendClient.GetStr(f, "salience", "-") + " · 召回 " + BackendClient.GetInt(f, "accessCount", 0) + " 次"));
                }
                top.Children.Add(chips);
                sp.Children.Add(top);
                TextBlock content = Ui.Text(BackendClient.GetStr(f, "content", ""), 12.5, FontWeights.Normal, "Bd.Text");
                content.Margin = new Thickness(0, 6, 0, 0);
                sp.Children.Add(content);
                Border well = Ui.Well(sp);
                if (hist) well.Opacity = 0.6;
                _factsPanel.Children.Add(well);
            }
            if (rendered == 0)
            {
                _factsPanel.Children.Add(Ui.Muted("暂无有效记忆记录。点击右上角「+ 添加一条记忆」即可补充。"));
            }
        }

        private void RenderAffinities(ArrayList list)
        {
            _affinityGrid.ClearAll();
            if (list.Count == 0)
            {
                _affinityGrid.AddChild(Ui.Muted("暂无好感度记录。"));
                return;
            }
            for (int i = 0; i < list.Count; i++)
            {
                Dictionary<string, object> a = list[i] as Dictionary<string, object>;
                if (a == null) continue;
                string uid = BackendClient.GetStr(a, "userId", "");
                string name = BackendClient.GetStr(a, "displayName", "成员");
                double score = BackendClient.GetDouble(a, "score", 50);
                StackPanel sp = new StackPanel();
                DockPanel top = new DockPanel();
                TextBlock sc = Ui.Text(Math.Round(score).ToString(CultureInfo.InvariantCulture), 20, FontWeights.Black, "Bd.Primary");
                DockPanel.SetDock(sc, Dock.Right);
                top.Children.Add(sc);
                StackPanel who = new StackPanel { Orientation = Orientation.Horizontal };
                who.Children.Add(Ui.Avatar(name, BandColors.ForKey(uid), 34));
                StackPanel nameCol = new StackPanel();
                TextBlock nm = Ui.Text(name + "  (u" + uid + ")", 12.5, FontWeights.Black, "Bd.Text");
                nm.TextWrapping = TextWrapping.NoWrap;
                nameCol.Children.Add(nm);
                nameCol.Children.Add(Ui.Stars(score));
                who.Children.Add(nameCol);
                top.Children.Add(who);
                sp.Children.Add(top);
                WrapPanel chips = Ui.Row();
                chips.Margin = new Thickness(0, 8, 0, 0);
                chips.Children.Add(Ui.ToneChip(BackendClient.GetStr(a, "stage", "亲近"), "primary"));
                string rel = BackendClient.GetStr(a, "relationLabel", "");
                if (!string.IsNullOrEmpty(rel)) chips.Children.Add(Ui.ToneChip(rel, "info"));
                chips.Children.Add(Ui.ToneChip("情绪:" + BackendClient.GetStr(a, "mood", "平静"), "warn"));
                sp.Children.Add(chips);
                PenlightBar bar = new PenlightBar();
                bar.SetPercent(score);
                sp.Children.Add(bar);
                DockPanel foot = new DockPanel();
                StackPanel btns = new StackPanel { Orientation = Orientation.Horizontal };
                Button minus = Ui.SmallBtn("-5", null);
                Button plus = Ui.SmallBtn("+5", "primary");
                plus.Margin = new Thickness(0);
                string capturedUid = uid;
                minus.Click += async delegate { await AdjustAffinityAsync(capturedUid, -5); };
                plus.Click += async delegate { await AdjustAffinityAsync(capturedUid, 5); };
                btns.Children.Add(minus);
                btns.Children.Add(plus);
                DockPanel.SetDock(btns, Dock.Right);
                foot.Children.Add(btns);
                string reason = BackendClient.GetStr(a, "lastReason", "");
                foot.Children.Add(Ui.Muted("互动 " + BackendClient.GetInt(a, "interactionCount", 0) + " 次" + (string.IsNullOrEmpty(reason) ? "" : " · " + reason)));
                sp.Children.Add(foot);
                Border card = Ui.Well(sp);
                card.Margin = new Thickness(0, 0, 10, 10);
                card.Padding = new Thickness(13);
                _affinityGrid.AddChild(card);
            }
        }

        private void RenderSlang(ArrayList list)
        {
            _slangGrid.ClearAll();
            if (list.Count == 0)
            {
                _slangGrid.AddChild(Ui.Muted("暂无群黑话记录。"));
                return;
            }
            for (int i = 0; i < list.Count; i++)
            {
                Dictionary<string, object> s = list[i] as Dictionary<string, object>;
                if (s == null) continue;
                string term = BackendClient.GetStr(s, "term", "");
                StackPanel sp = new StackPanel();
                DockPanel top = new DockPanel();
                Button del = Ui.SmallBtn("删除", "danger");
                del.Margin = new Thickness(8, 0, 0, 0);
                string capturedTerm = term;
                del.Click += async delegate { await DeleteSlangAsync(capturedTerm); };
                DockPanel.SetDock(del, Dock.Right);
                top.Children.Add(del);
                top.Children.Add(Ui.Text("◈ " + term, 13, FontWeights.Black, "Bd.Text"));
                sp.Children.Add(top);
                TextBlock meaning = Ui.Muted(BackendClient.GetStr(s, "meaning", ""));
                meaning.Margin = new Thickness(0, 6, 0, 0);
                sp.Children.Add(meaning);
                Border card = Ui.Well(sp);
                card.Margin = new Thickness(0, 0, 10, 10);
                _slangGrid.AddChild(card);
            }
        }

        private void RenderMembers(ArrayList list)
        {
            _membersGrid.ClearAll();
            if (list.Count == 0)
            {
                _membersGrid.AddChild(Ui.Muted("暂未观察到群成员。"));
                return;
            }
            for (int i = 0; i < list.Count; i++)
            {
                Dictionary<string, object> m = list[i] as Dictionary<string, object>;
                if (m == null) continue;
                string uid = BackendClient.GetStr(m, "userId", "");
                string name = BackendClient.GetStr(m, "displayName", "群友");
                StackPanel sp = new StackPanel();
                Border topStrip = new Border { Height = 4, CornerRadius = new CornerRadius(2), Margin = new Thickness(0, 0, 0, 10) };
                topStrip.SetResourceReference(Border.BackgroundProperty, "Bd.BandStrip");
                sp.Children.Add(topStrip);
                DockPanel top = new DockPanel();
                Border cnt = Ui.ToneChip("消息 " + BackendClient.GetInt(m, "msgCount", 0), "primary");
                DockPanel.SetDock(cnt, Dock.Right);
                top.Children.Add(cnt);
                StackPanel who = new StackPanel { Orientation = Orientation.Horizontal };
                who.Children.Add(Ui.Avatar(name, BandColors.ForKey(uid), 34));
                TextBlock nm = Ui.Text(name + "  (u" + uid + ")", 12.5, FontWeights.Black, "Bd.Text");
                nm.TextWrapping = TextWrapping.NoWrap;
                who.Children.Add(nm);
                top.Children.Add(who);
                sp.Children.Add(top);
                TextBox card = Ui.Mono(80, false);
                card.Text = BackendClient.GetStr(m, "cardText", "");
                card.Margin = new Thickness(0, 8, 0, 8);
                card.ToolTip = "编写该群友的紧凑画像卡（<=240字）";
                sp.Children.Add(card);
                Button save = Ui.SmallBtn("保存画像", "primary");
                save.HorizontalAlignment = HorizontalAlignment.Left;
                string capturedUid = uid, capturedName = name;
                save.Click += async delegate { await SaveMemberCardAsync(capturedUid, capturedName, card.Text); };
                sp.Children.Add(save);
                Border well = Ui.Well(sp);
                well.Margin = new Thickness(0, 0, 10, 10);
                well.Padding = new Thickness(13);
                _membersGrid.AddChild(well);
            }
        }

        private async Task<Dictionary<string, object>> MutateAsync(Dictionary<string, object> body)
        {
            body["chat_key"] = GetSelectedChatKey();
            return await _client.RequestJsonAsync(_client.GatewayBase, "/api/memory/mutate", "POST", body, 6000);
        }

        private static string ErrOf(Dictionary<string, object> r)
        {
            return BackendClient.GetStr(r, "error", BackendClient.GetStr(r, "message", "未知错误"));
        }

        private async Task SaveCoreBlockAsync(string block, string content)
        {
            try
            {
                Dictionary<string, object> b = new Dictionary<string, object>();
                b["action"] = "set_core_block";
                b["block_name"] = block;
                b["mode"] = "replace";
                b["content"] = content ?? "";
                Dictionary<string, object> r = await MutateAsync(b);
                ShowToast(BackendClient.GetBool(r, "ok", false) ? ("已保存 " + block) : ("保存失败: " + ErrOf(r)));
                await LoadMemoryOverviewAsync(false);
            }
            catch (Exception ex)
            {
                ShowToast("保存失败: " + ex.Message);
            }
        }

        private async Task AddManualFactAsync()
        {
            string txt = (_newFactContent.Text ?? "").Trim();
            if (string.IsNullOrEmpty(txt)) { ShowToast("请先输入事实内容"); return; }
            try
            {
                double sal = 0.8;
                double.TryParse((_newFactSalience.Text ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out sal);
                if (sal <= 0) sal = 0.8;
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["action"] = "upsert_fact";
                string ent = (_newFactEntity.Text ?? "").Trim();
                body["entity_id"] = string.IsNullOrEmpty(ent) ? GetSelectedChatKey() : ent;
                body["kind"] = _newFactKind.SelectedItem != null ? _newFactKind.SelectedItem.ToString() : "fact";
                body["salience"] = Math.Min(1.0, sal);
                string sup = (_newFactSupersede.Text ?? "").Trim();
                if (!string.IsNullOrEmpty(sup)) body["supersede_id"] = sup;
                body["content"] = txt;
                Dictionary<string, object> r = await MutateAsync(body);
                if (BackendClient.GetBool(r, "ok", false))
                {
                    _newFactContent.Text = "";
                    ShowToast("已写入事实 (" + BackendClient.GetStr(r, "action", "ok") + ")");
                    await LoadMemoryOverviewAsync(false);
                }
                else ShowToast("写入失败: " + ErrOf(r));
            }
            catch (Exception ex)
            {
                ShowToast("写入失败: " + ex.Message);
            }
        }

        private async Task ForgetFactAsync(string id)
        {
            if (!await ConfirmAsync("遗忘这条记忆", "将事实 " + id + " 标记为历史失效？\n（双时态保留，不会物理删除）", "遗忘")) return;
            try
            {
                Dictionary<string, object> b = new Dictionary<string, object>();
                b["action"] = "forget_fact";
                b["memory_id"] = id;
                Dictionary<string, object> r = await MutateAsync(b);
                ShowToast(BackendClient.GetBool(r, "ok", false) ? "已将事实标记为历史失效" : ("操作失败: " + ErrOf(r)));
                await LoadMemoryOverviewAsync(false);
            }
            catch (Exception ex)
            {
                ShowToast("操作失败: " + ex.Message);
            }
        }

        private async Task SaveMemberCardAsync(string uid, string name, string content)
        {
            try
            {
                Dictionary<string, object> b = new Dictionary<string, object>();
                b["action"] = "set_speaker_card";
                b["user_id"] = uid;
                b["display_name"] = name;
                b["content"] = content ?? "";
                Dictionary<string, object> r = await MutateAsync(b);
                ShowToast(BackendClient.GetBool(r, "ok", false) ? "已更新群友画像" : ("保存失败: " + ErrOf(r)));
                await LoadMemoryOverviewAsync(false);
            }
            catch (Exception ex)
            {
                ShowToast("保存失败: " + ex.Message);
            }
        }

        private async Task AdjustAffinityAsync(string uid, int delta)
        {
            try
            {
                Dictionary<string, object> b = new Dictionary<string, object>();
                b["action"] = "set_affinity";
                b["user_id"] = uid;
                b["delta"] = delta;
                b["reason"] = "桌面端快捷调整";
                Dictionary<string, object> r = await MutateAsync(b);
                ShowToast(BackendClient.GetBool(r, "ok", false) ? ("已调整好感度 (" + (delta > 0 ? "+" : "") + delta + ")") : ("调整失败: " + ErrOf(r)));
                await LoadMemoryOverviewAsync(false);
            }
            catch (Exception ex)
            {
                ShowToast("调整失败: " + ex.Message);
            }
        }

        private async Task SaveAffinityFormAsync()
        {
            string uid = (_affUserId.Text ?? "").Trim();
            if (string.IsNullOrEmpty(uid)) { ShowToast("请先输入 QQ 号"); return; }
            try
            {
                Dictionary<string, object> b = new Dictionary<string, object>();
                b["action"] = "set_affinity";
                b["user_id"] = uid;
                if (!string.IsNullOrEmpty(_affName.Text.Trim())) b["display_name"] = _affName.Text.Trim();
                if (!string.IsNullOrEmpty(_affRelation.Text.Trim())) b["relation_label"] = _affRelation.Text.Trim();
                if (!string.IsNullOrEmpty(_affMood.Text.Trim())) b["mood"] = _affMood.Text.Trim();
                double score;
                if (double.TryParse(_affScore.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out score)) b["set_score"] = Math.Max(0, Math.Min(100, score));
                b["reason"] = "桌面端手动设定";
                Dictionary<string, object> r = await MutateAsync(b);
                ShowToast(BackendClient.GetBool(r, "ok", false) ? "已保存好感度设定" : ("保存失败: " + ErrOf(r)));
                await LoadMemoryOverviewAsync(false);
            }
            catch (Exception ex)
            {
                ShowToast("保存失败: " + ex.Message);
            }
        }

        private async Task SubmitSlangAsync()
        {
            string term = (_slangTerm.Text ?? "").Trim();
            string meaning = (_slangMeaning.Text ?? "").Trim();
            if (string.IsNullOrEmpty(term) || string.IsNullOrEmpty(meaning)) { ShowToast("请填写黑话词条和释义"); return; }
            try
            {
                Dictionary<string, object> b = new Dictionary<string, object>();
                b["action"] = "upsert_slang";
                b["term"] = term;
                b["meaning"] = meaning;
                Dictionary<string, object> r = await MutateAsync(b);
                if (BackendClient.GetBool(r, "ok", false))
                {
                    _slangTerm.Text = "";
                    _slangMeaning.Text = "";
                    ShowToast("已保存黑话: " + term);
                    await LoadMemoryOverviewAsync(false);
                }
                else ShowToast("保存失败: " + ErrOf(r));
            }
            catch (Exception ex)
            {
                ShowToast("保存失败: " + ex.Message);
            }
        }

        private async Task DeleteSlangAsync(string term)
        {
            if (!await ConfirmAsync("删除黑话", "确定删除黑话「" + term + "」吗？", "删除")) return;
            try
            {
                Dictionary<string, object> b = new Dictionary<string, object>();
                b["action"] = "delete_slang";
                b["term"] = term;
                Dictionary<string, object> r = await MutateAsync(b);
                ShowToast(BackendClient.GetBool(r, "ok", false) ? ("已删除黑话: " + term) : ("删除失败: " + ErrOf(r)));
                await LoadMemoryOverviewAsync(false);
            }
            catch (Exception ex)
            {
                ShowToast("删除失败: " + ex.Message);
            }
        }

        private async Task RunMemoryRecallAsync()
        {
            try
            {
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["chat_key"] = GetSelectedChatKey();
                body["query"] = (_recallQueryBox.Text ?? "").Trim();
                body["include_raw_messages"] = _recallRawChk.IsChecked == true;
                body["include_historical"] = _recallHistChk.IsChecked == true;
                body["limit"] = 8;
                Dictionary<string, object> res = await _client.RequestJsonAsync(_client.GatewayBase, "/api/memory/recall", "POST", body, 6000);
                _recallResultBox.Text = BackendClient.PrettyJson(res);
            }
            catch (Exception ex)
            {
                _recallResultBox.Text = "召回失败: " + ex.Message;
            }
        }
    }
}
