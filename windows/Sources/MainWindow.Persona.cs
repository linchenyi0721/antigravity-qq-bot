// Persona studio tab: persona.md editor with live token metrics + backup rollback list. C# 5 only.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AntigravityQQStudio
{
    public sealed partial class MainWindow
    {
        private TextBox _personaEditorBox;
        private Border _personaMetricsChip;
        private TextBlock _personaMetricsText;
        private StackPanel _personaBackupsPanel;

        private UIElement BuildPersonaTab()
        {
            Color band = BandColors.ForTab("persona");
            StackPanel page = new StackPanel();
            page.Children.Add(DualPageTitle("人设与说话性格", "人格设定工作室", "CHARACTER SHEET", band, "persona"));

            // Beginner 1-click Persona Starter Templates (Simple Mode)
            WrapPanel tplRow = Ui.Row();
            TextBlock tplLbl = Ui.Muted("不知道怎么写？一键套用性格模板再改改名字即可：");
            tplLbl.VerticalAlignment = VerticalAlignment.Center;
            tplLbl.Margin = new Thickness(0, 0, 8, 0);
            tplRow.Children.Add(tplLbl);
            Button tplAnon = Ui.SmallBtn("♪ 元气女高吉他手 (爱音风)", null);
            tplAnon.Click += async delegate { await ApplyPersonaPresetAsync("anon"); };
            tplRow.Children.Add(tplAnon);
            Button tplWarm = Ui.SmallBtn("★ 温柔日常群友", null);
            tplWarm.Click += async delegate { await ApplyPersonaPresetAsync("warm"); };
            tplRow.Children.Add(tplWarm);
            Button tplWitty = Ui.SmallBtn("◈ 傲娇吐槽役", null);
            tplWitty.Margin = new Thickness(0);
            tplWitty.Click += async delegate { await ApplyPersonaPresetAsync("witty"); };
            tplRow.Children.Add(tplWitty);
            Border tplWell = Ui.Well(tplRow);
            tplWell.Margin = new Thickness(0, 0, 4, 14);
            page.Children.Add(SimpleOnly(tplWell));

            StackPanel editor = new StackPanel();
            _personaEditorBox = Ui.Mono(480, false);
            _personaEditorBox.TextChanged += delegate { UpdatePersonaMetrics(); };
            editor.Children.Add(_personaEditorBox);
            WrapPanel bar = Ui.Row();
            bar.Margin = new Thickness(0, 12, 0, 0);
            Button save = DualIconBtn("pen", "保存人设（下一句立即生效）", "保存并热加载人格", "primary");
            save.Click += async delegate { await SavePersonaAsync(); };
            bar.Children.Add(save);
            Button reload = Ui.Btn("重新读取磁盘", null);
            reload.Click += async delegate { await LoadPersonaAsync(); };
            bar.Children.Add(reload);
            TextBlock tip = Ui.Muted("每次保存都会自动备份历史版本；直接写中文大白话即可。");
            RegisterDualText(tip, "已自动为你备份每次修改历史（切到「详细模式」可随时回滚旧版）。", "每次保存都会自动备份历史版本并退休旧对话以热生效；注释块不会消耗 Token。");
            tip.VerticalAlignment = VerticalAlignment.Center;
            bar.Children.Add(tip);
            editor.Children.Add(bar);

            _personaMetricsChip = ProOnly(Ui.ToneChip("0 字符 · ~0 tokens", "primary"));
            _personaMetricsText = _personaMetricsChip.Child as TextBlock;
            FrameworkElement left = DualCard(
                "机器人性格与背景描述（直接写中文大白话，保存立即生效）",
                "人格设定编辑器 (persona.md · 保存即热生效)",
                BandColors.Afterglow, editor, _personaMetricsChip);

            _personaBackupsPanel = new StackPanel();
            ScrollViewer bsv = Ui.Scroll(_personaBackupsPanel);
            bsv.MaxHeight = 560;
            FrameworkElement right = ProOnly(Ui.Card("历史版本备份 (一键回滚)", BandColors.Mujica, bsv, null));

            Grid cols = new Grid();
            cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
            _personaGapCol = new ColumnDefinition { Width = new GridLength(16) };
            _personaRightCol = new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) };
            cols.ColumnDefinitions.Add(_personaGapCol);
            cols.ColumnDefinitions.Add(_personaRightCol);
            Grid.SetColumn(left, 0);
            Grid.SetColumn(right, 2);
            cols.Children.Add(left);
            cols.Children.Add(right);

            page.Children.Add(cols);
            return Ui.Scroll(page);
        }

        private async Task ApplyPersonaPresetAsync(string kind)
        {
            string tpl = "";
            if (kind == "anon")
            {
                tpl = "# 角色设定：爱音\r\n- 身份：高中女子乐队的节奏吉他手，活泼开朗、带一点小虚荣又很会照顾群友气氛的元气少女。\r\n- 说话风格：自然口语化，像真实群友发微信/QQ一样简短（1~3句），偶尔用「♪」「☆」，绝不长篇大论说教或暴露自己是 AI。\r\n- 兴趣：弹吉他（最爱自己的冲浪绿电吉他）、追潮流穿搭、逛咖啡甜品店、和大家一起聊音乐与日常。";
            }
            else if (kind == "warm")
            {
                tpl = "# 角色设定：小星\r\n- 身份：群里温柔靠谱、记性很好的日常伙伴。\r\n- 说话风格：亲切自然、简短真诚，会认真倾听群友吐槽，偶尔温和接梗，不刷屏、不用客服腔。\r\n- 特长：帮大家查资料、总结重点、记住群友的喜好与约定。";
            }
            else
            {
                tpl = "# 角色设定：小凛\r\n- 身份：表面嘴硬傲娇、其实很关心群友的吐槽役损友。\r\n- 说话风格：犀利幽默、一针见血的短句吐槽，不刻意卖萌，被夸奖时会不好意思地转移话题。";
            }
            string cur = (_personaEditorBox.Text ?? "").Trim();
            if (!string.IsNullOrEmpty(cur))
            {
                if (!await ConfirmAsync("套用性格模板", "编辑器里已有内容，要用该性格模板替换当前编辑框内容吗？\n（替换后需点击「保存」才会正式生效，旧版也会自动备份）", "套用模板"))
                {
                    return;
                }
            }
            _personaEditorBox.Text = tpl;
            UpdatePersonaMetrics();
            ShowToast("已填入性格模板，改改名字后点击「保存人设」即可生效 ♪");
        }

        private void UpdatePersonaMetrics()
        {
            if (_personaMetricsText == null) return;
            string raw = _personaEditorBox.Text ?? "";
            string clean = Regex.Replace(raw, "<!--[\\s\\S]*?-->", "").Trim();
            _personaMetricsText.Text = clean.Length + " 有效字符 · ~" + (int)Math.Ceiling(clean.Length * 0.65) + " tokens";
        }

        private async Task LoadPersonaAsync()
        {
            try
            {
                Dictionary<string, object> res = await _client.RequestJsonAsync(_client.GatewayBase, "/api/persona", "GET", null, 5000);
                if (!BackendClient.GetBool(res, "ok", false)) return;
                if (!_personaEditorBox.IsKeyboardFocused)
                {
                    _personaEditorBox.Text = BackendClient.GetStr(res, "rawContent", BackendClient.GetStr(res, "content", ""));
                }
                UpdatePersonaMetrics();
                _personaBackupsPanel.Children.Clear();
                ArrayList backups = BackendClient.GetList(res, "backups");
                if (backups.Count == 0)
                {
                    _personaBackupsPanel.Children.Add(Ui.Muted("暂无历史备份（保存修改后自动生成）。"));
                    return;
                }
                for (int i = 0; i < backups.Count; i++)
                {
                    Dictionary<string, object> b = backups[i] as Dictionary<string, object>;
                    if (b == null) continue;
                    string name = BackendClient.GetStr(b, "name", "");
                    StackPanel sp = new StackPanel();
                    TextBlock nm = Ui.Text("♪ " + name, 12, FontWeights.Bold, "Bd.Text");
                    sp.Children.Add(nm);
                    DockPanel row = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
                    Button load = Ui.SmallBtn("加载到编辑器", null);
                    load.Margin = new Thickness(0);
                    string captured = name;
                    load.Click += async delegate { await LoadPersonaBackupAsync(captured); };
                    DockPanel.SetDock(load, Dock.Right);
                    row.Children.Add(load);
                    row.Children.Add(Ui.Muted(BackendClient.GetStr(b, "size", "0") + " bytes"));
                    sp.Children.Add(row);
                    _personaBackupsPanel.Children.Add(Ui.Well(sp));
                }
            }
            catch { }
        }

        private async Task SavePersonaAsync()
        {
            try
            {
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["content"] = _personaEditorBox.Text;
                Dictionary<string, object> r = await _client.RequestJsonAsync(_client.GatewayBase, "/api/persona", "POST", body, 6000);
                ShowToast(BackendClient.GetBool(r, "ok", false) ? "persona.md 已保存，下一轮自动热加载生效 ★" : ("保存人设失败: " + BackendClient.GetStr(r, "error", "")));
                await LoadPersonaAsync();
            }
            catch (Exception ex)
            {
                ShowToast("保存人设失败: " + ex.Message);
            }
        }

        private async Task LoadPersonaBackupAsync(string name)
        {
            try
            {
                Dictionary<string, object> res = await _client.RequestJsonAsync(_client.GatewayBase, "/api/persona/backup?name=" + Uri.EscapeDataString(name), "GET", null, 5000);
                if (res.ContainsKey("content") && res["content"] != null)
                {
                    _personaEditorBox.Text = res["content"].ToString();
                    ShowToast("已载入备份 " + name + "，点击「保存并热加载人格」生效");
                }
            }
            catch (Exception ex)
            {
                ShowToast("载入备份失败: " + ex.Message);
            }
        }
    }
}
