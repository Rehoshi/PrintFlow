using System.Drawing.Printing;

namespace PrintFlow;

public sealed class MainForm : Form
{
    private readonly List<PrintItem> _items = [];
    private readonly DocumentRenderer _renderer = new();
    private readonly SettingsService _settingsService = new();
    private readonly PrintService _printService;
    private readonly Icon? _appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
    private readonly Bitmap _headerIcon = LoadHeaderIcon();
    private readonly ListView _queue = new();
    private readonly PreviewCanvas _preview = new();
    private readonly ComboBox _printer = new(), _paper = new(), _orientation = new(), _duplex = new(), _color = new(), _scale = new();
    private readonly NumericUpDown _copies = new();
    private readonly NumericUpDown _marginLeft = new(), _marginRight = new(), _marginTop = new(), _marginBottom = new();
    private readonly TextBox _pageRange = new();
    private readonly Label _printerStatus = new(), _pageLabel = new(), _status = new(), _summary = new();
    private readonly ProgressBar _progress = new();
    private readonly Button _printButton = new(), _cancelButton = new(), _previousPage = new(), _nextPage = new();
    private readonly Button _retryButton = new();
    private int _currentPage;
    private int _previewVersion;
    private int _logoClicks;
    private long _lastLogoClick;
    private bool _importing;
    private DirectoryInfo? _officeTemp;
    private CancellationTokenSource? _printCancellation;
    private AppSettings _savedSettings = new();

    public MainForm()
    {
        _printService = new(_renderer, _settingsService);
        Text = "PrintFlow 2 · PDF / 图片 / Office 批量打印";
        Icon = _appIcon;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1120, 700);
        Size = new Size(1320, 820);
        Font = new Font("Microsoft YaHei UI", 9F);
        BackColor = Color.FromArgb(243, 246, 250);
        AllowDrop = true;
        BuildUi();
        WireEvents();
        Load += (_, _) => LoadSettingsAndPrinters();
        FormClosing += (_, e) =>
        {
            if (_importing) { _status.Text = "文件导入结束后即可关闭"; e.Cancel = true; return; }
            if (_printCancellation is null) { SaveSettings(); return; }
            _printCancellation.Cancel();
            _status.Text = "当前文件提交结束后即可关闭";
            e.Cancel = true;
        };
    }

    private static Bitmap LoadHeaderIcon()
    {
        using var stream = typeof(MainForm).Assembly.GetManifestResourceStream("PrintFlow.HeaderIcon.png")!;
        using var source = new Bitmap(stream);
        return new Bitmap(source);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _appIcon?.Dispose();
            _headerIcon.Dispose();
            if (_officeTemp is not null)
            {
                try { _officeTemp.Delete(recursive: true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }

    private void BuildUi()
    {
        var header = new Panel { Dock = DockStyle.Top, Height = 74, BackColor = Color.FromArgb(25, 40, 68) };
        var logo = new PictureBox { Image = _headerIcon, SizeMode = PictureBoxSizeMode.Zoom, Bounds = new Rectangle(22, 14, 46, 46) };
        logo.MouseUp += HandleLogoClick;
        header.Controls.Add(logo);
        header.Controls.Add(new Label { Text = "PrintFlow 2", ForeColor = Color.White, Font = new Font(Font.FontFamily, 16, FontStyle.Bold), AutoSize = true, Location = new Point(84, 13) });
        header.Controls.Add(new Label { Text = "内置 PDF 预览 · 统一打印设置 · 批量任务可追踪", ForeColor = Color.FromArgb(190, 202, 222), AutoSize = true, Location = new Point(86, 44) });
        Controls.Add(header);

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 54, BackColor = Color.White, Padding = new Padding(18, 8, 18, 8) };
        _status.Text = "准备就绪"; _status.Dock = DockStyle.Top; _status.Height = 23;
        _progress.Dock = DockStyle.Bottom; _progress.Height = 7;
        footer.Controls.Add(_status); footer.Controls.Add(_progress); Controls.Add(footer);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(18), ColumnCount = 3, RowCount = 1, BackColor = BackColor };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 350));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 320));
        Controls.Add(root); root.BringToFront();
        root.Controls.Add(BuildQueuePanel(), 0, 0);
        root.Controls.Add(BuildPreviewPanel(), 1, 0);
        root.Controls.Add(BuildSettingsPanel(), 2, 0);
    }

    private void HandleLogoClick(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || sender is not Control logo ||
            !logo.ClientRectangle.Contains(e.Location)) return;

        var now = Environment.TickCount64;
        if (now - _lastLogoClick > 1500) _logoClicks = 0;
        _lastLogoClick = now;
        if (++_logoClicks < 5) return;

        _logoClicks = 0;
        ShowB501Card();
    }

    private void ShowB501Card()
    {
        using var titleFont = new Font(Font.FontFamily, 20F, FontStyle.Bold);
        using var card = new Form
        {
            Text = "PrintFlow · 隐藏彩蛋",
            Icon = _appIcon,
            Font = Font,
            ClientSize = new Size(390, 174),
            AutoScaleMode = AutoScaleMode.Font,
            BackColor = Color.FromArgb(25, 40, 68),
            ForeColor = Color.White,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false,
            MinimizeBox = false,
            ShowInTaskbar = false
        };
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(20, 16, 20, 14)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(new Label
        {
            Text = "HUST_NDT_B501",
            Font = titleFont,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter
        }, 0, 0);
        layout.Controls.Add(new Label
        {
            Text = "B501 收到。愿你的每一页都一次打印成功。",
            ForeColor = Color.FromArgb(199, 216, 255),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter
        }, 0, 1);
        var close = new Button
        {
            Text = "收到",
            DialogResult = DialogResult.OK,
            AutoSize = true,
            Anchor = AnchorStyles.None,
            BackColor = Color.FromArgb(46, 97, 220),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        close.FlatAppearance.BorderSize = 0;
        layout.Controls.Add(close, 0, 2);
        card.Controls.Add(layout);
        card.AcceptButton = close;
        card.CancelButton = close;
        card.ShowDialog(this);
    }

    private Control BuildQueuePanel()
    {
        var panel = CardPanel(); panel.Margin = new Padding(0, 0, 12, 0);
        var title = new Label { Text = "文件队列", Font = new Font(Font.FontFamily, 12, FontStyle.Bold), Dock = DockStyle.Top, Height = 44, Padding = new Padding(14, 13, 0, 0) };
        var tools = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 78, Padding = new Padding(10, 7, 5, 4), WrapContents = true };
        foreach (var button in new[] { ActionButton("添加文件", AddFiles), ActionButton("添加文件夹", AddFolder), ActionButton("移除", RemoveSelected), ActionButton("上移", () => MoveSelected(-1)), ActionButton("下移", () => MoveSelected(1)), ActionButton("清空", ClearQueue) }) tools.Controls.Add(button);
        _queue.Dock = DockStyle.Fill; _queue.View = View.Details; _queue.FullRowSelect = true; _queue.HideSelection = false; _queue.BorderStyle = BorderStyle.None; _queue.AllowDrop = true;
        _queue.ShowItemToolTips = true;
        _queue.Columns.Add("文件", 190); _queue.Columns.Add("类型", 55); _queue.Columns.Add("页数", 45); _queue.Columns.Add("状态", 60);
        panel.Controls.Add(_queue); panel.Controls.Add(tools); panel.Controls.Add(title);
        return panel;
    }

    private Control BuildPreviewPanel()
    {
        var panel = CardPanel(); panel.Margin = new Padding(0, 0, 12, 0);
        var bar = new Panel { Dock = DockStyle.Top, Height = 48, BackColor = Color.White };
        bar.Controls.Add(new Label { Text = "打印预览", Font = new Font(Font.FontFamily, 12, FontStyle.Bold), AutoSize = true, Location = new Point(14, 14) });
        var navigation = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 170, Height = 44, Padding = new Padding(5, 8, 5, 5), FlowDirection = FlowDirection.LeftToRight };
        _previousPage.Text = "‹"; _previousPage.Size = new Size(36, 29); _previousPage.Margin = new Padding(0);
        _nextPage.Text = "›"; _nextPage.Size = new Size(36, 29); _nextPage.Margin = new Padding(0);
        _pageLabel.Text = "— / —"; _pageLabel.Size = new Size(78, 29); _pageLabel.TextAlign = ContentAlignment.MiddleCenter; _pageLabel.Margin = new Padding(0);
        navigation.Controls.AddRange([_previousPage, _pageLabel, _nextPage]); bar.Controls.Add(navigation);
        _preview.Dock = DockStyle.Fill;
        panel.Controls.Add(_preview); panel.Controls.Add(bar);
        return panel;
    }

    private Control BuildSettingsPanel()
    {
        var card = CardPanel();
        var title = new Label { Text = "打印设置", Font = new Font(Font.FontFamily, 13, FontStyle.Bold), Dock = DockStyle.Top, Height = 48, Padding = new Padding(18, 14, 0, 0) };
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(18, 4, 12, 8), BackColor = Color.White };
        AddSetting(flow, "目标打印机", _printer); _printer.Width = 272;
        _printerStatus.ForeColor = Color.FromArgb(80, 105, 145); _printerStatus.AutoSize = true; _printerStatus.Margin = new Padding(0, 1, 0, 8); flow.Controls.Add(_printerStatus);
        var copyPaper = new TableLayoutPanel { Width = 272, Height = 54, ColumnCount = 2, Margin = new Padding(0, 0, 0, 4) };
        copyPaper.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35)); copyPaper.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65));
        copyPaper.Controls.Add(new Label { Text = "份数", AutoSize = true }, 0, 0); copyPaper.Controls.Add(new Label { Text = "纸张", AutoSize = true }, 1, 0);
        _copies.Minimum = 1; _copies.Maximum = 99; _copies.Width = 82; _paper.Width = 170; _paper.DropDownStyle = ComboBoxStyle.DropDownList;
        copyPaper.Controls.Add(_copies, 0, 1); copyPaper.Controls.Add(_paper, 1, 1); flow.Controls.Add(copyPaper);
        FillCombo(_orientation, "自动方向", "纵向", "横向");
        FillCombo(_duplex, "单面", "双面（长边）", "双面（短边）");
        flow.Controls.Add(BuildPairedSettings("页面方向", _orientation, "单双面", _duplex));
        FillCombo(_color, "彩色", "灰度");
        FillCombo(_scale, "完整显示（自定义边距）", "填满可打印区域（可能裁剪）", "按宽度自动分页（图片）");
        flow.Controls.Add(BuildPairedSettings("颜色", _color, "缩放方式", _scale, 35));
        flow.Controls.Add(BuildMarginEditor());
        _pageRange.Width = 272; _pageRange.Text = "全部"; AddSetting(flow, "PDF 页码（如 1-3,5）", _pageRange);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 142, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(18, 4, 12, 4), BackColor = Color.White };
        _summary.Width = 272; _summary.Height = 36; _summary.BackColor = Color.FromArgb(242, 247, 255); _summary.Padding = new Padding(10, 8, 10, 4); _summary.Text = "0 个文件 · 0 页"; _summary.Margin = new Padding(0, 0, 0, 5); actions.Controls.Add(_summary);
        _printButton.Text = "开始批量打印"; _printButton.Width = 272; _printButton.Height = 42; _printButton.BackColor = Color.FromArgb(55, 112, 245); _printButton.ForeColor = Color.White; _printButton.FlatStyle = FlatStyle.Flat; _printButton.FlatAppearance.BorderSize = 0; _printButton.Font = new Font(Font.FontFamily, 10, FontStyle.Bold); _printButton.Margin = new Padding(0, 0, 0, 5); actions.Controls.Add(_printButton);
        var secondary = new FlowLayoutPanel { Width = 272, Height = 32, Margin = new Padding(0), WrapContents = false };
        _retryButton.Text = "重试失败项"; _retryButton.Size = new Size(132, 32); _retryButton.Margin = new Padding(0, 0, 8, 0); _retryButton.Enabled = false;
        _cancelButton.Text = "取消剩余任务"; _cancelButton.Size = new Size(132, 32); _cancelButton.Enabled = false; _cancelButton.Margin = new Padding(0);
        secondary.Controls.AddRange([_retryButton, _cancelButton]);
        actions.Controls.Add(secondary);
        card.Controls.Add(flow); card.Controls.Add(actions); card.Controls.Add(title); return card;
    }

    private Control BuildMarginEditor()
    {
        var panel = new TableLayoutPanel { Width = 272, Height = 50, ColumnCount = 4, RowCount = 2, Margin = new Padding(0, 0, 0, 2) };
        foreach (var _ in Enumerable.Range(0, 4)) panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        var controls = new[] { _marginLeft, _marginRight, _marginTop, _marginBottom };
        var labels = new[] { "左 (mm)", "右 (mm)", "上 (mm)", "下 (mm)" };
        for (var index = 0; index < controls.Length; index++)
        {
            var control = controls[index]; control.DecimalPlaces = 1; control.Increment = 0.5m; control.Minimum = 0; control.Maximum = 50; control.Value = 5; control.Width = 62;
            panel.Controls.Add(new Label { Text = labels[index], AutoSize = true, Margin = new Padding(0, 0, 0, 2) }, index, 0);
            panel.Controls.Add(control, index, 1);
        }
        return new FlowLayoutPanel
        {
            Width = 272, Height = 70, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = new Padding(0),
            Controls = { new Label { Text = "页边距", AutoSize = true, Margin = new Padding(0, 2, 0, 0) }, panel }
        };
    }

    private static Control BuildPairedSettings(string leftLabel, ComboBox left, string rightLabel, ComboBox right, float leftPercent = 50)
    {
        var panel = new TableLayoutPanel { Width = 272, Height = 54, ColumnCount = 2, RowCount = 2, Margin = new Padding(0, 0, 0, 4) };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, leftPercent));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100 - leftPercent));
        panel.Controls.Add(new Label { Text = leftLabel, AutoSize = true }, 0, 0);
        panel.Controls.Add(new Label { Text = rightLabel, AutoSize = true }, 1, 0);
        left.Dock = DockStyle.Fill; right.Dock = DockStyle.Fill;
        left.Margin = new Padding(0, 2, 5, 0); right.Margin = new Padding(0, 2, 0, 0);
        panel.Controls.Add(left, 0, 1); panel.Controls.Add(right, 1, 1);
        return panel;
    }

    private static Panel CardPanel() => new() { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(0) };
    private Button ActionButton(string text, Action action) { var b = new Button { Text = text, AutoSize = true, Height = 30, FlatStyle = FlatStyle.Flat, Margin = new Padding(3) }; b.FlatAppearance.BorderColor = Color.FromArgb(215, 222, 232); b.Click += (_, _) => action(); return b; }
    private static void FillCombo(ComboBox combo, params string[] items) { combo.DropDownStyle = ComboBoxStyle.DropDownList; combo.Width = 272; combo.Items.AddRange(items); combo.SelectedIndex = 0; }
    private static void AddSetting(FlowLayoutPanel flow, string text, Control control) { flow.Controls.Add(new Label { Text = text, AutoSize = true, Margin = new Padding(0, 4, 0, 3) }); control.Margin = new Padding(0, 0, 0, 8); flow.Controls.Add(control); }

    private void WireEvents()
    {
        _queue.SelectedIndexChanged += async (_, _) => await ShowSelectedAsync();
        _queue.DragEnter += DragEnterFiles; _queue.DragDrop += DropFiles; DragEnter += DragEnterFiles; DragDrop += DropFiles;
        _previousPage.Click += async (_, _) => { if (_currentPage > 0) { _currentPage--; await RenderPreviewAsync(); } };
        _nextPage.Click += async (_, _) => { var item = SelectedItem; if (item is not null && _currentPage < item.PageCount - 1) { _currentPage++; await RenderPreviewAsync(); } };
        _printer.SelectedIndexChanged += (_, _) => RefreshPrinterDetails();
        _paper.SelectedIndexChanged += (_, _) => { if (_printer.SelectedItem is string p) { _preview.PaperAspectRatio = PrinterService.GetPaperAspectRatio(p, _paper.Text); _preview.PaperSizeMillimeters = PrinterService.GetPaperSizeMillimeters(p, _paper.Text); _preview.Invalidate(); } };
        _scale.SelectedIndexChanged += (_, _) => { _preview.ScaleMode = SelectedScaleMode; _preview.Invalidate(); };
        _orientation.SelectedIndexChanged += (_, _) => { _preview.Orientation = SelectedOrientation; _preview.Invalidate(); };
        foreach (var margin in new[] { _marginLeft, _marginRight, _marginTop, _marginBottom }) margin.ValueChanged += (_, _) => UpdatePreviewMargins();
        _color.SelectedIndexChanged += async (_, _) => await RenderPreviewAsync();
        _printButton.Click += async (_, _) => await StartPrintAsync(retryOnly: false);
        _retryButton.Click += async (_, _) => await StartPrintAsync(retryOnly: true);
        _cancelButton.Click += (_, _) =>
        {
            _printCancellation?.Cancel();
            _cancelButton.Enabled = false;
            _status.Text = "当前文件提交结束后停止";
        };
    }

    private PrintItem? SelectedItem => _queue.SelectedIndices.Count == 1 ? _items[_queue.SelectedIndices[0]] : null;
    private ImageScaleMode SelectedScaleMode => (ImageScaleMode)Math.Max(0, _scale.SelectedIndex);
    private PageOrientationMode SelectedOrientation => (PageOrientationMode)Math.Max(0, _orientation.SelectedIndex);

    private void LoadSettingsAndPrinters()
    {
        _savedSettings = _settingsService.Load();
        _copies.Value = Math.Clamp(_savedSettings.Copies, 1, 99); _duplex.SelectedIndex = (int)_savedSettings.Duplex; _orientation.SelectedIndex = (int)_savedSettings.Orientation; _scale.SelectedIndex = (int)_savedSettings.ScaleMode;
        _marginLeft.Value = Math.Clamp(_savedSettings.MarginLeftMm, 0, 50); _marginRight.Value = Math.Clamp(_savedSettings.MarginRightMm, 0, 50); _marginTop.Value = Math.Clamp(_savedSettings.MarginTopMm, 0, 50); _marginBottom.Value = Math.Clamp(_savedSettings.MarginBottomMm, 0, 50);
        UpdatePreviewMargins();
        RefreshPrinters();
    }

    private void RefreshPrinters()
    {
        var printers = PrinterService.GetPrinters(); _printer.Items.Clear();
        foreach (var p in printers) _printer.Items.Add(p.Name);
        var wanted = printers.FindIndex(p => p.Name == _savedSettings.LastPrinter);
        _printer.SelectedIndex = wanted >= 0 ? wanted : printers.Count > 0 ? 0 : -1;
        if (printers.Count == 0) _printerStatus.Text = "未检测到打印机驱动";
    }

    private void UpdatePreviewMargins()
    {
        _preview.MarginLeftMm = _marginLeft.Value; _preview.MarginRightMm = _marginRight.Value;
        _preview.MarginTopMm = _marginTop.Value; _preview.MarginBottomMm = _marginBottom.Value;
        _preview.Invalidate();
    }

    private void RefreshPrinterDetails()
    {
        if (_printer.SelectedItem is not string name) return;
        var info = PrinterService.GetPrinters().FirstOrDefault(p => p.Name == name);
        _printerStatus.Text = info?.StatusText ?? "状态未知"; _printerStatus.ForeColor = info?.IsValid == true ? Color.SeaGreen : Color.Firebrick;
        _paper.Items.Clear(); foreach (var paper in PrinterService.GetPaperNames(name)) _paper.Items.Add(paper);
        var a4 = _paper.Items.Cast<string>().Select((x, i) => (x, i)).FirstOrDefault(x => x.x.Contains("A4", StringComparison.OrdinalIgnoreCase));
        _paper.SelectedIndex = a4.x is not null ? a4.i : _paper.Items.Count > 0 ? 0 : -1;
    }

    private void AddFiles()
    {
        using var dialog = new OpenFileDialog { Filter = $"支持的文件|*.pdf;*.jpg;*.jpeg;*.png;*.bmp;*.tif;*.tiff;{OfficeConverter.FilePatterns}|Office 文件|{OfficeConverter.FilePatterns}", Multiselect = true };
        if (dialog.ShowDialog(this) == DialogResult.OK) _ = AddPathsAsync(dialog.FileNames);
    }

    private void AddFolder()
    {
        using var dialog = new FolderBrowserDialog { Description = "选择包含 PDF、图片或 Office 文件的文件夹", UseDescriptionForTitle = true };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var paths = Directory.EnumerateFiles(dialog.SelectedPath, "*.*", SearchOption.AllDirectories).Where(IsSupported).ToArray(); _ = AddPathsAsync(paths);
    }

    private async Task AddPathsAsync(IEnumerable<string> paths)
    {
        if (_printCancellation is not null || _importing) return;
        _importing = true;
        try
        {
            var unique = paths.Where(File.Exists).Where(IsSupported).Select(Path.GetFullPath)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Where(path => _items.All(item => !item.FilePath.Equals(path, StringComparison.OrdinalIgnoreCase))).ToArray();
            foreach (var path in unique)
            {
                var item = new PrintItem { FilePath = path, Status = "读取中" };
                _items.Add(item);
                AddRow(item);
                try
                {
                    if (item.IsOffice)
                    {
                        _status.Text = $"正在转换 Office 文件：{item.FileName}";
                        _officeTemp ??= Directory.CreateTempSubdirectory("PrintFlow-Office-");
                        var pdf = Path.Combine(_officeTemp.FullName, $"{Guid.NewGuid():N}.pdf");
                        await OfficeConverter.ConvertAsync(path, pdf);
                        item.PageCount = await Task.Run(() => _renderer.GetPageCount(pdf));
                        item.ConvertedPdfPath = pdf;
                    }
                    else item.PageCount = await Task.Run(() => _renderer.GetPageCount(path));
                    item.Status = "就绪";
                }
                catch (Exception ex)
                {
                    item.Status = "无法读取";
                    item.PageCount = 0;
                    _queue.Items[_items.IndexOf(item)].ToolTipText = ex.Message;
                    _settingsService.Log($"LOAD_FAILED\t{path}\t{ex.Message}");
                }
                UpdateRows();
            }
            if (_queue.Items.Count > 0 && _queue.SelectedIndices.Count == 0) _queue.Items[0].Selected = true;
        }
        catch (Exception ex) { _status.Text = $"导入失败：{ex.Message}"; }
        finally
        {
            _importing = false;
            UpdateSummary();
        }
    }

    private static bool IsSupported(string p) => !Path.GetFileName(p).StartsWith("~$", StringComparison.Ordinal) &&
        (OfficeConverter.GetApplication(p) is not null ||
         new[] { ".pdf", ".jpg", ".jpeg", ".png", ".bmp", ".tif", ".tiff" }.Contains(Path.GetExtension(p), StringComparer.OrdinalIgnoreCase));
    private void AddRow(PrintItem item) { var row = new ListViewItem(item.FileName); row.SubItems.Add(item.Type); row.SubItems.Add(item.PageCount.ToString()); row.SubItems.Add(item.Status); _queue.Items.Add(row); }
    private void UpdateRows() { for (var i = 0; i < _items.Count; i++) { _queue.Items[i].SubItems[2].Text = _items[i].PageCount.ToString(); _queue.Items[i].SubItems[3].Text = _items[i].Status; } }
    private void UpdateSummary()
    {
        _summary.Text = $"{_items.Count} 个文件 · {_items.Sum(i => i.PageCount)} 页";
        _retryButton.Enabled = _printCancellation is null && _items.Any(item => item.CanRetry);
    }

    private async Task ShowSelectedAsync() { _currentPage = 0; await RenderPreviewAsync(); }
    private async Task RenderPreviewAsync()
    {
        var item = SelectedItem; var version = ++_previewVersion;
        if (item is null || item.PageCount == 0 || item.Status == "读取中")
        {
            _preview.PreviewImage = null; _pageLabel.Text = "— / —";
            if (item?.PageCount == 0) _status.Text = _queue.SelectedItems[0].ToolTipText;
            return;
        }
        _status.Text = $"正在生成预览：{item.FileName}";
        try
        {
            var page = _currentPage;
            var grayscale = _color.SelectedIndex == 1;
            var image = await Task.Run(() => _renderer.Render(item.RenderPath, page, 125, grayscale));
            if (version != _previewVersion) { image.Dispose(); return; }
            _preview.IsPdf = item.IsPdf; _preview.ScaleMode = SelectedScaleMode; _preview.Orientation = SelectedOrientation; _preview.PreviewImage = image;
            _pageLabel.Text = $"{_currentPage + 1} / {item.PageCount}"; _previousPage.Enabled = _currentPage > 0; _nextPage.Enabled = _currentPage < item.PageCount - 1; _status.Text = "预览已更新";
        }
        catch (Exception ex) { if (version == _previewVersion) { _preview.PreviewImage = null; _status.Text = $"预览失败：{ex.Message}"; } }
    }

    private async Task StartPrintAsync(bool retryOnly)
    {
        if (_printCancellation is not null) return;
        if (_items.Count == 0) { MessageBox.Show(this, "请先添加文件。", "PrintFlow", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        if (_printer.SelectedItem is not string printerName) { MessageBox.Show(this, "请选择打印机。", "PrintFlow", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
        if (_importing) { _status.Text = "请等待文件读取完成"; return; }
        var batch = _items.Where(item => (!item.IsOffice || item.ConvertedPdfPath is not null) && (!retryOnly || item.CanRetry)).ToArray();
        if (batch.Length == 0) { _status.Text = "没有可打印的文件，请检查导入结果"; return; }
        var options = new PrintOptions { PrinterName = printerName, Copies = (int)_copies.Value, PaperName = _paper.Text, Orientation = SelectedOrientation, Duplex = (DuplexMode)_duplex.SelectedIndex, Color = (ColorMode)_color.SelectedIndex, ScaleMode = SelectedScaleMode, PageRange = _pageRange.Text.Trim(), MarginLeftMm = _marginLeft.Value, MarginRightMm = _marginRight.Value, MarginTopMm = _marginTop.Value, MarginBottomMm = _marginBottom.Value };
        var action = retryOnly ? "重试失败项" : "批量打印";
        var repeat = batch.Count(item => item.Status is "已发送" or "待核对");
        var repeatNotice = repeat > 0 ? $"\n其中 {repeat} 个文件已发送或待核对，继续可能重复打印。" : "";
        var skippedOffice = _items.Count(item => item.IsOffice && item.ConvertedPdfPath is null);
        if (skippedOffice > 0) repeatNotice += $"\n跳过 {skippedOffice} 个转换失败的 Office 文件。";
        if (MessageBox.Show(this, $"打印机：{printerName}\n文件：{batch.Length} 个\n份数：{options.Copies}\n单双面：{_duplex.Text}{repeatNotice}\n\n是否开始？", $"确认{action}", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        _printCancellation = new(); _printButton.Enabled = false; _retryButton.Enabled = false; _cancelButton.Enabled = true; _progress.Maximum = batch.Length; _progress.Value = 0;
        var progress = new Progress<PrintProgress>(p => { _progress.Value = Math.Min(p.Completed, _progress.Maximum); _status.Text = $"{p.Message}：{p.FileName}（{p.Completed}/{p.Total}）"; UpdateRows(); });
        try
        {
            var result = await _printService.PrintBatchAsync(batch, options, progress, _printCancellation.Token);
            _status.Text = $"已发送 {result.Sent} · 失败 {result.Failed} · 待核对 {result.Uncertain} · 未处理 {result.Remaining}";
            var details = result.Uncertain > 0 ? "\n待核对的文件可能已提交部分页面，请查看打印队列。" : "";
            if (result.Failed > 0 || result.Uncertain > 0)
                details += $"\n日志：{_settingsService.GetLogPath()}";
            MessageBox.Show(this, _status.Text + details, "批量打印结果", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { _status.Text = ex.Message; MessageBox.Show(this, ex.Message, "打印失败", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        finally { _printButton.Enabled = true; _cancelButton.Enabled = false; _printCancellation.Dispose(); _printCancellation = null; UpdateRows(); UpdateSummary(); }
    }

    private void RemoveSelected() { if (_printCancellation is not null) return; foreach (int index in _queue.SelectedIndices.Cast<int>().OrderDescending()) { _items.RemoveAt(index); _queue.Items.RemoveAt(index); } UpdateSummary(); }
    private void ClearQueue() { if (_printCancellation is not null) return; _items.Clear(); _queue.Items.Clear(); _preview.PreviewImage = null; UpdateSummary(); }
    private void MoveSelected(int delta) { if (_printCancellation is not null || _queue.SelectedIndices.Count != 1) return; var from = _queue.SelectedIndices[0]; var to = from + delta; if (to < 0 || to >= _items.Count) return; (_items[from], _items[to]) = (_items[to], _items[from]); var row = _queue.Items[from]; _queue.Items.RemoveAt(from); _queue.Items.Insert(to, row); row.Selected = true; }
    private void DragEnterFiles(object? sender, DragEventArgs e) { if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true) e.Effect = DragDropEffects.Copy; }
    private void DropFiles(object? sender, DragEventArgs e) { if (e.Data?.GetData(DataFormats.FileDrop) is string[] paths) _ = AddPathsAsync(paths.SelectMany(p => Directory.Exists(p) ? Directory.EnumerateFiles(p, "*.*", SearchOption.AllDirectories) : [p])); }
    private void SaveSettings() { _settingsService.Save(new() { LastPrinter = _printer.Text, Copies = (int)_copies.Value, Duplex = (DuplexMode)Math.Max(0, _duplex.SelectedIndex), Orientation = SelectedOrientation, ScaleMode = SelectedScaleMode, MarginLeftMm = _marginLeft.Value, MarginRightMm = _marginRight.Value, MarginTopMm = _marginTop.Value, MarginBottomMm = _marginBottom.Value }); }
}

internal static class ListExtensions
{
    public static int FindIndex<T>(this IReadOnlyList<T> source, Func<T, bool> predicate) { for (var i = 0; i < source.Count; i++) if (predicate(source[i])) return i; return -1; }
}
