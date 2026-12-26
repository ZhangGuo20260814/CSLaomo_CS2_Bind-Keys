using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace Cs2BindTool
{
    public sealed class DeveloperSettingsForm : Form
    {
        private readonly AppPaths _paths;
        private DataGridView _keyGrid;
        private DataGridView _instructionGrid;
        private TabControl _tabs;
        private TextBox _keySearch;
        private RoundedButton _keyFilterButton;
        private ContextMenuStrip _keyFilterMenu;
        private TextBox _instructionSearch;
        private RoundedButton _categoryFilterButton;
        private ContextMenuStrip _categoryFilterMenu;
        private bool _filterLoading;
        private string _loadWarning = "";

        public bool Saved { get; private set; }

        public DeveloperSettingsForm(AppPaths paths)
        {
            _paths = paths;
            Text = "设置 · 开发者";
            ClientSize = new Size(1180, 730);
            MinimumSize = new Size(980, 620);
            UiHelpers.ConfigureForm(this);
            _keyFilterMenu = new ContextMenuStrip();
            _categoryFilterMenu = new ContextMenuStrip();
            FormClosed += delegate
            {
                if (_keyFilterMenu != null)
                {
                    _keyFilterMenu.Dispose();
                }
                if (_categoryFilterMenu != null)
                {
                    _categoryFilterMenu.Dispose();
                }
            };
            BuildInterface();
            LoadPresetData();
        }

        private void BuildInterface()
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.BackColor = AppColors.Bg;
            root.Padding = new Padding(18, 14, 18, 14);
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
            Controls.Add(root);

            TableLayoutPanel header = new TableLayoutPanel();
            header.Dock = DockStyle.Fill;
            header.BackColor = Color.Transparent;
            header.ColumnCount = 1;
            header.RowCount = 1;
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.Controls.Add(header, 0, 0);

            TableLayoutPanel titles = new TableLayoutPanel();
            titles.Dock = DockStyle.Fill;
            titles.BackColor = Color.Transparent;
            titles.ColumnCount = 1;
            titles.RowCount = 2;
            titles.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            titles.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            header.Controls.Add(titles, 0, 0);
            Label title = UiHelpers.MakeLabel("设置 · 开发者", UiFonts.Title,
                AppColors.Text);
            title.Font = new Font(UiFonts.Title.FontFamily, 18F, FontStyle.Bold);
            titles.Controls.Add(title, 0, 0);
            titles.Controls.Add(UiHelpers.MakeLabel(
                "管理按键专属代码预设和全局指令预设，保存后主界面立即重新加载。",
                UiFonts.Subtitle, AppColors.Muted), 0, 1);

            _tabs = new TabControl();
            _tabs.Dock = DockStyle.Fill;
            _tabs.Font = UiFonts.Body;
            _tabs.Padding = new Point(18, 8);
            root.Controls.Add(_tabs, 0, 1);

            TabPage keyPage = new TabPage("按键专属预设");
            keyPage.BackColor = AppColors.Bg;
            keyPage.Padding = new Padding(8);
            _tabs.TabPages.Add(keyPage);
            BuildKeyPage(keyPage);

            TabPage instructionPage = new TabPage("全局指令预设");
            instructionPage.BackColor = AppColors.Bg;
            instructionPage.Padding = new Padding(8);
            _tabs.TabPages.Add(instructionPage);
            BuildInstructionPage(instructionPage);

            TabPage batchPage = new TabPage("批量修改");
            batchPage.BackColor = AppColors.Bg;
            batchPage.Padding = new Padding(8);
            _tabs.TabPages.Add(batchPage);
            BuildBatchEditPage(batchPage);

            FlowLayoutPanel footer = new FlowLayoutPanel();
            footer.Dock = DockStyle.Fill;
            footer.FlowDirection = FlowDirection.RightToLeft;
            footer.WrapContents = false;
            footer.BackColor = Color.Transparent;
            footer.Padding = new Padding(0, 6, 0, 0);
            root.Controls.Add(footer, 0, 2);

            RoundedButton saveButton = CreateButton("保存全部", ButtonKind.Primary, 118);
            saveButton.Height = 36;
            saveButton.Click += SaveAll;
            footer.Controls.Add(saveButton);

            RoundedButton cancelButton = CreateButton("取消", ButtonKind.Normal, 92);
            cancelButton.Height = 36;
            cancelButton.Click += delegate
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };
            footer.Controls.Add(cancelButton);
        }

        internal void SelectTabForCapture(int index)
        {
            if (_tabs != null && index >= 0 && index < _tabs.TabPages.Count)
            {
                _tabs.SelectedIndex = index;
            }
        }

        private void BuildKeyPage(TabPage page)
        {
            RoundedPanel card = new RoundedPanel();
            card.Dock = DockStyle.Fill;
            card.Padding = new Padding(12);
            page.Controls.Add(card);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.BackColor = Color.Transparent;
            layout.ColumnCount = 1;
            layout.RowCount = 3;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            card.Controls.Add(layout);

            FlowLayoutPanel toolbar = new FlowLayoutPanel();
            toolbar.Dock = DockStyle.Fill;
            toolbar.WrapContents = false;
            toolbar.BackColor = Color.Transparent;
            layout.Controls.Add(toolbar, 0, 0);

            toolbar.Controls.Add(MakeCaption("搜索"));
            _keySearch = MakeSearchBox();
            _keySearch.TextChanged += delegate { ApplyKeyFilter(); };
            toolbar.Controls.Add(_keySearch);
            toolbar.Controls.Add(MakeCaption("按键"));
            _keyFilterButton = CreateButton("全部按键", ButtonKind.Normal, 126);
            _keyFilterButton.Height = 30;
            _keyFilterButton.Margin = new Padding(3, 4, 8, 4);
            _keyFilterButton.Font = UiFonts.Small;
            _keyFilterButton.Click += ShowKeyFilterMenu;
            toolbar.Controls.Add(_keyFilterButton);
            toolbar.Controls.Add(MakeToolbarButton("新增", AddKeyPreset));
            toolbar.Controls.Add(MakeToolbarButton("复制", DuplicateKeyPreset));
            toolbar.Controls.Add(MakeToolbarButton("删除", DeleteSelectedKeyPreset));
            toolbar.Controls.Add(MakeToolbarButton("上移", delegate { MoveSelectedRow(_keyGrid, -1); }));
            toolbar.Controls.Add(MakeToolbarButton("下移", delegate { MoveSelectedRow(_keyGrid, 1); }));

            _keyGrid = CreateGrid();
            DataGridViewTextBoxColumn fixedCode = AddTextColumn(_keyGrid,
                "FixedCode", "固定代码", 80);
            fixedCode.Visible = false;
            DataGridViewTextBoxColumn keyLabel = AddTextColumn(_keyGrid,
                "KeyLabel", "按键", 105);
            keyLabel.ReadOnly = true;
            AddTextColumn(_keyGrid, "PresetName", "预设名称", 125);
            AddTextColumn(_keyGrid, "KeyCode", "键位代码", 120);
            AddTextColumn(_keyGrid, "Command", "绑定指令", 220);
            AddTextColumn(_keyGrid, "Description", "说明", 190);
            AddTextColumn(_keyGrid, "Category", "分类", 90);
            DataGridViewCheckBoxColumn enabled = new DataGridViewCheckBoxColumn();
            enabled.Name = "Enabled";
            enabled.HeaderText = "启用";
            enabled.Width = 60;
            enabled.TrueValue = true;
            enabled.FalseValue = false;
            _keyGrid.Columns.Add(enabled);
            DataGridViewTextBoxColumn sort = new DataGridViewTextBoxColumn();
            sort.Name = "SortOrder";
            sort.HeaderText = "排序";
            sort.Width = 62;
            _keyGrid.Columns.Add(sort);
            layout.Controls.Add(_keyGrid, 0, 1);

            Label hint = UiHelpers.MakeLabel(
                "每个键盘按键都预置了固定行；“按键”列不可改，键位代码和其他预设内容可以单独修改。",
                UiFonts.Small, AppColors.Muted);
            hint.TextAlign = ContentAlignment.MiddleLeft;
            layout.Controls.Add(hint, 0, 2);
        }

        private void BuildInstructionPage(TabPage page)
        {
            RoundedPanel card = new RoundedPanel();
            card.Dock = DockStyle.Fill;
            card.Padding = new Padding(12);
            page.Controls.Add(card);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.BackColor = Color.Transparent;
            layout.ColumnCount = 1;
            layout.RowCount = 3;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            card.Controls.Add(layout);

            FlowLayoutPanel toolbar = new FlowLayoutPanel();
            toolbar.Dock = DockStyle.Fill;
            toolbar.WrapContents = false;
            toolbar.BackColor = Color.Transparent;
            layout.Controls.Add(toolbar, 0, 0);
            toolbar.Controls.Add(MakeCaption("搜索"));
            _instructionSearch = MakeSearchBox();
            _instructionSearch.TextChanged += delegate { ApplyInstructionFilter(); };
            toolbar.Controls.Add(_instructionSearch);
            toolbar.Controls.Add(MakeCaption("分类"));
            _categoryFilterButton = CreateButton("全部分类", ButtonKind.Normal, 112);
            _categoryFilterButton.Height = 30;
            _categoryFilterButton.Margin = new Padding(3, 4, 8, 4);
            _categoryFilterButton.Font = UiFonts.Small;
            _categoryFilterButton.Click += ShowCategoryFilterMenu;
            toolbar.Controls.Add(_categoryFilterButton);
            toolbar.Controls.Add(MakeToolbarButton("新增", AddInstructionPreset));
            toolbar.Controls.Add(MakeToolbarButton("复制", DuplicateInstructionPreset));
            toolbar.Controls.Add(MakeToolbarButton("删除", DeleteSelectedInstructionPreset));
            toolbar.Controls.Add(MakeToolbarButton("上移", delegate { MoveSelectedRow(_instructionGrid, -1); }));
            toolbar.Controls.Add(MakeToolbarButton("下移", delegate { MoveSelectedRow(_instructionGrid, 1); }));

            _instructionGrid = CreateGrid();
            AddTextColumn(_instructionGrid, "Category", "分类", 90);
            AddTextColumn(_instructionGrid, "SubCategory", "子分类", 110);
            AddTextColumn(_instructionGrid, "Command", "指令", 260);
            AddTextColumn(_instructionGrid, "Description", "中文说明", 230);
            AddTextColumn(_instructionGrid, "Condition", "使用条件", 150);
            AddTextColumn(_instructionGrid, "Risk", "风险等级", 105);
            DataGridViewCheckBoxColumn enabled = new DataGridViewCheckBoxColumn();
            enabled.Name = "Enabled";
            enabled.HeaderText = "启用";
            enabled.Width = 60;
            enabled.TrueValue = true;
            enabled.FalseValue = false;
            _instructionGrid.Columns.Add(enabled);
            AddTextColumn(_instructionGrid, "Source", "来源", 90);
            layout.Controls.Add(_instructionGrid, 0, 1);

            Label hint = UiHelpers.MakeLabel(
                "这里直接修改主界面左侧使用的全局指令预设；停用的项目不会出现在主界面。",
                UiFonts.Small, AppColors.Muted);
            hint.TextAlign = ContentAlignment.MiddleLeft;
            layout.Controls.Add(hint, 0, 2);
        }

        private void BuildBatchEditPage(TabPage page)
        {
            RoundedPanel card = new RoundedPanel();
            card.Dock = DockStyle.Fill;
            card.Padding = new Padding(18, 14, 18, 14);
            page.Controls.Add(card);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.BackColor = Color.Transparent;
            layout.ColumnCount = 1;
            layout.RowCount = 8;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            card.Controls.Add(layout);

            TableLayoutPanel titleRow = new TableLayoutPanel();
            titleRow.Dock = DockStyle.Fill;
            titleRow.BackColor = Color.Transparent;
            titleRow.ColumnCount = 2;
            titleRow.RowCount = 1;
            titleRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            titleRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 126F));
            layout.Controls.Add(titleRow, 0, 0);
            titleRow.Controls.Add(UiHelpers.MakeLabel(
                "批量修改本地预设文件", UiFonts.Section, AppColors.Text), 0, 0);

            RoundedButton reloadButton = CreateButton("重新加载文件",
                ButtonKind.Normal, 120);
            reloadButton.Height = 32;
            reloadButton.Dock = DockStyle.Fill;
            reloadButton.Margin = new Padding(4, 3, 0, 3);
            reloadButton.Click += delegate
            {
                if (MessageBox.Show(this,
                    "重新加载会丢弃表格中尚未保存的修改，是否继续？",
                    "重新加载预设", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) ==
                    DialogResult.Yes)
                {
                    LoadPresetData();
                }
            };
            titleRow.Controls.Add(reloadButton, 1, 0);

            string keyPath = KeyPresetStore.GetPath(_paths.Root);
            string instructionPath = InstructionPresetStore.GetPath(_paths.Root);
            AddBatchFileSection(layout, 1, "按键专属预设文件",
                "键位预设.csv", keyPath);
            AddBatchFileSection(layout, 4, "全局指令预设文件",
                "指令预设.csv", instructionPath);

            Label hint = UiHelpers.MakeLabel(
                "可直接用 Excel 或文本编辑器批量修改 CSV。保存时请使用 UTF-8 编码；" +
                "修改完成后点击“重新加载文件”。",
                UiFonts.Small, AppColors.Muted);
            hint.TextAlign = ContentAlignment.TopLeft;
            hint.Padding = new Padding(0, 16, 0, 0);
            layout.Controls.Add(hint, 0, 7);
        }

        private void AddBatchFileSection(TableLayoutPanel layout, int startRow,
            string title, string fileName, string path)
        {
            Label titleLabel = UiHelpers.MakeLabel(title + "  ·  " + fileName,
                UiFonts.BodyBold, AppColors.Text);
            layout.Controls.Add(titleLabel, 0, startRow);

            Label pathLabel = UiHelpers.MakeLabel(path, UiFonts.Small, AppColors.Muted);
            pathLabel.AutoEllipsis = true;
            pathLabel.Padding = new Padding(2, 0, 0, 0);
            layout.Controls.Add(pathLabel, 0, startRow + 1);

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Fill;
            actions.WrapContents = false;
            actions.BackColor = Color.Transparent;
            actions.Margin = new Padding(0);
            layout.Controls.Add(actions, 0, startRow + 2);

            RoundedButton openFile = CreateButton("打开文件", ButtonKind.Primary, 92);
            openFile.Height = 32;
            openFile.Margin = new Padding(0, 4, 8, 4);
            openFile.Click += delegate { OpenLocalPresetFile(path); };
            actions.Controls.Add(openFile);

            RoundedButton openDirectory = CreateButton("打开所在目录",
                ButtonKind.Normal, 112);
            openDirectory.Height = 32;
            openDirectory.Margin = new Padding(0, 4, 0, 4);
            openDirectory.Click += delegate { OpenLocalPresetDirectory(path); };
            actions.Controls.Add(openDirectory);
        }

        private void OpenLocalPresetFile(string path)
        {
            if (!File.Exists(path))
            {
                MessageBox.Show(this, "预设文件不存在：" + path, "文件不存在",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo();
                startInfo.FileName = path;
                startInfo.UseShellExecute = true;
                Process.Start(startInfo);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "无法打开预设文件：" + ex.Message, "打开失败",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenLocalPresetDirectory(string path)
        {
            try
            {
                Process.Start("explorer.exe", "/select,\"" + path + "\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "无法打开预设目录：" + ex.Message, "打开失败",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadPresetData()
        {
            List<string> warnings = new List<string>();
            _filterLoading = true;
            try
            {
                _keyGrid.Rows.Clear();
                PresetLoadResult<KeyPreset> keyResult =
                    KeyPresetStore.TryLoad(_paths.Root);
                List<KeyPreset> keyRows = keyResult.Success
                    ? KeyPresetStore.EnsureDefaults(_paths.Root, keyResult.Items)
                    : KeyPresetStore.EnsureDefaults(_paths.Root,
                        new List<KeyPreset>());
                if (!keyResult.Success)
                {
                    warnings.Add(keyResult.Error);
                }
                foreach (KeyPreset preset in keyRows)
                {
                    _keyGrid.Rows.Add(preset.FixedCode, preset.KeyLabel,
                        preset.Name, preset.KeyCode, preset.Command,
                        preset.Description, preset.Category, preset.Enabled,
                        preset.SortOrder);
                }

                _instructionGrid.Rows.Clear();
                PresetLoadResult<InstructionChoice> instructionResult =
                    InstructionPresetStore.TryLoad(_paths.Root);
                List<InstructionChoice> instructionRows = instructionResult.Success
                    ? instructionResult.Items : Catalog.CreateInstructions();
                if (!instructionResult.Success)
                {
                    warnings.Add(instructionResult.Error);
                }
                foreach (InstructionChoice choice in instructionRows)
                {
                    _instructionGrid.Rows.Add(choice.Category, choice.SubCategory,
                        choice.Command, choice.Description, choice.Condition,
                        choice.Risk, choice.Enabled, choice.Source);
                }
                RefreshFilters();
            }
            finally
            {
                _filterLoading = false;
            }
            _loadWarning = string.Join(Environment.NewLine, warnings);
            if (Visible && _loadWarning.Length > 0)
            {
                ShowLoadWarnings();
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            ShowLoadWarnings();
        }

        private void ShowLoadWarnings()
        {
            if (_loadWarning.Length == 0)
            {
                return;
            }
            string warning = _loadWarning;
            _loadWarning = "";
            MessageBox.Show(this,
                "部分预设文件无法读取。当前显示的是安全备用数据，保存前请先修复原文件。" +
                Environment.NewLine + Environment.NewLine + warning,
                "预设文件读取失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void RefreshFilters()
        {
            _filterLoading = true;
            try
            {
                _keyFilterButton.Text = "全部按键";
                _categoryFilterButton.Text = "全部分类";
            }
            finally
            {
                _filterLoading = false;
            }
        }

        private void ShowKeyFilterMenu(object sender, EventArgs e)
        {
            HashSet<string> keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            keys.Add("全部按键");
            foreach (DataGridViewRow row in _keyGrid.Rows)
            {
                if (!row.IsNewRow && row.Cells["KeyLabel"].Value != null)
                {
                    string label = Convert.ToString(row.Cells["KeyLabel"].Value);
                    if (!string.IsNullOrWhiteSpace(label))
                    {
                        keys.Add(label);
                    }
                }
            }
            List<string> sortedKeys = new List<string>(keys);
            sortedKeys.Sort(delegate(string left, string right)
            {
                if (left == "全部按键") return -1;
                if (right == "全部按键") return 1;
                return string.Compare(left, right, StringComparison.OrdinalIgnoreCase);
            });
            _keyFilterMenu.Items.Clear();
            foreach (string key in sortedKeys)
            {
                string selected = key;
                ToolStripMenuItem item = new ToolStripMenuItem(key);
                item.Click += delegate
                {
                    _keyFilterButton.Text = selected;
                    ApplyKeyFilter();
                };
                _keyFilterMenu.Items.Add(item);
            }
            _keyFilterMenu.Show(_keyFilterButton,
                new Point(0, _keyFilterButton.Height));
        }

        private void ShowCategoryFilterMenu(object sender, EventArgs e)
        {
            HashSet<string> categories = new HashSet<string>(StringComparer.Ordinal);
            categories.Add("全部分类");
            foreach (DataGridViewRow row in _instructionGrid.Rows)
            {
                if (!row.IsNewRow && row.Cells["Category"].Value != null)
                {
                    categories.Add(Convert.ToString(row.Cells["Category"].Value));
                }
            }
            foreach (string category in InstructionPresetStore.GetCategories(
                ReadInstructionChoices(false)))
            {
                if (category != "全部")
                {
                    categories.Add(category);
                }
            }
            List<string> sortedCategories = new List<string>(categories);
            sortedCategories.Sort(delegate(string left, string right)
            {
                if (left == "全部分类") return -1;
                if (right == "全部分类") return 1;
                return string.Compare(left, right, StringComparison.Ordinal);
            });
            _categoryFilterMenu.Items.Clear();
            foreach (string category in sortedCategories)
            {
                string selected = category;
                ToolStripMenuItem item = new ToolStripMenuItem(category);
                item.Click += delegate
                {
                    _categoryFilterButton.Text = selected;
                    ApplyInstructionFilter();
                };
                _categoryFilterMenu.Items.Add(item);
            }
            _categoryFilterMenu.Show(_categoryFilterButton,
                new Point(0, _categoryFilterButton.Height));
        }

        private void ApplyKeyFilter()
        {
            if (_filterLoading || _keyGrid == null || _keyGrid.Rows.Count == 0)
            {
                return;
            }
            string search = _keySearch.Text.Trim();
            string keyFilter = string.IsNullOrEmpty(_keyFilterButton.Text)
                ? "全部按键" : _keyFilterButton.Text;
            foreach (DataGridViewRow row in _keyGrid.Rows)
            {
                if (row.IsNewRow)
                {
                    continue;
                }
                string key = Convert.ToString(row.Cells["KeyLabel"].Value);
                string haystack = GetRowText(row);
                bool visible = (keyFilter == "全部按键" ||
                    string.Equals(key, keyFilter, StringComparison.OrdinalIgnoreCase)) &&
                    (search.Length == 0 || haystack.IndexOf(search,
                        StringComparison.OrdinalIgnoreCase) >= 0);
                try
                {
                    row.Visible = visible;
                }
                catch
                {
                }
            }
        }

        private DataGridViewRow FindFirstKeyRow(string keyLabel)
        {
            foreach (DataGridViewRow row in _keyGrid.Rows)
            {
                if (!row.IsNewRow &&
                    string.Equals(Convert.ToString(row.Cells["KeyLabel"].Value),
                        keyLabel, StringComparison.Ordinal))
                {
                    return row;
                }
            }
            return null;
        }

        private void ApplyInstructionFilter()
        {
            if (_filterLoading || _instructionGrid == null ||
                _instructionGrid.Rows.Count == 0)
            {
                return;
            }
            string search = _instructionSearch.Text.Trim();
            string category = string.IsNullOrEmpty(_categoryFilterButton.Text)
                ? "全部分类" : _categoryFilterButton.Text;
            foreach (DataGridViewRow row in _instructionGrid.Rows)
            {
                if (row.IsNewRow)
                {
                    continue;
                }
                string rowCategory = Convert.ToString(row.Cells["Category"].Value);
                string haystack = GetRowText(row);
                bool visible = (category == "全部分类" ||
                    string.Equals(rowCategory, category, StringComparison.Ordinal)) &&
                    (search.Length == 0 || haystack.IndexOf(search,
                        StringComparison.OrdinalIgnoreCase) >= 0);
                try
                {
                    row.Visible = visible;
                }
                catch
                {
                }
            }
        }

        private void AddKeyPreset(object sender, EventArgs e)
        {
            int index = _keyGrid.Rows.Add();
            DataGridViewRow row = _keyGrid.Rows[index];
            string selectedLabel = _keyFilterButton.Text;
            DataGridViewRow template = null;
            if (selectedLabel != "全部按键")
            {
                template = FindFirstKeyRow(selectedLabel);
            }
            if (template == null && _keyGrid.CurrentRow != null &&
                !_keyGrid.CurrentRow.IsNewRow)
            {
                template = _keyGrid.CurrentRow;
            }
            if (template == null)
            {
                foreach (DataGridViewRow candidate in _keyGrid.Rows)
                {
                    if (!candidate.IsNewRow)
                    {
                        template = candidate;
                        break;
                    }
                }
            }
            if (template != null)
            {
                row.Cells["FixedCode"].Value = template.Cells["FixedCode"].Value;
                row.Cells["KeyLabel"].Value = template.Cells["KeyLabel"].Value;
                row.Cells["KeyCode"].Value = template.Cells["KeyCode"].Value;
            }
            row.Cells["Enabled"].Value = true;
            row.Cells["Category"].Value = "按键专属";
            row.Cells["SortOrder"].Value = NextSortOrder(row.Cells["FixedCode"].Value);
            _keyGrid.CurrentCell = row.Cells["PresetName"];
            _keyGrid.BeginEdit(true);
        }

        private void DuplicateKeyPreset(object sender, EventArgs e)
        {
            if (_keyGrid.SelectedRows.Count == 0 || _keyGrid.SelectedRows[0].IsNewRow)
            {
                return;
            }
            DataGridViewRow source = _keyGrid.SelectedRows[0];
            int index = _keyGrid.Rows.Add(GetRowValues(source));
            _keyGrid.CurrentCell = _keyGrid.Rows[index].Cells["PresetName"];
        }

        private void DeleteSelectedKeyPreset(object sender, EventArgs e)
        {
            DeleteSelectedRows(_keyGrid);
        }

        private void AddInstructionPreset(object sender, EventArgs e)
        {
            int index = _instructionGrid.Rows.Add();
            DataGridViewRow row = _instructionGrid.Rows[index];
            string category = _categoryFilterButton.Text;
            if (category == "全部分类")
            {
                category = "其他类";
            }
            row.Cells["Category"].Value = category;
            row.Cells["Risk"].Value = "常规";
            row.Cells["Enabled"].Value = true;
            row.Cells["Source"].Value = "开发者设置";
            _instructionGrid.CurrentCell = row.Cells["Command"];
            _instructionGrid.BeginEdit(true);
        }

        private void DuplicateInstructionPreset(object sender, EventArgs e)
        {
            if (_instructionGrid.SelectedRows.Count == 0 ||
                _instructionGrid.SelectedRows[0].IsNewRow)
            {
                return;
            }
            DataGridViewRow source = _instructionGrid.SelectedRows[0];
            int index = _instructionGrid.Rows.Add(GetRowValues(source));
            _instructionGrid.CurrentCell = _instructionGrid.Rows[index].Cells["Command"];
        }

        private void DeleteSelectedInstructionPreset(object sender, EventArgs e)
        {
            DeleteSelectedRows(_instructionGrid);
        }

        private void SaveAll(object sender, EventArgs e)
        {
            _keyGrid.EndEdit();
            _instructionGrid.EndEdit();
            List<KeyPreset> keyPresets;
            List<InstructionChoice> instructions;
            if (!ValidateAndReadKeys(out keyPresets, out instructions))
            {
                return;
            }
            try
            {
                PresetTransaction.Save(_paths.Root, keyPresets, instructions);
                Saved = true;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "保存预设失败：" + ex.Message, "保存失败",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool ValidateAndReadKeys(out List<KeyPreset> presets,
            out List<InstructionChoice> instructions)
        {
            presets = new List<KeyPreset>();
            instructions = new List<InstructionChoice>();
            _keyGrid.ClearSelection();
            foreach (DataGridViewRow row in _keyGrid.Rows)
            {
                if (row.IsNewRow)
                {
                    continue;
                }
                string fixedCode = Cell(row, "FixedCode");
                string keyLabel = Cell(row, "KeyLabel");
                string keyCode = Cell(row, "KeyCode");
                string name = Cell(row, "PresetName");
                string command = Cell(row, "Command");
                string description = Cell(row, "Description");
                if (fixedCode.Length == 0 && keyLabel.Length == 0 &&
                    keyCode.Length == 0 && name.Length == 0 &&
                    command.Length == 0 && description.Length == 0)
                {
                    continue;
                }
                if (!ValidateKeyPreset(row, fixedCode, keyLabel, keyCode,
                    command, description))
                {
                    return false;
                }
                int order;
                if (!int.TryParse(Cell(row, "SortOrder"), out order))
                {
                    order = presets.Count + 1;
                }
                presets.Add(new KeyPreset
                {
                    FixedCode = fixedCode,
                    Key = fixedCode,
                    KeyLabel = keyLabel,
                    KeyCode = keyCode,
                    Name = name,
                    Command = command,
                    Description = description,
                    Category = Cell(row, "Category"),
                    Enabled = BoolCell(row, "Enabled"),
                    SortOrder = order
                });
            }
            presets.Sort(delegate(KeyPreset left, KeyPreset right)
            {
                int compare = string.Compare(left.FixedCode, right.FixedCode,
                    StringComparison.OrdinalIgnoreCase);
                return compare != 0 ? compare :
                    left.SortOrder.CompareTo(right.SortOrder);
            });

            foreach (DataGridViewRow row in _instructionGrid.Rows)
            {
                if (row.IsNewRow)
                {
                    continue;
                }
                string category = Cell(row, "Category");
                string command = Cell(row, "Command");
                string description = Cell(row, "Description");
                if (category.Length == 0 && command.Length == 0 &&
                    description.Length == 0)
                {
                    continue;
                }
                if (!ValidateCommon(row, category, command, description, "Category"))
                {
                    return false;
                }
                instructions.Add(new InstructionChoice
                {
                    Category = category,
                    SubCategory = Cell(row, "SubCategory"),
                    Command = command,
                    Description = description,
                    Condition = Cell(row, "Condition"),
                    Risk = Cell(row, "Risk"),
                    Source = Cell(row, "Source"),
                    Enabled = BoolCell(row, "Enabled"),
                    Display = command + "  ·  " + description
                });
            }
            return true;
        }

        private bool ValidateKeyPreset(DataGridViewRow row, string fixedCode,
            string keyLabel, string keyCode, string command, string description)
        {
            if (fixedCode.Length == 0 || keyLabel.Length == 0)
            {
                ShowRowError(row, "KeyLabel", "固定按键不能为空。");
                return false;
            }
            if (keyCode.Length == 0 ||
                keyCode.IndexOfAny(new char[] { '"', '\r', '\n', '\t', ' ' }) >= 0)
            {
                ShowRowError(row, "KeyCode", "键位代码不能为空或包含空格、引号、换行。");
                return false;
            }
            if (command.IndexOf('"') >= 0 || command.IndexOf('\r') >= 0 ||
                command.IndexOf('\n') >= 0)
            {
                ShowRowError(row, "Command", "绑定指令不能包含双引号或换行。");
                return false;
            }
            if (description.IndexOf('\r') >= 0 || description.IndexOf('\n') >= 0)
            {
                ShowRowError(row, "Description", "说明不能包含换行。");
                return false;
            }
            return true;
        }

        private bool ValidateCommon(DataGridViewRow row, string first,
            string command, string description, string cellName)
        {
            if (first.Length == 0)
            {
                ShowRowError(row, cellName, "该项不能为空。");
                return false;
            }
            if (command.Length == 0)
            {
                ShowRowError(row, "Command", "指令不能为空。");
                return false;
            }
            if (command.IndexOf('"') >= 0 || command.IndexOf('\r') >= 0 ||
                command.IndexOf('\n') >= 0)
            {
                ShowRowError(row, "Command", "指令不能包含双引号或换行。");
                return false;
            }
            if (description.IndexOf('\r') >= 0 || description.IndexOf('\n') >= 0)
            {
                ShowRowError(row, "Description", "说明不能包含换行。");
                return false;
            }
            return true;
        }

        private List<InstructionChoice> ReadInstructionChoices(bool enabledOnly)
        {
            List<InstructionChoice> result = new List<InstructionChoice>();
            if (_instructionGrid == null)
            {
                return result;
            }
            foreach (DataGridViewRow row in _instructionGrid.Rows)
            {
                if (row.IsNewRow)
                {
                    continue;
                }
                bool enabled = BoolCell(row, "Enabled");
                if (enabledOnly && !enabled)
                {
                    continue;
                }
                result.Add(new InstructionChoice
                {
                    Category = Cell(row, "Category"),
                    SubCategory = Cell(row, "SubCategory"),
                    Command = Cell(row, "Command"),
                    Description = Cell(row, "Description"),
                    Condition = Cell(row, "Condition"),
                    Risk = Cell(row, "Risk"),
                    Source = Cell(row, "Source"),
                    Enabled = enabled,
                    Display = Cell(row, "Command") + "  ·  " + Cell(row, "Description")
                });
            }
            return result;
        }

        private static void DeleteSelectedRows(DataGridView grid)
        {
            if (grid.SelectedRows.Count == 0)
            {
                return;
            }
            List<int> indexes = new List<int>();
            foreach (DataGridViewRow row in grid.SelectedRows)
            {
                if (!row.IsNewRow)
                {
                    indexes.Add(row.Index);
                }
            }
            if (indexes.Count == 0)
            {
                return;
            }
            if (MessageBox.Show("确定删除选中的 " + indexes.Count +
                " 条预设吗？", "删除预设", MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) !=
                DialogResult.Yes)
            {
                return;
            }
            indexes.Sort();
            for (int index = indexes.Count - 1; index >= 0; index--)
            {
                grid.Rows.RemoveAt(indexes[index]);
            }
        }

        private static void MoveSelectedRow(DataGridView grid, int direction)
        {
            if (grid.CurrentRow == null || grid.CurrentRow.IsNewRow)
            {
                return;
            }
            int index = grid.CurrentRow.Index;
            int target = index + direction;
            if (target < 0 || target >= grid.Rows.Count - 1)
            {
                return;
            }
            object[] current = GetRowValues(grid.Rows[index]);
            object[] other = GetRowValues(grid.Rows[target]);
            SetRowValues(grid.Rows[index], other);
            SetRowValues(grid.Rows[target], current);
            grid.CurrentCell = grid.Rows[target].Cells[0];
            grid.Rows[target].Selected = true;
        }

        private static object[] GetRowValues(DataGridViewRow row)
        {
            object[] values = new object[row.Cells.Count];
            for (int index = 0; index < row.Cells.Count; index++)
            {
                values[index] = row.Cells[index].Value;
            }
            return values;
        }

        private static void SetRowValues(DataGridViewRow row, object[] values)
        {
            for (int index = 0; index < row.Cells.Count && index < values.Length; index++)
            {
                row.Cells[index].Value = values[index];
            }
        }

        private int NextSortOrder(object keyValue)
        {
            string key = Convert.ToString(keyValue);
            int maximum = 0;
            foreach (DataGridViewRow row in _keyGrid.Rows)
            {
                if (row.IsNewRow ||
                    !string.Equals(Convert.ToString(row.Cells["FixedCode"].Value), key,
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                int value;
                if (int.TryParse(Convert.ToString(row.Cells["SortOrder"].Value),
                    out value))
                {
                    maximum = Math.Max(maximum, value);
                }
            }
            return maximum + 10;
        }

        private static string Cell(DataGridViewRow row, string name)
        {
            return Convert.ToString(row.Cells[name].Value).Trim();
        }

        private static bool BoolCell(DataGridViewRow row, string name)
        {
            object value = row.Cells[name].Value;
            return value == null || value == DBNull.Value ? true : Convert.ToBoolean(value);
        }

        private static string GetRowText(DataGridViewRow row)
        {
            System.Text.StringBuilder text = new System.Text.StringBuilder();
            foreach (DataGridViewCell cell in row.Cells)
            {
                text.Append(Convert.ToString(cell.Value));
                text.Append(' ');
            }
            return text.ToString();
        }

        private static void ShowRowError(DataGridViewRow row, string column, string message)
        {
            MessageBox.Show(message, "请检查开发者预设",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            if (row.DataGridView != null && row.DataGridView.Columns[column] != null)
            {
                row.DataGridView.CurrentCell = row.Cells[column];
                row.DataGridView.BeginEdit(true);
            }
        }

        private static DataGridView CreateGrid()
        {
            DataGridView grid = new DataGridView();
            grid.Dock = DockStyle.Fill;
            grid.BackgroundColor = AppColors.Card;
            grid.BorderStyle = BorderStyle.None;
            grid.AllowUserToAddRows = true;
            grid.AllowUserToDeleteRows = true;
            grid.AllowUserToResizeRows = false;
            grid.RowHeadersVisible = false;
            grid.MultiSelect = true;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
            grid.RowTemplate.Height = 29;
            grid.ColumnHeadersHeight = 34;
            grid.GridColor = ColorTranslator.FromHtml("#E3E8EF");
            grid.DefaultCellStyle.Font = UiFonts.Body;
            grid.DefaultCellStyle.BackColor = AppColors.Card;
            grid.DefaultCellStyle.ForeColor = AppColors.Text;
            grid.DefaultCellStyle.SelectionBackColor = AppColors.PrimarySoft;
            grid.DefaultCellStyle.SelectionForeColor = AppColors.Text;
            grid.AlternatingRowsDefaultCellStyle.BackColor =
                ColorTranslator.FromHtml("#F8FAFC");
            grid.ColumnHeadersDefaultCellStyle.BackColor =
                ColorTranslator.FromHtml("#F1F5F9");
            grid.ColumnHeadersDefaultCellStyle.ForeColor = AppColors.Muted;
            grid.ColumnHeadersDefaultCellStyle.Font = UiFonts.BodyBold;
            grid.EnableHeadersVisualStyles = false;
            return grid;
        }

        private static DataGridViewTextBoxColumn AddTextColumn(DataGridView grid, string name,
            string title, int width)
        {
            DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn();
            column.Name = name;
            column.HeaderText = title;
            column.Width = width;
            column.SortMode = DataGridViewColumnSortMode.NotSortable;
            grid.Columns.Add(column);
            return column;
        }

        private static TextBox MakeSearchBox()
        {
            TextBox box = new TextBox();
            box.Width = 170;
            box.Font = UiFonts.Body;
            box.BorderStyle = BorderStyle.FixedSingle;
            box.Margin = new Padding(3, 6, 8, 6);
            return box;
        }

        private static Label MakeCaption(string text)
        {
            Label label = new Label();
            label.Text = text;
            label.AutoSize = true;
            label.ForeColor = AppColors.Muted;
            label.Font = UiFonts.Small;
            label.Margin = new Padding(4, 10, 2, 4);
            return label;
        }

        private static RoundedButton MakeToolbarButton(string text, EventHandler handler)
        {
            RoundedButton button = CreateButton(text, ButtonKind.Normal, 66);
            button.Height = 30;
            button.Margin = new Padding(3, 4, 3, 4);
            button.Font = UiFonts.Small;
            button.Click += handler;
            return button;
        }

        private static RoundedButton CreateButton(string text, ButtonKind kind, int width)
        {
            RoundedButton button = new RoundedButton();
            button.Text = text;
            button.Kind = kind;
            button.Width = width;
            button.Height = 32;
            button.Font = UiFonts.Body;
            return button;
        }
    }
}
