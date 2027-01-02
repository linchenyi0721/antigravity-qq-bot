// Simulator tab: 0-token context assembly preview with chat bubbles + collapsible sections.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AntigravityQQStudio
{
    public sealed partial class MainWindow
    {
        private TextBox _simUserBox;
        private TextBox _simSenderBox;
        private TextBox _simInputBox;
        private CheckBox _simAtSelfChk;
        private StackPanel _simOutput;

        private UIElement BuildSimulatorTab()
        {
            Color band = BandColors.ForTab("simulator");
            StackPanel page = new StackPanel();
            page.Children.Add(Ui.PageTitle("上下文沙盒调试", "REHEARSAL ROOM", band, "simulator"));

            StackPanel body = new StackPanel();
            WrapPanel r1 = Ui.Row();
            _simUserBox = Ui.Input("10001", 140);
            _simSenderBox = Ui.Input("测试群友", 150);
            r1.Children.Add(Ui.Field("模拟发言者 QQ", _simUserBox));
            r1.Children.Add(Ui.Field("发言者昵称", _simSenderBox));
            _simAtSelfChk = new CheckBox { Content = "@ 机器人（模拟直接点名 / 预览独立任务分流）", IsChecked = true, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(6, 0, 0, 8) };
            r1.Children.Add(_simAtSelfChk);
            body.Children.Add(r1);
            _simInputBox = Ui.Input("周末去哪聚餐比较好？", 0);
            body.Children.Add(Ui.Field("模拟群消息（例如：@你 你觉得电子工程和音乐有什么共同点？）", _simInputBox));
            WrapPanel btns = Ui.Row();
            Button preview = Ui.Btn("仅预览上下文 (0 Token)", null);
            preview.Click += async delegate { await RunSimulatorAsync(false); };
            btns.Children.Add(preview);
            Button persist = Ui.Btn("★ 写入归档并预览", "primary");
            persist.Click += async delegate { await RunSimulatorAsync(true); };
            btns.Children.Add(persist);
            body.Children.Add(btns);
            _simOutput = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };
            body.Children.Add(_simOutput);
            page.Children.Add(Ui.Card("上下文装配预览 & 记忆沙盒（0 Token 预览真实发给模型的 Prompt）", BandColors.Ras, body, null));
            return Ui.Scroll(page);
        }

        private async Task RunSimulatorAsync(bool persist)
        {
            string content = (_simInputBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(content)) { ShowToast("先输入一句模拟群消息吧 ♪"); return; }
            string sender = string.IsNullOrEmpty(_simSenderBox.Text.Trim()) ? "测试群友" : _simSenderBox.Text.Trim();
            try
            {
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["chatKey"] = GetSelectedChatKey();
                body["userId"] = string.IsNullOrEmpty(_simUserBox.Text.Trim()) ? "10001" : _simUserBox.Text.Trim();
                body["senderName"] = sender;
                body["content"] = content;
                body["persist"] = persist;
                body["atSelf"] = _simAtSelfChk == null || _simAtSelfChk.IsChecked == true;
                Dictionary<string, object> res = await _client.RequestJsonAsync(_client.GatewayBase, "/api/simulator/preview", "POST", body, 8000);
                if (!BackendClient.GetBool(res, "ok", false))
                {
                    ShowToast("沙盒预览失败: " + BackendClient.GetStr(res, "error", ""));
                    return;
                }
                Dictionary<string, object> frame = BackendClient.GetObj(res, "frame");
                Dictionary<string, object> taskPlan = BackendClient.GetObj(res, "task");
                string taskDesc = FormatTaskPlanDesc(taskPlan);
                string taskSuffix = string.IsNullOrEmpty(taskDesc) ? "" : (" · 任务分流：" + taskDesc);
                ArrayList recalls = BackendClient.GetList(res, "autoRecalls");
                _simOutput.Children.Clear();
                _simOutput.Children.Add(Ui.Bubble(sender, content, false));
                _simOutput.Children.Add(Ui.Bubble("★ Agent 将看到",
                    "总估算 " + BackendClient.GetInt(frame, "tokensEst", 0) + " tokens (+ ~" + BackendClient.GetInt(res, "toolSchemaTokensEst", 0) + " 工具 Schema) · 自动预召回 " + recalls.Count + " 条" + taskSuffix,
                    true));
                ArrayList sections = BackendClient.GetList(res, "sections");
                for (int i = 0; i < sections.Count; i++)
                {
                    Dictionary<string, object> s = sections[i] as Dictionary<string, object>;
                    if (s == null) continue;
                    _simOutput.Children.Add(Ui.Collapsible(
                        "[" + BackendClient.GetStr(s, "name", "") + "]",
                        BackendClient.GetInt(s, "chars", 0) + " 字符 · ~" + BackendClient.GetInt(s, "tokensEst", 0) + " tok",
                        BandColors.Palette[i % BandColors.Palette.Length],
                        BackendClient.GetStr(s, "content", ""),
                        i == 0));
                }
                if (sections.Count == 0)
                {
                    TextBox raw = Ui.Mono(0, true);
                    raw.Height = 380;
                    raw.Text = BackendClient.GetStr(frame, "text", "");
                    _simOutput.Children.Add(raw);
                }
                if (persist) await RefreshLiveStatusAsync(false);
            }
            catch (Exception ex)
            {
                ShowToast("沙盒预览失败: " + ex.Message);
            }
        }
    }
}
