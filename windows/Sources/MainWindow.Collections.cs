// Collections tab ("书库与表情"): Local Reference Book Library (PDF / EPUB / DOCX / TXT / Markdown
// FTS5 indexer) + Verified QQ Sticker Reaction Album (/api/collections/*). Strict C# 5 only.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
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
        private Button _colBtnBooks, _colBtnStickers;
        private StackPanel _colBooksPane, _colStickersPane;
        private TextBlock _colStatusText;
        private TextBox _bookSearchBox;
        private FrameworkElement _bookMatchesCard;
        private TextBlock _bookMatchesTitle;
        private StackPanel _bookMatchesList;
        private StackPanel _bookItemsPanel;
        private CheckBox _albAutoCollectChk, _albAllowSendChk;
        private bool _suppressAlbumToggle;
        private TextBox _albFilterBox;
        private TextBlock _albCountLbl;
        private WrapPanel _albGridWrap;
        private ArrayList _cachedAlbumItems = new ArrayList();
        private string[] _cachedAlbumTags = new string[0];

        private UIElement BuildCollectionsTab()
        {
            Color band = BandColors.ForTab("collections");
            StackPanel page = new StackPanel();
            page.Children.Add(DualPageTitle("书库与收藏表情（所有白名单群与私聊共用）", "专业参考书库 FTS5 索引 & 本机核实表情反应册", "LIBRARY & STICKERS", band, "collections"));

            // Sub-pane switcher bar
            DockPanel bar = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
            Button reloadBtn = Ui.SmallBtn("↻ 刷新", null);
            reloadBtn.Margin = new Thickness(0);
            reloadBtn.Click += async delegate { await LoadCollectionsTabAsync(); };
            DockPanel.SetDock(reloadBtn, Dock.Right);
            bar.Children.Add(reloadBtn);

            WrapPanel subBtns = Ui.Row();
            _colBtnBooks = Ui.Btn("📚 书库", "primary");
            _colBtnBooks.Click += delegate { SwitchCollectionsSubPane(true); };
            subBtns.Children.Add(_colBtnBooks);

            _colBtnStickers = Ui.Btn("😊 收藏表情", null);
            _colBtnStickers.Click += delegate { SwitchCollectionsSubPane(false); };
            subBtns.Children.Add(_colBtnStickers);

            TextBlock shareNote = Ui.Muted("所有白名单群与私聊共用（答题按需引用相关书摘，不写入群友画像）");
            shareNote.VerticalAlignment = VerticalAlignment.Center;
            shareNote.Margin = new Thickness(6, 0, 0, 0);
            subBtns.Children.Add(shareNote);
            bar.Children.Add(subBtns);
            page.Children.Add(bar);

            _colStatusText = Ui.Text("", 12, FontWeights.SemiBold, "Bd.Good");
            _colStatusText.Margin = new Thickness(0, 0, 0, 10);
            _colStatusText.Visibility = Visibility.Collapsed;
            page.Children.Add(_colStatusText);

            // ==================== PANE 1: REFERENCE BOOK LIBRARY ====================
            _colBooksPane = new StackPanel();
            StackPanel bookTopBody = new StackPanel();
            TextBlock bookDesc = Ui.Muted("支持导入 PDF · EPUB · DOCX · TXT · Markdown（可一次多选，单本最多 64 MB；扫描版 PDF 请先做 OCR）。正文在本机切块建立 FTS5 索引，聊天遇到相关术语时只向模型提供命中片段。");
            bookDesc.LineHeight = 19;
            bookTopBody.Children.Add(bookDesc);

            DockPanel searchRow = new DockPanel { Margin = new Thickness(0, 10, 0, 0) };
            Button searchBtn = Ui.Btn("检索书库", null);
            searchBtn.Margin = new Thickness(8, 0, 0, 0);
            searchBtn.Click += async delegate { await SearchCollectionBooksAsync("", (_bookSearchBox.Text ?? "").Trim()); };
            DockPanel.SetDock(searchBtn, Dock.Right);
            searchRow.Children.Add(searchBtn);
            _bookSearchBox = Ui.Input("", 0);
            _bookSearchBox.KeyDown += async delegate(object s, KeyEventArgs ke)
            {
                if (ke.Key == Key.Enter) await SearchCollectionBooksAsync("", (_bookSearchBox.Text ?? "").Trim());
            };
            searchRow.Children.Add(_bookSearchBox);
            bookTopBody.Children.Add(Ui.Field("输入术语或关键词，检索所有已启用书籍", searchRow));

            Button importBookBtn = Ui.SmallBtn("＋ 导入书籍...", "primary");
            importBookBtn.Margin = new Thickness(0);
            importBookBtn.Click += async delegate { await PickAndImportBooksAsync(); };
            _colBooksPane.Children.Add(Ui.Card("专业书库导入与全文检索", BandColors.Pasupare, bookTopBody, importBookBtn));

            _bookMatchesList = new StackPanel();
            Button hideMatchesBtn = Ui.SmallBtn("收起预览", null);
            hideMatchesBtn.Margin = new Thickness(0);
            hideMatchesBtn.Click += delegate { if (_bookMatchesCard != null) _bookMatchesCard.Visibility = Visibility.Collapsed; };
            _bookMatchesCard = Ui.CardOut(out _bookMatchesTitle, "检索结果", BandColors.Morfonica, _bookMatchesList, hideMatchesBtn);
            _bookMatchesCard.Visibility = Visibility.Collapsed;
            _colBooksPane.Children.Add(_bookMatchesCard);

            _bookItemsPanel = new StackPanel();
            _bookItemsPanel.Children.Add(Ui.Muted("正在读取书库列表..."));
            _colBooksPane.Children.Add(Ui.Card("已导入书籍列表", BandColors.Roselia, _bookItemsPanel, null));
            page.Children.Add(_colBooksPane);

            // ==================== PANE 2: VERIFIED STICKER REACTION ALBUM ====================
            _colStickersPane = new StackPanel { Visibility = Visibility.Collapsed };
            StackPanel albTop = new StackPanel();
            DockPanel albOptRow = new DockPanel();
            Button scanHistBtn = Ui.SmallBtn("从历史记录核对收藏", null);
            scanHistBtn.Margin = new Thickness(0);
            scanHistBtn.Click += async delegate { await ScanCollectionStickersHistoryAsync(); };
            DockPanel.SetDock(scanHistBtn, Dock.Right);
            albOptRow.Children.Add(scanHistBtn);

            WrapPanel albToggles = Ui.Row();
            _albAutoCollectChk = new CheckBox { Content = "自动收藏聊天表情", IsChecked = true, Margin = new Thickness(0, 0, 18, 0) };
            _albAutoCollectChk.Click += async delegate { await UpdateCollectionStickerSettingsAsync("collect", _albAutoCollectChk.IsChecked == true); };
            _albAllowSendChk = new CheckBox { Content = "允许她发送收藏表情", IsChecked = true, Margin = new Thickness(0) };
            _albAllowSendChk.Click += async delegate { await UpdateCollectionStickerSettingsAsync("enabled", _albAllowSendChk.IsChecked == true); };
            albToggles.Children.Add(_albAutoCollectChk);
            albToggles.Children.Add(_albAllowSendChk);
            albOptRow.Children.Add(albToggles);
            albTop.Children.Add(albOptRow);

            TextBlock albHint = Ui.Muted("只收 QQ 标明且能核对本机原件的表情。她看过后可自动标注意思，未标注标签的不会误发；也可在下方卡片直接改名、点选最多 3 个反应标签或停用。");
            albHint.LineHeight = 19;
            albHint.Margin = new Thickness(0, 8, 0, 10);
            albTop.Children.Add(albHint);

            DockPanel albFilterRow = new DockPanel();
            _albCountLbl = Ui.Muted("0 张待标注 · 共 0 / 120 张");
            _albCountLbl.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(_albCountLbl, Dock.Right);
            albFilterRow.Children.Add(_albCountLbl);
            _albFilterBox = Ui.Input("", 280);
            _albFilterBox.HorizontalAlignment = HorizontalAlignment.Left;
            _albFilterBox.TextChanged += delegate { RenderCollectionStickerTiles(); };
            albFilterRow.Children.Add(_albFilterBox);
            albTop.Children.Add(Ui.Field("按名字或反应标签筛选（如：赞同、疑惑、开心）", albFilterRow));
            _colStickersPane.Children.Add(Ui.Card("已核实收藏表情设置", BandColors.Popipa, albTop, null));

            _albGridWrap = new WrapPanel();
            _colStickersPane.Children.Add(Ui.Card("收藏表情反应册（点击标签切换，点「保存」生效）", BandColors.Hhw, _albGridWrap, null));
            page.Children.Add(_colStickersPane);

            return Ui.Scroll(page);
        }

        private void SwitchCollectionsSubPane(bool showBooks)
        {
            if (_colBooksPane != null) _colBooksPane.Visibility = showBooks ? Visibility.Visible : Visibility.Collapsed;
            if (_colStickersPane != null) _colStickersPane.Visibility = showBooks ? Visibility.Collapsed : Visibility.Visible;
            if (_colBtnBooks != null)
            {
                if (showBooks) _colBtnBooks.Style = Ui.StyleOf("Bd.PrimaryButton");
                else _colBtnBooks.ClearValue(FrameworkElement.StyleProperty);
            }
            if (_colBtnStickers != null)
            {
                if (!showBooks) _colBtnStickers.Style = Ui.StyleOf("Bd.PrimaryButton");
                else _colBtnStickers.ClearValue(FrameworkElement.StyleProperty);
            }
        }

        private void SetCollectionStatus(string msg, bool isErr)
        {
            if (_colStatusText == null) return;
            if (string.IsNullOrEmpty(msg))
            {
                _colStatusText.Text = "";
                _colStatusText.Visibility = Visibility.Collapsed;
                return;
            }
            _colStatusText.Text = msg;
            _colStatusText.SetResourceReference(TextBlock.ForegroundProperty, isErr ? "Bd.Bad" : "Bd.Good");
            _colStatusText.Visibility = Visibility.Visible;
        }

        private async Task LoadCollectionsTabAsync()
        {
            await LoadCollectionBooksAsync();
            await LoadCollectionAlbumAsync();
        }

        private async Task LoadCollectionBooksAsync()
        {
            if (_bookItemsPanel == null) return;
            try
            {
                Dictionary<string, object> page = await _client.RequestJsonAsync(_client.GatewayBase, "/api/collections/books", "GET", null, 8000);
                if (!BackendClient.GetBool(page, "ok", false))
                {
                    SetCollectionStatus(BackendClient.GetStr(page, "error", "读取书库失败"), true);
                    return;
                }
                ArrayList items = BackendClient.GetList(page, "items");
                if (_colBtnBooks != null) _colBtnBooks.Content = "📚 书库  " + items.Count.ToString(CultureInfo.InvariantCulture);

                _bookItemsPanel.Children.Clear();
                if (items.Count == 0)
                {
                    _bookItemsPanel.Children.Add(Ui.Muted("还没有导入书籍。点击右上角「＋ 导入书籍...」可一次选择多本 PDF / EPUB / DOCX / TXT / Markdown。"));
                    return;
                }
                for (int i = 0; i < items.Count; i++)
                {
                    Dictionary<string, object> b = items[i] as Dictionary<string, object>;
                    if (b == null) continue;
                    string bid = BackendClient.GetStr(b, "id", "");
                    string fmt = BackendClient.GetStr(b, "format", "txt").ToUpperInvariant();
                    string title = BackendClient.GetStr(b, "title", "");
                    int chars = BackendClient.GetInt(b, "chars", 0);
                    int chunks = BackendClient.GetInt(b, "chunks", 0);
                    int omitted = BackendClient.GetInt(b, "omitted", 0);
                    bool enabled = BackendClient.GetBool(b, "enabled", true);

                    DockPanel row = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
                    WrapPanel acts = Ui.Row();
                    Button btnPrev = Ui.SmallBtn("预览", null);
                    string capId = bid;
                    btnPrev.Click += async delegate { await SearchCollectionBooksAsync(capId, ""); };
                    acts.Children.Add(btnPrev);

                    TextBox titleBox = Ui.Input(title, 180);
                    titleBox.Padding = new Thickness(6, 3, 6, 3);
                    titleBox.Margin = new Thickness(0, 0, 6, 0);
                    acts.Children.Add(titleBox);

                    Button btnRen = Ui.SmallBtn("改书名", null);
                    TextBox capTitleBox = titleBox;
                    btnRen.Click += async delegate { await EditCollectionBookAsync(capId, (capTitleBox.Text ?? "").Trim(), enabled, false); };
                    acts.Children.Add(btnRen);

                    Button btnTog = Ui.SmallBtn(enabled ? "停用" : "启用", null);
                    bool nextEn = !enabled;
                    string capTitle = title;
                    btnTog.Click += async delegate { await EditCollectionBookAsync(capId, capTitle, nextEn, false); };
                    acts.Children.Add(btnTog);

                    Button btnRem = Ui.SmallBtn("移除", "danger");
                    btnRem.Margin = new Thickness(0);
                    btnRem.Click += async delegate
                    {
                        bool ok = await ConfirmAsync("移除书籍索引", "确定移除《" + capTitle + "》的正文和检索索引吗？（你的原始文件与历史聊天会保留）", "确认移除");
                        if (ok) await EditCollectionBookAsync(capId, capTitle, enabled, true);
                    };
                    acts.Children.Add(btnRem);

                    DockPanel.SetDock(acts, Dock.Right);
                    row.Children.Add(acts);

                    StackPanel leftInfo = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };
                    StackPanel titleLine = new StackPanel { Orientation = Orientation.Horizontal };
                    Border fmtChip = Ui.ToneChip(fmt, enabled ? "info" : "muted");
                    fmtChip.Margin = new Thickness(0, 0, 8, 0);
                    titleLine.Children.Add(fmtChip);
                    titleLine.Children.Add(Ui.Text(title + (enabled ? "" : "（已停用）"), 13, FontWeights.Black, enabled ? "Bd.Text" : "Bd.Muted"));
                    leftInfo.Children.Add(titleLine);

                    string meta = chars.ToString("N0", CultureInfo.InvariantCulture) + " 字 · " + chunks.ToString(CultureInfo.InvariantCulture) + " 个片段"
                        + (omitted > 0 ? (" · 跳过 " + omitted.ToString(CultureInfo.InvariantCulture) + " 个空白页/章节") : "");
                    TextBlock metaTb = Ui.Muted(meta);
                    metaTb.Margin = new Thickness(0, 4, 0, 0);
                    leftInfo.Children.Add(metaTb);
                    row.Children.Add(leftInfo);

                    _bookItemsPanel.Children.Add(row);
                    if (i < items.Count - 1)
                    {
                        Border sep = new Border { Height = 1, Opacity = 0.65, Margin = new Thickness(0, 6, 0, 6) };
                        sep.SetResourceReference(Border.BackgroundProperty, "Bd.Border");
                        _bookItemsPanel.Children.Add(sep);
                    }
                }
                if (BackendClient.GetBool(page, "busy", false))
                {
                    SetCollectionStatus("另一个窗口正在导入书籍，完成后请点刷新。", false);
                }
            }
            catch (Exception ex)
            {
                SetCollectionStatus("读取书库失败: " + ex.Message, true);
            }
        }

        private async Task PickAndImportBooksAsync()
        {
            try
            {
                OpenFileDialog dlg = new OpenFileDialog();
                dlg.Title = "选择要导入专业书库的文件（支持多选，单本最多 64 MB）";
                dlg.Filter = "支持文档 (*.pdf;*.epub;*.docx;*.txt;*.md;*.markdown)|*.pdf;*.epub;*.docx;*.txt;*.md;*.markdown|所有文件 (*.*)|*.*";
                dlg.Multiselect = true;
                if (dlg.ShowDialog(this) != true) return;

                string[] files = dlg.FileNames;
                List<string> summary = new List<string>();
                bool anyFailed = false;
                for (int i = 0; i < files.Length; i++)
                {
                    string fp = files[i];
                    string fn = Path.GetFileName(fp);
                    SetCollectionStatus("正在导入 (" + (i + 1).ToString(CultureInfo.InvariantCulture) + "/" + files.Length.ToString(CultureInfo.InvariantCulture) + ") · " + fn + " ...", false);
                    try
                    {
                        FileInfo fi = new FileInfo(fp);
                        if (!fi.Exists || fi.Length <= 0 || fi.Length > 64L * 1024L * 1024L)
                        {
                            anyFailed = true;
                            summary.Add(fn + " · 请选择非空文件（每本最多 64 MB）");
                            continue;
                        }
                        byte[] bytes = File.ReadAllBytes(fp);
                        Dictionary<string, string> hdrs = new Dictionary<string, string>();
                        hdrs["x-book-name"] = Uri.EscapeDataString(fn);
                        Dictionary<string, object> r = await _client.UploadBinaryJsonAsync("/api/collections/books/import", bytes, hdrs, 120000);
                        if (!BackendClient.GetBool(r, "ok", false))
                        {
                            anyFailed = true;
                            summary.Add(fn + " · " + BackendClient.GetStr(r, "error", "导入失败"));
                        }
                        else
                        {
                            Dictionary<string, object> bk = BackendClient.GetObj(r, "book");
                            string bTitle = BackendClient.GetStr(bk, "title", fn);
                            bool dup = BackendClient.GetBool(r, "duplicate", false);
                            summary.Add("《" + bTitle + "》 · " + (dup ? "已在书库" : "导入成功"));
                        }
                    }
                    catch (Exception exFile)
                    {
                        anyFailed = true;
                        summary.Add(fn + " · " + exFile.Message);
                    }
                }
                await LoadCollectionBooksAsync();
                SetCollectionStatus(string.Join("\n", summary.ToArray()), anyFailed);
                ShowToast(anyFailed ? "部分书籍导入未完成，请查看提示" : "📚 书籍已成功导入并建立 FTS5 索引 ★");
            }
            catch (Exception ex)
            {
                SetCollectionStatus("导入书籍异常: " + ex.Message, true);
            }
        }

        private async Task SearchCollectionBooksAsync(string bookId, string query)
        {
            if (string.IsNullOrEmpty(bookId) && string.IsNullOrEmpty(query))
            {
                SetCollectionStatus("请先输入要检索的术语或关键词。", false);
                return;
            }
            try
            {
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["action"] = "search";
                body["id"] = bookId ?? "";
                body["query"] = query ?? "";
                Dictionary<string, object> r = await _client.RequestJsonAsync(_client.GatewayBase, "/api/collections/books", "POST", body, 12000);
                if (!BackendClient.GetBool(r, "ok", false))
                {
                    SetCollectionStatus(BackendClient.GetStr(r, "error", "检索失败"), true);
                    return;
                }
                if (_bookMatchesTitle != null) _bookMatchesTitle.Text = string.IsNullOrEmpty(query) ? "正文片段预览" : ("检索结果：「" + query + "」");
                _bookMatchesList.Children.Clear();
                ArrayList hits = BackendClient.GetList(r, "items");
                if (hits.Count == 0)
                {
                    _bookMatchesList.Children.Add(Ui.Muted("没有匹配的片段，请换个术语试试。"));
                }
                else
                {
                    for (int i = 0; i < hits.Count; i++)
                    {
                        Dictionary<string, object> m = hits[i] as Dictionary<string, object>;
                        if (m == null) continue;
                        StackPanel hitRow = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
                        hitRow.Children.Add(Ui.Text("《" + BackendClient.GetStr(m, "title", "") + "》 " + BackendClient.GetStr(m, "locator", ""), 12.5, FontWeights.Black, "Bd.Good"));
                        TextBlock txt = Ui.Text(BackendClient.GetStr(m, "text", ""), 12, FontWeights.Normal, "Bd.Text");
                        txt.LineHeight = 19;
                        txt.Margin = new Thickness(0, 3, 0, 0);
                        hitRow.Children.Add(txt);
                        _bookMatchesList.Children.Add(Ui.Well(hitRow));
                    }
                }
                if (_bookMatchesCard != null) _bookMatchesCard.Visibility = Visibility.Visible;
                SetCollectionStatus("", false);
            }
            catch (Exception ex)
            {
                SetCollectionStatus("检索异常: " + ex.Message, true);
            }
        }

        private async Task EditCollectionBookAsync(string id, string title, bool enabled, bool remove)
        {
            try
            {
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["id"] = id;
                if (remove)
                {
                    body["action"] = "remove";
                }
                else
                {
                    body["action"] = "edit";
                    body["title"] = title;
                    body["enabled"] = enabled;
                }
                Dictionary<string, object> r = await _client.RequestJsonAsync(_client.GatewayBase, "/api/collections/books", "POST", body, 8000);
                if (!BackendClient.GetBool(r, "ok", false))
                {
                    ShowToast("操作失败: " + BackendClient.GetStr(r, "error", ""));
                    return;
                }
                ShowToast(remove ? "已移除该书籍索引" : "书库设置已更新 ★");
                await LoadCollectionBooksAsync();
            }
            catch (Exception ex)
            {
                ShowToast("书库操作失败: " + ex.Message);
            }
        }

        // ==================== VERIFIED STICKER ALBUM ====================
        private async Task LoadCollectionAlbumAsync()
        {
            if (_albGridWrap == null) return;
            try
            {
                Dictionary<string, object> res = await _client.RequestJsonAsync(_client.GatewayBase, "/api/collections/stickers", "GET", null, 8000);
                if (!BackendClient.GetBool(res, "ok", false)) return;

                _cachedAlbumItems = BackendClient.GetList(res, "items");
                ArrayList rawTags = BackendClient.GetList(res, "tags");
                List<string> tagList = new List<string>();
                for (int i = 0; i < rawTags.Count; i++) if (rawTags[i] != null) tagList.Add(rawTags[i].ToString());
                _cachedAlbumTags = tagList.ToArray();

                if (_colBtnStickers != null) _colBtnStickers.Content = "😊 收藏表情  " + _cachedAlbumItems.Count.ToString(CultureInfo.InvariantCulture);

                Dictionary<string, object> settings = BackendClient.GetObj(res, "settings");
                _suppressAlbumToggle = true;
                try
                {
                    if (_albAutoCollectChk != null) _albAutoCollectChk.IsChecked = BackendClient.GetBool(settings, "collect", true);
                    if (_albAllowSendChk != null) _albAllowSendChk.IsChecked = BackendClient.GetBool(settings, "enabled", true);
                }
                finally
                {
                    _suppressAlbumToggle = false;
                }

                int untagged = 0;
                for (int i = 0; i < _cachedAlbumItems.Count; i++)
                {
                    Dictionary<string, object> it = _cachedAlbumItems[i] as Dictionary<string, object>;
                    if (it != null && BackendClient.GetList(it, "tags").Count == 0) untagged++;
                }
                if (_albCountLbl != null)
                {
                    _albCountLbl.Text = untagged.ToString(CultureInfo.InvariantCulture) + " 张待标注 · 共 " + _cachedAlbumItems.Count.ToString(CultureInfo.InvariantCulture) + " / 120 张";
                }
                RenderCollectionStickerTiles();
            }
            catch { }
        }

        private void RenderCollectionStickerTiles()
        {
            if (_albGridWrap == null) return;
            string filter = _albFilterBox != null ? (_albFilterBox.Text ?? "").Trim().ToLowerInvariant() : "";
            _albGridWrap.Children.Clear();

            int shown = 0;
            for (int i = 0; i < _cachedAlbumItems.Count; i++)
            {
                Dictionary<string, object> item = _cachedAlbumItems[i] as Dictionary<string, object>;
                if (item == null) continue;
                string sid = BackendClient.GetStr(item, "id", "");
                if (string.IsNullOrEmpty(sid)) continue;
                string label = BackendClient.GetStr(item, "label", "");
                bool enabled = BackendClient.GetBool(item, "enabled", true);
                bool avail = BackendClient.GetBool(item, "available", true);
                int uses = BackendClient.GetInt(item, "uses", 0);
                ArrayList tArr = BackendClient.GetList(item, "tags");
                List<string> itemTags = new List<string>();
                for (int ti = 0; ti < tArr.Count; ti++) if (tArr[ti] != null) itemTags.Add(tArr[ti].ToString());

                string title = !string.IsNullOrEmpty(label) ? label : (itemTags.Count > 0 ? itemTags[0] : "待标注");
                string hay = (title + " " + string.Join(" ", itemTags.ToArray())).ToLowerInvariant();
                if (!string.IsNullOrEmpty(filter) && hay.IndexOf(filter, StringComparison.Ordinal) < 0) continue;
                shown++;

                StackPanel cardCol = new StackPanel();
                Border imgHost = new Border
                {
                    Height = 104,
                    CornerRadius = new CornerRadius(6),
                    Margin = new Thickness(0, 0, 0, 6),
                    ClipToBounds = true
                };
                imgHost.SetResourceReference(Border.BackgroundProperty, "Bd.BarTrack");
                Image img = new Image
                {
                    Stretch = Stretch.Uniform,
                    MaxHeight = 98,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                imgHost.Child = img;
                cardCol.Children.Add(imgHost);
                Fire(LoadCollectionStickerThumbAsync(sid, img));

                DockPanel topMeta = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
                CheckBox enChk = new CheckBox { Content = "启用", IsChecked = enabled, Margin = new Thickness(0) };
                DockPanel.SetDock(enChk, Dock.Right);
                topMeta.Children.Add(enChk);
                TextBlock useLbl = Ui.Muted(avail ? ("已用 " + uses.ToString(CultureInfo.InvariantCulture) + " 次") : "来源不可用");
                useLbl.FontSize = 11;
                useLbl.VerticalAlignment = VerticalAlignment.Center;
                topMeta.Children.Add(useLbl);
                cardCol.Children.Add(topMeta);

                TextBox lblInput = Ui.Input(label, 0);
                lblInput.FontSize = 11.5;
                lblInput.Padding = new Thickness(6, 3, 6, 3);
                lblInput.Margin = new Thickness(0, 0, 0, 6);
                lblInput.ToolTip = "表情名字（可留空，最多 24 字）";
                cardCol.Children.Add(lblInput);

                List<string> selectedTags = new List<string>(itemTags);
                WrapPanel tagWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
                RebuildReactionTagButtons(tagWrap, selectedTags);
                cardCol.Children.Add(tagWrap);

                DockPanel actRow = new DockPanel();
                Button btnSave = Ui.SmallBtn("保存", "primary");
                btnSave.Padding = new Thickness(8, 2, 8, 2);
                string capId = sid;
                TextBox capLbl = lblInput;
                CheckBox capEn = enChk;
                List<string> capTags = selectedTags;
                int origTagCount = itemTags.Count;
                btnSave.Click += async delegate
                {
                    await SaveCollectionStickerEditAsync(capId, (capLbl.Text ?? "").Trim(), capEn.IsChecked == true, capTags, origTagCount > 0);
                };
                DockPanel.SetDock(btnSave, Dock.Left);
                actRow.Children.Add(btnSave);

                Button btnDel = Ui.SmallBtn("移除", "danger");
                btnDel.Padding = new Thickness(8, 2, 8, 2);
                btnDel.Margin = new Thickness(0);
                btnDel.HorizontalAlignment = HorizontalAlignment.Right;
                btnDel.Click += async delegate
                {
                    bool ok = await ConfirmAsync("移除收藏表情", "移除这张表情？（将保留指纹以免重复自动收藏）", "确认移除");
                    if (ok) await RemoveCollectionStickerAsync(capId);
                };
                DockPanel.SetDock(btnDel, Dock.Right);
                actRow.Children.Add(btnDel);
                cardCol.Children.Add(actRow);

                Border tile = new Border
                {
                    Width = 216,
                    CornerRadius = new CornerRadius(ThemeManager.Current.InputRadius),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(8),
                    Margin = new Thickness(0, 0, 10, 10),
                    Child = cardCol
                };
                tile.SetResourceReference(Border.BackgroundProperty, "Bd.Card2");
                tile.SetResourceReference(Border.BorderBrushProperty, "Bd.Border");
                _albGridWrap.Children.Add(tile);
            }

            if (shown == 0)
            {
                _albGridWrap.Children.Add(Ui.Muted(string.IsNullOrEmpty(filter) ? "还没有收藏的表情（可点击上方「从历史记录核对收藏」自动扫描）。" : "没有匹配筛选条件的表情。"));
            }
        }

        private void RebuildReactionTagButtons(WrapPanel host, List<string> selectedTags)
        {
            host.Children.Clear();
            for (int i = 0; i < _cachedAlbumTags.Length; i++)
            {
                string tag = _cachedAlbumTags[i];
                bool on = selectedTags.Contains(tag);
                Button b = Ui.SmallBtn(tag, on ? "primary" : null);
                b.FontSize = 10.5;
                b.Padding = new Thickness(5, 1, 5, 1);
                b.Margin = new Thickness(0, 0, 4, 4);
                string capTag = tag;
                WrapPanel capHost = host;
                List<string> capSel = selectedTags;
                b.Click += delegate
                {
                    if (capSel.Contains(capTag)) capSel.Remove(capTag);
                    else if (capSel.Count < 3) capSel.Add(capTag);
                    else ShowToast("每张表情最多选择 3 个反应标签");
                    RebuildReactionTagButtons(capHost, capSel);
                };
                host.Children.Add(b);
            }
        }

        private async Task LoadCollectionStickerThumbAsync(string id, Image targetImg)
        {
            try
            {
                byte[] raw = await _client.DownloadBytesAsync("/api/collections/stickers/image?id=" + Uri.EscapeDataString(id), 8000);
                if (raw == null || raw.Length == 0) return;
                using (MemoryStream ms = new MemoryStream(raw))
                {
                    BitmapImage bi = new BitmapImage();
                    bi.BeginInit();
                    bi.CacheOption = BitmapCacheOption.OnLoad;
                    bi.DecodePixelWidth = 180;
                    bi.StreamSource = ms;
                    bi.EndInit();
                    bi.Freeze();
                    targetImg.Source = bi;
                }
            }
            catch { }
        }

        private async Task ScanCollectionStickersHistoryAsync()
        {
            SetCollectionStatus("正在核对本机 QQ 表情原件...", false);
            try
            {
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["action"] = "scan";
                Dictionary<string, object> r = await _client.RequestJsonAsync(_client.GatewayBase, "/api/collections/stickers", "POST", body, 25000);
                if (!BackendClient.GetBool(r, "ok", false))
                {
                    SetCollectionStatus(BackendClient.GetStr(r, "error", "扫描失败"), true);
                    return;
                }
                await LoadCollectionAlbumAsync();
                string msg = "找到 " + BackendClient.GetInt(r, "found", 0).ToString(CultureInfo.InvariantCulture)
                    + " 张已核实的表情，新收藏 " + BackendClient.GetInt(r, "added", 0).ToString(CultureInfo.InvariantCulture) + " 张";
                SetCollectionStatus(msg, false);
                ShowToast("✓ " + msg);
            }
            catch (Exception ex)
            {
                SetCollectionStatus("扫描表情异常: " + ex.Message, true);
            }
        }

        private async Task UpdateCollectionStickerSettingsAsync(string key, bool val)
        {
            if (_suppressAlbumToggle) return;
            try
            {
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["action"] = "settings";
                body[key] = val;
                Dictionary<string, object> r = await _client.RequestJsonAsync(_client.GatewayBase, "/api/collections/stickers", "POST", body, 6000);
                if (!BackendClient.GetBool(r, "ok", false))
                {
                    ShowToast("更新设置失败: " + BackendClient.GetStr(r, "error", ""));
                }
                await LoadCollectionAlbumAsync();
            }
            catch (Exception ex)
            {
                ShowToast("更新设置失败: " + ex.Message);
            }
        }

        private async Task SaveCollectionStickerEditAsync(string id, string label, bool enabled, List<string> tags, bool hadTagsOriginally)
        {
            try
            {
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["action"] = "edit";
                body["id"] = id;
                body["label"] = label;
                body["enabled"] = enabled;
                if (tags.Count > 0 || hadTagsOriginally)
                {
                    body["tags"] = tags.ToArray();
                }
                Dictionary<string, object> r = await _client.RequestJsonAsync(_client.GatewayBase, "/api/collections/stickers", "POST", body, 6000);
                if (!BackendClient.GetBool(r, "ok", false))
                {
                    ShowToast("保存表情失败: " + BackendClient.GetStr(r, "error", ""));
                    return;
                }
                ShowToast("收藏表情已保存 ★");
                await LoadCollectionAlbumAsync();
            }
            catch (Exception ex)
            {
                ShowToast("保存表情失败: " + ex.Message);
            }
        }

        private async Task RemoveCollectionStickerAsync(string id)
        {
            try
            {
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["action"] = "remove";
                body["id"] = id;
                Dictionary<string, object> r = await _client.RequestJsonAsync(_client.GatewayBase, "/api/collections/stickers", "POST", body, 6000);
                if (!BackendClient.GetBool(r, "ok", false))
                {
                    ShowToast("移除失败: " + BackendClient.GetStr(r, "error", ""));
                    return;
                }
                ShowToast("已移除该收藏表情");
                await LoadCollectionAlbumAsync();
            }
            catch (Exception ex)
            {
                ShowToast("移除失败: " + ex.Message);
            }
        }
    }
}
