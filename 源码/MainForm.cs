using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Cs2BindTool
{
    public sealed class MainForm : Form
    {
        private const int EmSetCueBanner = 0x1501;
        private const int CbSetCueBanner = 0x1703;
        private const string CommonCommandsLabel = "常见指令";

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr handle, int message,
            IntPtr parameter, string text);

        private readonly AppPaths _paths;
        private AppSettings _settings;
        private BindService _service;
        private readonly List<KeyChoice> _keyOptions;
        private List<InstructionChoice> _instructionOptions;
        private List<KeyPreset> _keyPresets;
        private readonly List<BindingDraft> _pendingBindings;

        private ComboBox _keyCombo;
        private KeyboardPicker _keyboardPicker;
        private MouseKeyStrip _mouseStrip;
        private Button _categoryButton;
        private ContextMenuStrip _categoryMenu;
        private TextBox _commandSearch;
        private Button _searchCommandButton;
        private ComboBox _commandCombo;
        private RoundedButton _toggleButton;
        private readonly ToolTip _toggleToolTip = new ToolTip();
        private TextBox _descriptionBox;
        private TextBox _previewBox;
        private TextBox _logBox;
        private ListBox _pendingList;
        private Label _pendingCountLabel;
        private RoundedButton _commitButton;
        private Label _selectedKeyLabel;
        private Label _pathLabel;
        private Label _configStateLabel;
        private Label _feedbackLabel;
        private Label _backupPathLabel;
        private RoundedPanel _configPill;
        private RoundedButton _openCfgButton;
        private RoundedButton _undoButton;
        private RoundedButton _addButton;
        private string _lastAutoDescription;
        private string _selectedKeyToken = "";
        private bool _toggleActive;
        private bool _suppressToggleReset;
        private string _toggleOriginalCommand = "";
        private string _toggleGeneratedCommand = "";
        private string _toggleValuesDisplay = "";
        private bool _suppressSearch;
        private string _presetLoadWarning = "";

        public MainForm() : this(AppPaths.ForExecutable())
        {
        }

        internal MainForm(AppPaths paths)
        {
            _paths = paths;
            _settings = AppSettings.Load(_paths);
            _service = new BindService(_settings, _paths);
            _keyOptions = Catalog.CreateKeys();
            List<string> loadWarnings = new List<string>();
            PresetLoadResult<InstructionChoice> instructionResult =
                InstructionPresetStore.TryLoad(_paths.Root);
            if (instructionResult.Success)
            {
                _instructionOptions = InstructionPresetStore.FilterEnabled(
                    instructionResult.Items);
            }
            else
            {
                _instructionOptions = Catalog.CreateInstructions();
                loadWarnings.Add(instructionResult.Error);
            }

            PresetLoadResult<KeyPreset> keyResult =
                KeyPresetStore.TryLoad(_paths.Root);
            if (keyResult.Success)
            {
                int originalCount = keyResult.Items.Count;
                _keyPresets = KeyPresetStore.EnsureDefaults(_paths.Root,
                    keyResult.Items);
                if (_keyPresets.Count != originalCount)
                {
                    try
                    {
                        KeyPresetStore.Save(_paths.Root, _keyPresets);
                    }
                    catch (Exception ex)
                    {
                        loadWarnings.Add("补充默认键位失败：" + ex.Message);
                    }
                }
            }
            else
            {
                _keyPresets = KeyPresetStore.EnsureDefaults(_paths.Root,
                    new List<KeyPreset>());
                loadWarnings.Add(keyResult.Error);
            }
            _presetLoadWarning = string.Join(Environment.NewLine, loadWarnings);
            _pendingBindings = new List<BindingDraft>();

            Text = "Counter-Strike 2一键绑键工具·CS老墨制作";
            Rectangle workingArea = Screen.PrimaryScreen.WorkingArea;
            int initialWidth = Math.Min(1600, Math.Max(900, workingArea.Width - 32));
            int initialHeight = Math.Min(920, Math.Max(620, workingArea.Height - 56));
            ClientSize = new Size(initialWidth, initialHeight);
            MinimumSize = new Size(Math.Min(1080, initialWidth),
                Math.Min(680, initialHeight));
            UiHelpers.ConfigureForm(this);
            KeyPreview = true;

            BuildUi();
            RefreshPendingBindings();
            LoadExistingLog();
            RefreshConfigState();
            UpdatePreview();

            Shown += MainFormShown;
            KeyDown += MainFormKeyDown;
            FormClosed += delegate
            {
                if (_categoryMenu != null)
                {
                    _categoryMenu.Dispose();
                }
            };
        }

        internal void PreparePreviewForCapture()
        {
            _keyboardPicker.SelectToken("KP_2");
            _commandCombo.Text = "say .nobots";
            ApplyAutomaticDescription();
            UpdatePreview();
        }

        internal void PrepareBatchForCapture()
        {
            _keyboardPicker.SelectToken("KP_2");
            _commandCombo.Text = "say .nobots";
            _descriptionBox.Text = "小键盘 2 请求删除所有机器人";
            AddToPending(null, EventArgs.Empty);

            _mouseStrip.SelectToken("MOUSE4");
            _commandCombo.Text = "+voicerecord";
            _descriptionBox.Text = "鼠标侧键 1 按住队内语音";
            AddToPending(null, EventArgs.Empty);

            _keyboardPicker.SelectToken("KP_4");
            _commandCombo.Text = "buy smokegrenade";
            _descriptionBox.Text = "小键盘 4 购买烟雾弹";
            AddToPending(null, EventArgs.Empty);

            SetFeedback("已排入 3 个按键，点击右侧“添加绑定（3）”时统一写入。",
                false);
        }

        internal string RunCategoryMenuDiagnostic()
        {
            try
            {
                if (_categoryMenu == null || _categoryMenu.Items.Count == 0)
                {
                    return "分类菜单为空";
                }
                if (_commandCombo.Items.Count > 0)
                {
                    _commandCombo.SelectedIndex = 0;
                    Application.DoEvents();
                }
                _descriptionBox.Text = "";
                _categoryMenu.Show(_categoryButton,
                    new Point(0, _categoryButton.Height));
                Application.DoEvents();
                foreach (ToolStripItem item in _categoryMenu.Items)
                {
                    ToolStripMenuItem menuItem = item as ToolStripMenuItem;
                    if (menuItem != null &&
                        string.Equals(menuItem.Text, "购买类", StringComparison.Ordinal))
                    {
                        menuItem.PerformClick();
                        Application.DoEvents();
                        return string.Equals(_categoryButton.Text, "购买类",
                            StringComparison.Ordinal) ? "OK" : "分类未更新";
                    }
                }
                return "未找到购买类菜单项";
            }
            catch (Exception ex)
            {
                return ex.ToString();
            }
        }

        internal bool RunInstructionSearchSelfCheck()
        {
            _commandSearch.Text = "bu";
            SearchCommands(null, EventArgs.Empty);
            bool hasMidtier = ComboContains("buy midtier2");
            bool hasRifle = ComboContains("buy rifle4");
            _commandSearch.Text = "步枪";
            SearchCommands(null, EventArgs.Empty);
            bool hasChineseMatch = ComboContains("buy rifle4");
            return hasMidtier && hasRifle && hasChineseMatch;
        }

        internal string RunToggleButtonDiagnostic()
        {
            List<InstructionChoice> originalOptions = _instructionOptions;
            string originalCommand = _commandCombo.Text;
            string originalDescription = _descriptionBox.Text;
            string originalAutoDescription = _lastAutoDescription;
            try
            {
                if (_toggleButton == null)
                {
                    return "未找到循环切换按钮";
                }
                Rectangle categoryBounds = _categoryButton.RectangleToScreen(
                    _categoryButton.ClientRectangle);
                Rectangle toggleBounds = _toggleButton.RectangleToScreen(
                    _toggleButton.ClientRectangle);
                if (toggleBounds.Top < categoryBounds.Bottom ||
                    Math.Abs(toggleBounds.Left - categoryBounds.Left) > 2)
                {
                    return "循环切换未位于常见指令按钮下方";
                }

                List<InstructionChoice> testOptions =
                    new List<InstructionChoice>(originalOptions);
                AddToggleDiagnosticChoice(testOptions, "cl_showpos 0",
                    "关闭坐标、视角和速度显示");
                AddToggleDiagnosticChoice(testOptions, "cl_showpos 1",
                    "显示坐标、视角和速度");
                _instructionOptions = testOptions;

                _commandCombo.Text = "cl_showpos 0";
                UpdateToggleCommandState();
                if (!_toggleButton.Enabled)
                {
                    return "两态显示指令未启用循环切换";
                }

                ToggleCurrentCommand(null, EventArgs.Empty);
                if (!_toggleActive ||
                    !string.Equals(_commandCombo.Text,
                        "toggle cl_showpos 0 1", StringComparison.Ordinal))
                {
                    return "未生成正确的循环指令：" + _commandCombo.Text;
                }

                ToggleCurrentCommand(null, EventArgs.Empty);
                if (_toggleActive ||
                    !string.Equals(_commandCombo.Text, "cl_showpos 0",
                        StringComparison.Ordinal))
                {
                    return "取消循环切换后未恢复原指令";
                }

                _commandCombo.Text = "give weapon_awp";
                UpdateToggleCommandState();
                if (_toggleButton.Enabled)
                {
                    return "固定指令被错误识别为可循环";
                }
                return "OK";
            }
            catch (Exception ex)
            {
                return ex.ToString();
            }
            finally
            {
                _toggleActive = false;
                _toggleOriginalCommand = "";
                _toggleGeneratedCommand = "";
                _toggleValuesDisplay = "";
                _instructionOptions = originalOptions;
                _suppressToggleReset = true;
                try
                {
                    _commandCombo.Text = originalCommand;
                    _descriptionBox.Text = originalDescription;
                }
                finally
                {
                    _suppressToggleReset = false;
                }
                _lastAutoDescription = originalAutoDescription;
                UpdateToggleCommandState();
                UpdatePreview();
            }
        }

        private static void AddToggleDiagnosticChoice(
            List<InstructionChoice> choices, string command, string description)
        {
            if (Catalog.FindInstruction(choices, command) != null)
            {
                return;
            }
            choices.Add(new InstructionChoice
            {
                Category = "显示类",
                SubCategory = "测试",
                Command = command,
                Description = description,
                Condition = "测试",
                Risk = "常规",
                Enabled = true
            });
        }

        internal string RunCommandFirstDiagnostic()
        {
            _commandCombo.Text = "say .nobots";
            string before = _commandCombo.Text;
            _descriptionBox.Text = "";
            _lastAutoDescription = "";
            _keyboardPicker.SelectToken("KP_2");
            string resolved = Catalog.ResolveInstructionText(
                GetAvailableInstructionChoices(), _commandCombo.Text);
            bool passed = string.Equals(resolved, "say .nobots",
                StringComparison.OrdinalIgnoreCase) &&
                _descriptionBox.Text.IndexOf("小键盘 2",
                    StringComparison.Ordinal) >= 0;
            return passed ? "OK" : "before=" + before + " | after=" +
                _commandCombo.Text + " | 解析指令=" + resolved +
                " | 描述=" + _descriptionBox.Text;
        }

        private bool ComboContains(string command)
        {
            foreach (object item in _commandCombo.Items)
            {
                string text = Convert.ToString(item);
                if (text != null && text.StartsWith(command,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private void BuildUi()
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.BackColor = AppColors.Bg;
            root.Padding = new Padding(22, 18, 22, 14);
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 92F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            Controls.Add(root);

            root.Controls.Add(BuildHeader(), 0, 0);
            root.Controls.Add(BuildToolbar(), 0, 1);
            root.Controls.Add(BuildKeyboardMainArea(), 0, 2);
        }

        private Control BuildHeader()
        {
            RoundedPanel header = new RoundedPanel();
            header.Dock = DockStyle.Fill;
            header.Padding = new Padding(18, 10, 18, 10);
            header.Margin = new Padding(0, 0, 0, 10);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.BackColor = Color.Transparent;
            layout.ColumnCount = 4;
            layout.RowCount = 1;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 168F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            header.Controls.Add(layout);

            LogoPanel logo = new LogoPanel();
            logo.Dock = DockStyle.Fill;
            logo.Margin = new Padding(0, 1, 14, 1);
            layout.Controls.Add(logo, 0, 0);

            TableLayoutPanel titles = new TableLayoutPanel();
            titles.Dock = DockStyle.Fill;
            titles.BackColor = Color.Transparent;
            titles.ColumnCount = 1;
            titles.RowCount = 2;
            titles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            titles.RowStyles.Add(new RowStyle(SizeType.Absolute, 35F));
            titles.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.Controls.Add(titles, 1, 0);

            Label title = UiHelpers.MakeLabel(
                "Counter-Strike 2一键绑键工具·CS老墨制作",
                UiFonts.Title, AppColors.Text);
            title.Font = new Font(UiFonts.Title.FontFamily, 21F, FontStyle.Bold);
            titles.Controls.Add(title, 0, 0);

            Label subtitle = UiHelpers.MakeLabel(
                "按键 · 指令 · 中文说明 · 自动追加到指定 CFG 文件",
                UiFonts.Subtitle, AppColors.Muted);
            titles.Controls.Add(subtitle, 0, 1);

            _configPill = new RoundedPanel();
            _configPill.Dock = DockStyle.Fill;
            _configPill.BackColor = AppColors.PrimarySoft;
            _configPill.CornerRadius = 9;
            _configPill.Padding = new Padding(8, 5, 8, 5);
            _configPill.Margin = new Padding(4, 4, 14, 4);
            layout.Controls.Add(_configPill, 2, 0);

            _configStateLabel = UiHelpers.MakeLabel("● 配置检查中", UiFonts.BodyBold,
                AppColors.Primary);
            _configStateLabel.TextAlign = ContentAlignment.MiddleCenter;
            _configPill.Controls.Add(_configStateLabel);

            RoundedButton settingsButton = new RoundedButton();
            settingsButton.Text = "设置";
            settingsButton.Dock = DockStyle.Fill;
            settingsButton.Margin = new Padding(0, 8, 0, 8);
            settingsButton.Click += delegate { OpenDeveloperSettings(); };
            layout.Controls.Add(settingsButton, 3, 0);

            return header;
        }

        private Control BuildToolbar()
        {
            RoundedPanel toolbar = new RoundedPanel();
            toolbar.Dock = DockStyle.Fill;
            toolbar.Padding = new Padding(12, 8, 12, 8);
            toolbar.Margin = new Padding(0, 0, 0, 10);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.BackColor = Color.Transparent;
            layout.ColumnCount = 6;
            layout.RowCount = 1;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 124F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 126F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            toolbar.Controls.Add(layout);

            Label currentLabel = UiHelpers.MakeLabel("当前配置", UiFonts.BodyBold, AppColors.Muted);
            layout.Controls.Add(currentLabel, 0, 0);

            _pathLabel = UiHelpers.MakeLabel("", UiFonts.Small, AppColors.Text);
            _pathLabel.AutoEllipsis = true;
            _pathLabel.Padding = new Padding(4, 0, 12, 0);
            layout.Controls.Add(_pathLabel, 1, 0);

            RoundedButton changeButton = new RoundedButton();
            changeButton.Text = "更改 CFG 路径";
            changeButton.Dock = DockStyle.Fill;
            changeButton.Margin = new Padding(4, 0, 4, 0);
            changeButton.Click += delegate { OpenSettings(); };
            layout.Controls.Add(changeButton, 2, 0);

            RoundedButton openButton = new RoundedButton();
            openButton.Text = "打开目录";
            openButton.Dock = DockStyle.Fill;
            openButton.Margin = new Padding(4, 0, 4, 0);
            openButton.Click += OpenConfigDirectory;
            layout.Controls.Add(openButton, 3, 0);

            _openCfgButton = new RoundedButton();
            _openCfgButton.Text = "打开CFG文件";
            _openCfgButton.Dock = DockStyle.Fill;
            _openCfgButton.Margin = new Padding(4, 0, 4, 0);
            _openCfgButton.Click += OpenConfigFile;
            layout.Controls.Add(_openCfgButton, 4, 0);

            _undoButton = new RoundedButton();
            _undoButton.Text = "撤销上次添加";
            _undoButton.Kind = ButtonKind.Danger;
            _undoButton.Dock = DockStyle.Fill;
            _undoButton.Margin = new Padding(4, 0, 0, 0);
            _undoButton.Click += UndoLastBinding;
            layout.Controls.Add(_undoButton, 5, 0);

            return toolbar;
        }

        private Control BuildKeyboardMainArea()
        {
            TableLayoutPanel area = new TableLayoutPanel();
            area.Dock = DockStyle.Fill;
            area.BackColor = Color.Transparent;
            area.ColumnCount = 2;
            area.RowCount = 1;
            area.Margin = new Padding(0);
            area.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 67F));
            area.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33F));
            area.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            area.Controls.Add(BuildKeyboardEditorCard(), 0, 0);
            area.Controls.Add(BuildPreviewAndLogCard(), 1, 0);
            return area;
        }

        private Control BuildKeyboardEditorCard()
        {
            RoundedPanel card = new RoundedPanel();
            card.Dock = DockStyle.Fill;
            card.Padding = new Padding(16, 12, 16, 12);
            card.Margin = new Padding(0, 0, 6, 0);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.BackColor = Color.Transparent;
            layout.ColumnCount = 1;
            layout.RowCount = 7;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 148F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            card.Controls.Add(layout);

            TableLayoutPanel titleRow = new TableLayoutPanel();
            titleRow.Dock = DockStyle.Fill;
            titleRow.BackColor = Color.Transparent;
            titleRow.ColumnCount = 2;
            titleRow.RowCount = 1;
            titleRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            titleRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 250F));
            layout.Controls.Add(titleRow, 0, 0);

            titleRow.Controls.Add(UiHelpers.MakeLabel("创建绑定 · 点击键盘选择按键",
                UiFonts.Section, AppColors.Text), 0, 0);
            Label hint = UiHelpers.MakeLabel(
                "主键盘 2 = 2；小键盘 2 = KP_2",
                UiFonts.Small, AppColors.Muted);
            hint.TextAlign = ContentAlignment.MiddleRight;
            titleRow.Controls.Add(hint, 1, 0);

            RoundedPanel selectedPanel = new RoundedPanel();
            selectedPanel.Dock = DockStyle.Fill;
            selectedPanel.BackColor = AppColors.PrimarySoft;
            selectedPanel.CornerRadius = 8;
            selectedPanel.Padding = new Padding(10, 2, 10, 2);
            selectedPanel.Margin = new Padding(0, 0, 0, 6);
            layout.Controls.Add(selectedPanel, 0, 1);

            _selectedKeyLabel = UiHelpers.MakeLabel(
                "已选按键    尚未选择，请点击下方键盘",
                UiFonts.BodyBold, AppColors.Primary);
            selectedPanel.Controls.Add(_selectedKeyLabel);

            _keyboardPicker = new KeyboardPicker();
            _keyboardPicker.Dock = DockStyle.Fill;
            _keyboardPicker.Margin = new Padding(0, 0, 0, 5);
            _keyboardPicker.SelectedKeyChanged += KeyboardKeySelected;
            layout.Controls.Add(_keyboardPicker, 0, 2);

            TableLayoutPanel mouseArea = new TableLayoutPanel();
            mouseArea.Dock = DockStyle.Fill;
            mouseArea.BackColor = Color.Transparent;
            mouseArea.ColumnCount = 2;
            mouseArea.RowCount = 1;
            mouseArea.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68F));
            mouseArea.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.Controls.Add(mouseArea, 0, 3);
            Label mouseLabel = UiHelpers.MakeLabel("鼠标按键", UiFonts.Small,
                AppColors.Muted);
            mouseArea.Controls.Add(mouseLabel, 0, 0);

            _mouseStrip = new MouseKeyStrip();
            _mouseStrip.Dock = DockStyle.Fill;
            _mouseStrip.Margin = new Padding(0, 0, 0, 4);
            _mouseStrip.SelectedKeyChanged += MouseKeySelected;
            mouseArea.Controls.Add(_mouseStrip, 1, 0);

            TableLayoutPanel fields = new TableLayoutPanel();
            fields.Dock = DockStyle.Fill;
            fields.BackColor = Color.Transparent;
            fields.ColumnCount = 2;
            fields.RowCount = 1;
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            fields.Margin = new Padding(0);
            layout.Controls.Add(fields, 0, 4);

            TableLayoutPanel commandLayout = new TableLayoutPanel();
            commandLayout.Dock = DockStyle.Fill;
            commandLayout.BackColor = Color.Transparent;
            commandLayout.ColumnCount = 1;
            commandLayout.RowCount = 5;
            commandLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            commandLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            commandLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 6F));
            commandLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            commandLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            commandLayout.Margin = new Padding(0, 0, 6, 0);
            fields.Controls.Add(commandLayout, 0, 0);

            TableLayoutPanel commandHeader = new TableLayoutPanel();
            commandHeader.Dock = DockStyle.Fill;
            commandHeader.BackColor = Color.Transparent;
            commandHeader.ColumnCount = 1;
            commandHeader.RowCount = 1;
            commandHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            commandLayout.Controls.Add(commandHeader, 0, 0);
            commandHeader.Controls.Add(UiHelpers.MakeLabel("指令", UiFonts.BodyBold,
                AppColors.Text), 0, 0);

            _categoryButton = new Button();
            _categoryButton.Text = CommonCommandsLabel;
            _categoryButton.Dock = DockStyle.Fill;
            _categoryButton.Margin = new Padding(6, 0, 0, 0);
            _categoryButton.FlatStyle = FlatStyle.Flat;
            _categoryButton.FlatAppearance.BorderSize = 1;
            _categoryButton.FlatAppearance.BorderColor =
                ColorTranslator.FromHtml("#D5DBE5");
            _categoryButton.BackColor = AppColors.Card;
            _categoryButton.ForeColor = Color.FromArgb(55, 65, 81);
            _categoryButton.Font = UiFonts.Small;
            _categoryButton.Click += ShowCategoryMenu;
            BuildCategoryMenu();

            TableLayoutPanel searchRow = new TableLayoutPanel();
            searchRow.Dock = DockStyle.Fill;
            searchRow.BackColor = Color.Transparent;
            searchRow.ColumnCount = 2;
            searchRow.RowCount = 1;
            searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 86F));
            searchRow.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            searchRow.Margin = new Padding(0);
            commandLayout.Controls.Add(searchRow, 0, 1);

            _commandSearch = new TextBox();
            _commandSearch.Dock = DockStyle.Fill;
            _commandSearch.Font = UiFonts.Body;
            _commandSearch.Margin = new Padding(0);
            _commandSearch.TextChanged += CommandSearchTextChanged;
            _commandSearch.KeyDown += CommandSearchKeyDown;
            _commandSearch.HandleCreated += delegate
            {
                SendMessage(_commandSearch.Handle, EmSetCueBanner,
                    new IntPtr(1), "在此搜索指令");
            };
            RoundedPanel searchShell = UiHelpers.MakeInputShell(_commandSearch);
            searchShell.Margin = new Padding(0, 0, 6, 0);
            searchRow.Controls.Add(searchShell, 0, 0);

            _searchCommandButton = new Button();
            _searchCommandButton.Text = "搜索";
            _searchCommandButton.Dock = DockStyle.Fill;
            _searchCommandButton.Margin = new Padding(0);
            _searchCommandButton.FlatStyle = FlatStyle.Flat;
            _searchCommandButton.FlatAppearance.BorderSize = 1;
            _searchCommandButton.FlatAppearance.BorderColor =
                ColorTranslator.FromHtml("#D5DBE5");
            _searchCommandButton.BackColor = AppColors.Card;
            _searchCommandButton.ForeColor = Color.FromArgb(55, 65, 81);
            _searchCommandButton.Font = UiFonts.Small;
            _searchCommandButton.Click += SearchCommands;
            searchRow.Controls.Add(_searchCommandButton, 1, 0);

            _commandCombo = UiHelpers.MakeComboBox();
            _commandCombo.HandleCreated += delegate
            {
                SendMessage(_commandCombo.Handle, CbSetCueBanner,
                    new IntPtr(1), "在此输入指令");
            };
            _commandCombo.SelectedIndexChanged += CommandComboSelected;
            _commandCombo.TextChanged += PreviewTextChanged;
            RefreshCommandChoices("");

            TableLayoutPanel commandInputRow = new TableLayoutPanel();
            commandInputRow.Dock = DockStyle.Fill;
            commandInputRow.BackColor = Color.Transparent;
            commandInputRow.ColumnCount = 2;
            commandInputRow.RowCount = 1;
            commandInputRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            commandInputRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 86F));
            commandInputRow.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            commandInputRow.Margin = new Padding(0);
            commandLayout.Controls.Add(commandInputRow, 0, 3);
            RoundedPanel commandShell = UiHelpers.MakeInputShell(_commandCombo);
            commandShell.Margin = new Padding(0, 0, 6, 0);
            commandInputRow.Controls.Add(commandShell, 0, 0);
            commandInputRow.Controls.Add(_categoryButton, 1, 0);

            TableLayoutPanel toggleRow = new TableLayoutPanel();
            toggleRow.Dock = DockStyle.Fill;
            toggleRow.BackColor = Color.Transparent;
            toggleRow.ColumnCount = 2;
            toggleRow.RowCount = 1;
            toggleRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            toggleRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 86F));
            toggleRow.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            toggleRow.Margin = new Padding(0);
            commandLayout.Controls.Add(toggleRow, 0, 4);

            _toggleButton = new RoundedButton();
            _toggleButton.Text = "循环切换";
            _toggleButton.Dock = DockStyle.Fill;
            _toggleButton.Margin = new Padding(6, 0, 0, 0);
            _toggleButton.Font = UiFonts.Small;
            _toggleButton.Enabled = false;
            _toggleButton.Click += ToggleCurrentCommand;
            toggleRow.Controls.Add(_toggleButton, 1, 0);

            TableLayoutPanel descriptionLayout = new TableLayoutPanel();
            descriptionLayout.Dock = DockStyle.Fill;
            descriptionLayout.BackColor = Color.Transparent;
            descriptionLayout.ColumnCount = 1;
            descriptionLayout.RowCount = 2;
            descriptionLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            descriptionLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            descriptionLayout.Margin = new Padding(6, 0, 0, 0);
            fields.Controls.Add(descriptionLayout, 1, 0);
            descriptionLayout.Controls.Add(UiHelpers.MakeLabel(
                "说明（自动组合按键名 + 指令说明）", UiFonts.BodyBold,
                AppColors.Text), 0, 0);

            _descriptionBox = new TextBox();
            _descriptionBox.Font = UiFonts.Body;
            _descriptionBox.BorderStyle = BorderStyle.None;
            _descriptionBox.BackColor = AppColors.Card;
            _descriptionBox.ForeColor = AppColors.Text;
            _descriptionBox.Multiline = true;
            _descriptionBox.ScrollBars = ScrollBars.Vertical;
            _descriptionBox.WordWrap = true;
            _descriptionBox.TextChanged += DescriptionTextChanged;
            _descriptionBox.KeyDown += DescriptionBoxKeyDown;
            RoundedPanel descriptionShell = UiHelpers.MakeInputShell(_descriptionBox);
            descriptionShell.Margin = new Padding(0, 3, 0, 0);
            descriptionLayout.Controls.Add(descriptionShell, 0, 1);

            _feedbackLabel = UiHelpers.MakeLabel(
                "先点击键盘选择按键，再选择或输入指令。",
                UiFonts.Small, AppColors.Muted);
            layout.Controls.Add(_feedbackLabel, 0, 5);

            TableLayoutPanel footer = new TableLayoutPanel();
            footer.Dock = DockStyle.Fill;
            footer.BackColor = Color.Transparent;
            footer.ColumnCount = 2;
            footer.RowCount = 1;
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 250F));
            footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            footer.Margin = new Padding(0);
            layout.Controls.Add(footer, 0, 6);

            Label usageGuide = UiHelpers.MakeLabel(
                "使用步骤：先选择按键 → 输入指令 → 加入待写入 → 点击添加绑定",
                UiFonts.Body, ColorTranslator.FromHtml("#475569"));
            usageGuide.AutoEllipsis = true;
            usageGuide.Padding = new Padding(0, 0, 8, 0);
            footer.Controls.Add(usageGuide, 0, 0);

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Fill;
            actions.FlowDirection = FlowDirection.RightToLeft;
            actions.WrapContents = false;
            actions.BackColor = Color.Transparent;
            actions.Margin = new Padding(0);
            actions.Padding = new Padding(0, 2, 0, 0);
            footer.Controls.Add(actions, 1, 0);

            _addButton = new RoundedButton();
            _addButton.Text = "加入待写入";
            _addButton.Kind = ButtonKind.Primary;
            _addButton.Width = 124;
            _addButton.Height = 38;
            _addButton.Click += AddToPending;
            actions.Controls.Add(_addButton);

            RoundedButton clearButton = new RoundedButton();
            clearButton.Text = "清空输入";
            clearButton.Width = 108;
            clearButton.Height = 38;
            clearButton.Click += ClearInputs;
            actions.Controls.Add(clearButton);

            return card;
        }

        private Control BuildPreviewAndLogCard()
        {
            RoundedPanel card = new RoundedPanel();
            card.Dock = DockStyle.Fill;
            card.Padding = new Padding(14, 12, 14, 12);
            card.Margin = new Padding(6, 0, 0, 0);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.BackColor = Color.Transparent;
            layout.ColumnCount = 1;
            layout.RowCount = 7;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 48F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 28F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 24F));
            card.Controls.Add(layout);

            Font panelHeadingFont = new Font(UiFonts.Section.FontFamily,
                12.5F, FontStyle.Bold);

            _pendingCountLabel = UiHelpers.MakeLabel("待写入绑定（0）",
                panelHeadingFont, AppColors.Text);
            _pendingCountLabel.Padding = new Padding(0, 2, 0, 2);
            layout.Controls.Add(_pendingCountLabel, 0, 0);

            _pendingList = new ListBox();
            _pendingList.Dock = DockStyle.Fill;
            _pendingList.BorderStyle = BorderStyle.FixedSingle;
            _pendingList.BackColor = ColorTranslator.FromHtml("#FBFCFE");
            _pendingList.ForeColor = AppColors.Text;
            _pendingList.Font = new Font(UiFonts.Mono.FontFamily, 8F,
                FontStyle.Regular, GraphicsUnit.Point);
            _pendingList.IntegralHeight = false;
            _pendingList.HorizontalScrollbar = true;
            _pendingList.SelectionMode = SelectionMode.One;
            _pendingList.Margin = new Padding(0, 3, 0, 9);
            _pendingList.DoubleClick += PendingListDoubleClick;
            layout.Controls.Add(_pendingList, 0, 1);

            FlowLayoutPanel pendingActions = new FlowLayoutPanel();
            pendingActions.Dock = DockStyle.Fill;
            pendingActions.FlowDirection = FlowDirection.LeftToRight;
            pendingActions.WrapContents = false;
            pendingActions.BackColor = Color.Transparent;
            pendingActions.Margin = new Padding(0, 2, 0, 8);
            pendingActions.Padding = new Padding(0, 2, 0, 0);
            layout.Controls.Add(pendingActions, 0, 2);

            RoundedButton removePending = new RoundedButton();
            removePending.Text = "移除选中";
            removePending.Width = 82;
            removePending.Height = 30;
            removePending.Font = UiFonts.Small;
            removePending.Click += RemovePendingBinding;
            pendingActions.Controls.Add(removePending);

            RoundedButton clearPending = new RoundedButton();
            clearPending.Text = "清空列表";
            clearPending.Width = 78;
            clearPending.Height = 30;
            clearPending.Font = UiFonts.Small;
            clearPending.Click += ClearPendingBindings;
            pendingActions.Controls.Add(clearPending);

            _commitButton = new RoundedButton();
            _commitButton.Text = "添加绑定（0）";
            _commitButton.Kind = ButtonKind.Primary;
            _commitButton.Width = 112;
            _commitButton.Height = 30;
            _commitButton.Font = UiFonts.Small;
            _commitButton.Enabled = false;
            _commitButton.Click += CommitPendingBindings;
            pendingActions.Controls.Add(_commitButton);

            Label previewLabel = UiHelpers.MakeLabel("写入预览",
                panelHeadingFont, AppColors.Text);
            previewLabel.Padding = new Padding(0, 3, 0, 2);
            layout.Controls.Add(previewLabel, 0, 3);

            _previewBox = UiHelpers.MakeTextBox(true);
            _previewBox.ReadOnly = true;
            _previewBox.ScrollBars = ScrollBars.Vertical;
            _previewBox.WordWrap = true;
            _previewBox.Font = new Font(UiFonts.Mono.FontFamily, 8.2F,
                FontStyle.Regular, GraphicsUnit.Point);
            _previewBox.Dock = DockStyle.Fill;
            _previewBox.Margin = new Padding(0, 2, 0, 10);
            _previewBox.BackColor = ColorTranslator.FromHtml("#FBFCFE");
            layout.Controls.Add(_previewBox, 0, 4);

            TableLayoutPanel logHeader = new TableLayoutPanel();
            logHeader.Dock = DockStyle.Fill;
            logHeader.BackColor = Color.Transparent;
            logHeader.ColumnCount = 2;
            logHeader.RowCount = 1;
            logHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            logHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82F));
            logHeader.Margin = new Padding(0, 2, 0, 3);
            layout.Controls.Add(logHeader, 0, 5);
            Label logLabel = UiHelpers.MakeLabel("操作记录",
                panelHeadingFont, AppColors.Text);
            logLabel.Padding = new Padding(0, 3, 0, 2);
            logHeader.Controls.Add(logLabel, 0, 0);
            RoundedButton clearLogButton = new RoundedButton();
            clearLogButton.Text = "清空显示";
            clearLogButton.Dock = DockStyle.Fill;
            clearLogButton.Margin = new Padding(2, 1, 0, 2);
            clearLogButton.Font = UiFonts.Small;
            clearLogButton.Click += delegate { _logBox.Clear(); };
            logHeader.Controls.Add(clearLogButton, 1, 0);

            _logBox = UiHelpers.MakeTextBox(true);
            _logBox.ReadOnly = true;
            _logBox.Dock = DockStyle.Fill;
            _logBox.Margin = new Padding(0, 3, 0, 0);
            _logBox.BackColor = ColorTranslator.FromHtml("#FBFCFE");
            _logBox.Font = UiFonts.Mono;
            layout.Controls.Add(_logBox, 0, 6);
            return card;
        }

        private Control BuildMainArea()
        {
            TableLayoutPanel area = new TableLayoutPanel();
            area.Dock = DockStyle.Fill;
            area.BackColor = Color.Transparent;
            area.ColumnCount = 2;
            area.RowCount = 1;
            area.Margin = new Padding(0, 0, 0, 10);
            area.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64F));
            area.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36F));
            area.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            RoundedPanel formCard = new RoundedPanel();
            formCard.Dock = DockStyle.Fill;
            formCard.Padding = new Padding(18, 14, 18, 14);
            formCard.Margin = new Padding(0, 0, 5, 0);
            area.Controls.Add(formCard, 0, 0);

            TableLayoutPanel form = new TableLayoutPanel();
            form.Dock = DockStyle.Fill;
            form.BackColor = Color.Transparent;
            form.ColumnCount = 1;
            form.RowCount = 8;
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            form.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            formCard.Controls.Add(form);

            Label sectionTitle = UiHelpers.MakeLabel("创建绑定", UiFonts.Section, AppColors.Text);
            form.Controls.Add(sectionTitle, 0, 0);

            Label formHint = UiHelpers.MakeLabel(
                "普通数字输入 2；小键盘数字请用 KP_2，或点“小键盘”。",
                UiFonts.Small, AppColors.Muted);
            form.Controls.Add(formHint, 0, 1);

            TableLayoutPanel labels = TwoColumnLayout(20F);
            labels.Controls.Add(UiHelpers.MakeLabel("按键", UiFonts.BodyBold, AppColors.Text), 0, 0);
            labels.Controls.Add(UiHelpers.MakeLabel("指令", UiFonts.BodyBold, AppColors.Text), 1, 0);
            form.Controls.Add(labels, 0, 2);

            TableLayoutPanel inputs = TwoColumnLayout(36F);
            _keyCombo = UiHelpers.MakeComboBox();
            foreach (KeyChoice option in _keyOptions)
            {
                _keyCombo.Items.Add(option.Display);
            }
            _keyCombo.SelectedIndexChanged += KeyComboSelected;
            _keyCombo.TextChanged += KeyTextChanged;

            RoundedPanel keyShell = new RoundedPanel();
            keyShell.Dock = DockStyle.Fill;
            keyShell.BackColor = AppColors.Card;
            keyShell.CornerRadius = 7;
            keyShell.Padding = new Padding(3, 2, 3, 2);
            keyShell.Margin = new Padding(0, 0, 6, 6);

            TableLayoutPanel keyInputLayout = new TableLayoutPanel();
            keyInputLayout.Dock = DockStyle.Fill;
            keyInputLayout.BackColor = Color.Transparent;
            keyInputLayout.ColumnCount = 2;
            keyInputLayout.RowCount = 1;
            keyInputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            keyInputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 66F));
            keyShell.Controls.Add(keyInputLayout);

            _keyCombo.Dock = DockStyle.Fill;
            _keyCombo.Margin = new Padding(0);
            keyInputLayout.Controls.Add(_keyCombo, 0, 0);

            RoundedButton keypadButton = new RoundedButton();
            keypadButton.Text = "小键盘";
            keypadButton.Dock = DockStyle.Fill;
            keypadButton.Margin = new Padding(3, 0, 0, 0);
            keypadButton.Font = UiFonts.Small;
            keypadButton.Click += ShowKeypadMenu;
            keyInputLayout.Controls.Add(keypadButton, 1, 0);
            inputs.Controls.Add(keyShell, 0, 0);

            _commandCombo = UiHelpers.MakeComboBox();
            foreach (InstructionChoice option in _instructionOptions)
            {
                _commandCombo.Items.Add(option.Display);
            }
            _commandCombo.SelectedIndexChanged += CommandComboSelected;
            _commandCombo.TextChanged += PreviewTextChanged;
            RoundedPanel commandShell = UiHelpers.MakeInputShell(_commandCombo);
            commandShell.Margin = new Padding(6, 0, 0, 6);
            inputs.Controls.Add(commandShell, 1, 0);
            form.Controls.Add(inputs, 0, 3);

            Label descriptionLabel = UiHelpers.MakeLabel("说明（会写在指令末尾）",
                UiFonts.BodyBold, AppColors.Text);
            form.Controls.Add(descriptionLabel, 0, 4);

            _descriptionBox = new TextBox();
            _descriptionBox.Font = UiFonts.Body;
            _descriptionBox.BorderStyle = BorderStyle.None;
            _descriptionBox.BackColor = AppColors.Card;
            _descriptionBox.ForeColor = AppColors.Text;
            _descriptionBox.TextChanged += DescriptionTextChanged;
            RoundedPanel descriptionShell = UiHelpers.MakeInputShell(_descriptionBox);
            descriptionShell.Margin = new Padding(0, 0, 0, 6);
            form.Controls.Add(descriptionShell, 0, 5);

            _feedbackLabel = UiHelpers.MakeLabel("填写完成后点击右侧按钮写入。",
                UiFonts.Small, AppColors.Muted);
            form.Controls.Add(_feedbackLabel, 0, 6);

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Fill;
            actions.FlowDirection = FlowDirection.RightToLeft;
            actions.WrapContents = false;
            actions.BackColor = Color.Transparent;
            actions.Margin = new Padding(0, 0, 0, 0);
            actions.Padding = new Padding(0, 2, 0, 0);
            form.Controls.Add(actions, 0, 7);

            _addButton = new RoundedButton();
            _addButton.Text = "添加绑定";
            _addButton.Kind = ButtonKind.Primary;
            _addButton.Width = 124;
            _addButton.Height = 38;
            _addButton.Click += AddToPending;
            actions.Controls.Add(_addButton);

            RoundedButton clearButton = new RoundedButton();
            clearButton.Text = "清空输入";
            clearButton.Width = 108;
            clearButton.Height = 38;
            clearButton.Click += ClearInputs;
            actions.Controls.Add(clearButton);

            area.Controls.Add(BuildSideCard(), 1, 0);
            return area;
        }

        private Control BuildSideCard()
        {
            RoundedPanel sideCard = new RoundedPanel();
            sideCard.Dock = DockStyle.Fill;
            sideCard.BackColor = ColorTranslator.FromHtml("#F8FAFC");
            sideCard.Padding = new Padding(18, 14, 18, 14);
            sideCard.Margin = new Padding(5, 0, 0, 0);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.BackColor = Color.Transparent;
            layout.ColumnCount = 1;
            layout.RowCount = 8;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            sideCard.Controls.Add(layout);

            layout.Controls.Add(UiHelpers.MakeLabel("便携与安全", UiFonts.Section,
                AppColors.Text), 0, 0);

            Label portable = new Label();
            portable.AutoSize = false;
            portable.Dock = DockStyle.Fill;
            portable.BackColor = AppColors.PrimarySoft;
            portable.ForeColor = AppColors.Primary;
            portable.Font = UiFonts.Small;
            portable.TextAlign = ContentAlignment.MiddleCenter;
            portable.Text = "无需安装 · 设置随程序目录移动";
            layout.Controls.Add(portable, 0, 1);

            layout.Controls.Add(UiHelpers.MakeLabel("✓  写入前自动备份原文件",
                UiFonts.Small, AppColors.Muted), 0, 2);
            layout.Controls.Add(UiHelpers.MakeLabel("✓  只追加，不重写已有内容",
                UiFonts.Small, AppColors.Muted), 0, 3);
            layout.Controls.Add(UiHelpers.MakeLabel("✓  同键绑定会先提示",
                UiFonts.Small, AppColors.Muted), 0, 4);
            layout.Controls.Add(UiHelpers.MakeLabel("✓  可撤销上一次添加",
                UiFonts.Small, AppColors.Muted), 0, 5);

            RoundedPanel backupPanel = new RoundedPanel();
            backupPanel.Dock = DockStyle.Fill;
            backupPanel.BackColor = AppColors.Card;
            backupPanel.Padding = new Padding(9, 6, 9, 6);
            backupPanel.Margin = new Padding(0, 8, 0, 8);
            layout.Controls.Add(backupPanel, 0, 6);

            TableLayoutPanel backupLayout = new TableLayoutPanel();
            backupLayout.Dock = DockStyle.Fill;
            backupLayout.BackColor = Color.Transparent;
            backupLayout.ColumnCount = 1;
            backupLayout.RowCount = 2;
            backupLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18F));
            backupLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            backupPanel.Controls.Add(backupLayout);
            backupLayout.Controls.Add(UiHelpers.MakeLabel("备份目录",
                UiFonts.Small, AppColors.Muted), 0, 0);
            _backupPathLabel = UiHelpers.MakeLabel(_paths.BackupDir,
                UiFonts.Small, AppColors.Text);
            _backupPathLabel.AutoEllipsis = true;
            backupLayout.Controls.Add(_backupPathLabel, 0, 1);

            Label shortcut = new Label();
            shortcut.Dock = DockStyle.Fill;
            shortcut.BackColor = Color.Transparent;
            shortcut.ForeColor = AppColors.Muted;
            shortcut.Font = UiFonts.Small;
            shortcut.TextAlign = ContentAlignment.MiddleRight;
            shortcut.Text = "快捷键：Ctrl + Enter 添加绑定";
            layout.Controls.Add(shortcut, 0, 7);

            return sideCard;
        }

        private Control BuildPreview()
        {
            RoundedPanel previewCard = new RoundedPanel();
            previewCard.Dock = DockStyle.Fill;
            previewCard.Padding = new Padding(14, 10, 14, 10);
            previewCard.Margin = new Padding(0, 0, 0, 10);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.BackColor = Color.Transparent;
            layout.ColumnCount = 1;
            layout.RowCount = 2;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            previewCard.Controls.Add(layout);

            layout.Controls.Add(UiHelpers.MakeLabel("写入预览",
                UiFonts.BodyBold, AppColors.Text), 0, 0);

            _previewBox = UiHelpers.MakeTextBox(true);
            _previewBox.ReadOnly = true;
            _previewBox.ScrollBars = ScrollBars.Horizontal;
            _previewBox.WordWrap = false;
            _previewBox.Dock = DockStyle.Fill;
            _previewBox.BackColor = ColorTranslator.FromHtml("#FBFCFE");
            layout.Controls.Add(_previewBox, 0, 1);
            return previewCard;
        }

        private Control BuildLogArea()
        {
            RoundedPanel logCard = new RoundedPanel();
            logCard.Dock = DockStyle.Fill;
            logCard.Padding = new Padding(14, 8, 14, 10);
            logCard.Margin = new Padding(0);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.BackColor = Color.Transparent;
            layout.ColumnCount = 2;
            layout.RowCount = 2;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            logCard.Controls.Add(layout);

            layout.Controls.Add(UiHelpers.MakeLabel("操作记录",
                UiFonts.BodyBold, AppColors.Text), 0, 0);

            RoundedButton clearLogButton = new RoundedButton();
            clearLogButton.Text = "清空显示";
            clearLogButton.Dock = DockStyle.Fill;
            clearLogButton.Margin = new Padding(4, 0, 0, 2);
            clearLogButton.Click += delegate { _logBox.Clear(); };
            layout.Controls.Add(clearLogButton, 1, 0);

            _logBox = UiHelpers.MakeTextBox(true);
            _logBox.ReadOnly = true;
            _logBox.Dock = DockStyle.Fill;
            _logBox.BackColor = ColorTranslator.FromHtml("#FBFCFE");
            _logBox.Font = UiFonts.Mono;
            layout.SetColumnSpan(_logBox, 2);
            layout.Controls.Add(_logBox, 0, 1);
            return logCard;
        }

        private static TableLayoutPanel TwoColumnLayout(float rowHeight)
        {
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.BackColor = Color.Transparent;
            layout.ColumnCount = 2;
            layout.RowCount = 1;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, rowHeight));
            layout.Margin = new Padding(0);
            return layout;
        }

        private void MainFormShown(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(_presetLoadWarning))
            {
                SetFeedback("预设文件加载异常，当前使用安全备用数据。", true);
                MessageBox.Show(this,
                    "部分预设文件无法读取，程序已使用安全备用数据，未覆盖原文件。" +
                    Environment.NewLine + Environment.NewLine +
                    _presetLoadWarning,
                    "预设文件异常", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            if (_settings.CfgPath == null || _settings.CfgPath.Trim().Length == 0)
            {
                BeginInvoke(new MethodInvoker(delegate
                {
                    _feedbackLabel.Text = "首次使用，请先选择 CFG 文件。";
                    _feedbackLabel.ForeColor = AppColors.Primary;
                    OpenSettings();
                }));
            }
        }

        private void MainFormKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.Enter)
            {
                AddToPending(sender, EventArgs.Empty);
                e.SuppressKeyPress = true;
            }
        }

        private void KeyboardKeySelected(object sender, EventArgs e)
        {
            SetSelectedKey(_keyboardPicker.SelectedToken);
        }

        private void MouseKeySelected(object sender, EventArgs e)
        {
            SetSelectedKey(_mouseStrip.SelectedToken);
        }

        private void SetSelectedKey(string token)
        {
            string currentCommand = Catalog.ResolveInstructionText(
                GetAvailableInstructionChoices(), _commandCombo.Text);
            bool hadCommand = !string.IsNullOrEmpty(currentCommand);
            string currentDescription = _descriptionBox.Text.Trim();
            bool descriptionWasAutomatic = currentDescription.Length == 0 ||
                string.Equals(currentDescription, _lastAutoDescription,
                    StringComparison.Ordinal);

            _selectedKeyToken = token == null ? "" : token.Trim();
            ClearCommandSearchText();
            bool mouseKey = IsMouseToken(_selectedKeyToken);
            if (_keyboardPicker != null)
            {
                _keyboardPicker.SelectedToken = mouseKey ? "" : _selectedKeyToken;
            }
            if (_mouseStrip != null)
            {
                _mouseStrip.SelectedToken = mouseKey ? _selectedKeyToken : "";
            }

            if (_selectedKeyLabel != null)
            {
                if (_selectedKeyToken.Length == 0)
                {
                    _selectedKeyLabel.Text = "已选按键    尚未选择，请点击下方键盘";
                }
                else
                {
                    KeyChoice choice = Catalog.FindKeyChoice(_keyOptions,
                        _selectedKeyToken);
                    string description = choice == null
                        ? _selectedKeyToken : choice.Description;
                    string effectiveCode = KeyPresetStore.GetEffectiveCode(
                        _keyPresets, _selectedKeyToken);
                    _selectedKeyLabel.Text = "已选按键    " + description +
                        "    ·    " + effectiveCode;
                    SetFeedback(_commandCombo.Text.Trim().Length == 0
                        ? "已选择 " + description + "，请选择或输入指令。"
                        : "已选择 " + description + "，说明与预览已更新。",
                        false);
                }
            }

            bool hasKeyPreset = HasEnabledKeyPreset(_selectedKeyToken);
            if (!hadCommand && hasKeyPreset)
            {
                _categoryButton.Text = "按键专属";
                RefreshCommandChoices("");
            }
            else if (!hadCommand && string.Equals(_categoryButton.Text, "按键专属",
                StringComparison.Ordinal))
            {
                _categoryButton.Text = CommonCommandsLabel;
                RefreshCommandChoices("");
            }
            else if (hadCommand && !hasKeyPreset &&
                string.Equals(_categoryButton.Text, "按键专属",
                    StringComparison.Ordinal))
            {
                _categoryButton.Text = CommonCommandsLabel;
                RefreshCommandChoices(currentCommand);
                _commandCombo.Text = currentCommand;
            }

            if (hadCommand && !descriptionWasAutomatic)
            {
                _lastAutoDescription = "";
            }

            if (descriptionWasAutomatic)
            {
                ApplyAutomaticDescription();
            }
            UpdateToggleCommandState();
            UpdatePreview();
        }

        private static bool IsMouseToken(string token)
        {
            if (string.IsNullOrEmpty(token))
            {
                return false;
            }
            string value = token.ToUpperInvariant();
            return value.StartsWith("MOUSE", StringComparison.Ordinal) ||
                value.StartsWith("MWHEEL", StringComparison.Ordinal);
        }

        private bool HasEnabledKeyPreset(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return false;
            }
            foreach (KeyPreset preset in _keyPresets)
            {
                if (preset.Enabled && !string.IsNullOrEmpty(preset.Command) &&
                    string.Equals(preset.Key, key, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private string GetSelectedKeyCode()
        {
            if (string.IsNullOrEmpty(_selectedKeyToken))
            {
                return "";
            }
            return KeyPresetStore.GetEffectiveCode(_keyPresets, _selectedKeyToken);
        }

        private List<InstructionChoice> GetAvailableInstructionChoices()
        {
            List<InstructionChoice> result = new List<InstructionChoice>();
            result.AddRange(_instructionOptions);
            if (string.IsNullOrEmpty(_selectedKeyToken))
            {
                return result;
            }

            result.AddRange(KeyPresetStore.GetForKey(_keyPresets, _selectedKeyToken));
            return result;
        }

        private void KeyComboSelected(object sender, EventArgs e)
        {
            string selected = _keyCombo.SelectedItem == null
                ? "" : _keyCombo.SelectedItem.ToString();
            foreach (KeyChoice option in _keyOptions)
            {
                if (string.Equals(selected, option.Display, StringComparison.Ordinal))
                {
                    _keyCombo.Text = option.Key;
                    ApplyAutomaticDescription();
                    break;
                }
            }
            UpdatePreview();
        }

        private void CommandComboSelected(object sender, EventArgs e)
        {
            string selected = _commandCombo.SelectedItem == null
                ? "" : _commandCombo.SelectedItem.ToString();
            foreach (InstructionChoice option in GetAvailableInstructionChoices())
            {
                if (string.Equals(selected, option.Display, StringComparison.Ordinal))
                {
                    _commandCombo.Text = option.Command;
                    ApplyAutomaticDescription();
                    if (!string.IsNullOrEmpty(_selectedKeyToken))
                    {
                        SetFeedback("已生成说明 · " + option.Condition + " · " +
                            option.Risk, false);
                    }
                    break;
                }
            }
            UpdateToggleCommandState();
            UpdatePreview();
        }

        private void BuildCategoryMenu()
        {
            _categoryMenu = new ContextMenuStrip();
            _categoryMenu.Font = UiFonts.Body;
            _categoryMenu.ShowImageMargin = false;
            List<string> categories = new List<string>();
            categories.Add(CommonCommandsLabel);
            categories.Add("按键专属");
            foreach (string category in InstructionPresetStore.GetCategories(
                _instructionOptions))
            {
                if (category != "全部" &&
                    category != CommonCommandsLabel)
                {
                    categories.Add(category);
                }
            }
            foreach (string category in categories)
            {
                string selectedCategory = category;
                ToolStripMenuItem item = new ToolStripMenuItem(category);
                item.Click += delegate
                {
                    ClearCommandSearchText();
                    _categoryButton.Text = selectedCategory;
                    RefreshCommandChoices("");
                    ApplyAutomaticDescription();
                    UpdatePreview();
                };
                _categoryMenu.Items.Add(item);
            }
            UpdateToggleCommandState();
        }

        private void ShowCategoryMenu(object sender, EventArgs e)
        {
            Control anchor = sender as Control;
            if (anchor == null)
            {
                anchor = _categoryButton;
            }
            UpdateToggleCommandState();
            _categoryMenu.Show(anchor, new Point(0, anchor.Height));
        }

        private void ToggleCurrentCommand(object sender, EventArgs e)
        {
            if (_commandCombo == null || _descriptionBox == null)
            {
                return;
            }

            if (_toggleActive)
            {
                string originalCommand = _toggleOriginalCommand;
                _toggleActive = false;
                _toggleOriginalCommand = "";
                _toggleGeneratedCommand = "";
                _toggleValuesDisplay = "";
                _suppressToggleReset = true;
                try
                {
                    _commandCombo.Text = originalCommand;
                }
                finally
                {
                    _suppressToggleReset = false;
                }
                ApplyAutomaticDescription();
                UpdateToggleCommandState();
                UpdatePreview();
                SetFeedback("已恢复为原始指令。", false);
                return;
            }

            string command = Catalog.ResolveInstructionText(
                GetAvailableInstructionChoices(), _commandCombo.Text);
            ToggleCommandResult result = ToggleCommandBuilder.TryBuild(
                command, GetAvailableInstructionChoices());
            if (!result.Success)
            {
                SetFeedback(result.Message, true);
                UpdateToggleCommandState();
                return;
            }

            _toggleOriginalCommand = result.OriginalCommand;
            _toggleGeneratedCommand = result.ToggleCommand;
            _toggleValuesDisplay = result.ValuesDisplay;
            _toggleActive = true;
            _suppressToggleReset = true;
            try
            {
                _commandCombo.Text = result.ToggleCommand;
            }
            finally
            {
                _suppressToggleReset = false;
            }
            ApplyAutomaticDescription();
            UpdateToggleCommandState();
            UpdatePreview();
            SetFeedback("已启用循环切换 · " + result.ValuesDisplay, false);
        }

        private void UpdateToggleCommandState()
        {
            if (_toggleButton == null || _commandCombo == null)
            {
                return;
            }

            if (_toggleActive)
            {
                _toggleButton.Enabled = true;
                _toggleButton.Kind = ButtonKind.Primary;
                _toggleButton.Text = "取消循环切换";
                _toggleToolTip.SetToolTip(_toggleButton,
                    "恢复为原始指令：" + _toggleOriginalCommand);
                return;
            }

            string command = Catalog.ResolveInstructionText(
                GetAvailableInstructionChoices(), _commandCombo.Text);
            ToggleCommandResult result = ToggleCommandBuilder.TryBuild(
                command, GetAvailableInstructionChoices());
            _toggleButton.Enabled = result.Success;
            _toggleButton.Kind = ButtonKind.Normal;
            _toggleButton.Text = "循环切换";
            _toggleToolTip.SetToolTip(_toggleButton, result.Success
                ? "将生成：" + result.ToggleCommand
                : result.Message);
        }

        private void ResetToggleStateIfCommandChanged()
        {
            if (!_toggleActive || _suppressToggleReset)
            {
                return;
            }

            string command = Catalog.ResolveInstructionText(
                GetAvailableInstructionChoices(), _commandCombo.Text);
            if (string.Equals(command, _toggleGeneratedCommand,
                StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            _toggleActive = false;
            _toggleOriginalCommand = "";
            _toggleGeneratedCommand = "";
            _toggleValuesDisplay = "";
        }

        private void SearchCommands(object sender, EventArgs e)
        {
            string keyword = _commandSearch.Text.Trim();
            if (keyword.Length == 0)
            {
                RefreshCommandChoices("");
                SetFeedback("请输入指令英文、中文说明或其他关键词。", true);
                return;
            }

            List<InstructionChoice> matches = Catalog.Search(
                GetAvailableInstructionChoices(), keyword);
            _commandCombo.BeginUpdate();
            try
            {
                _commandCombo.Items.Clear();
                foreach (InstructionChoice choice in matches)
                {
                    _commandCombo.Items.Add(choice.Display);
                }
            }
            finally
            {
                _commandCombo.EndUpdate();
            }
            _commandCombo.Text = "";
            if (matches.Count == 0)
            {
                SetFeedback("没有找到与“" + keyword + "”匹配的指令。", true);
            }
            else
            {
                SetFeedback("找到 " + matches.Count + " 条指令，请在下拉列表中选择。",
                    false);
                _commandCombo.Focus();
                _commandCombo.DroppedDown = true;
            }
            UpdatePreview();
        }

        private void CommandSearchKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                SearchCommands(sender, EventArgs.Empty);
                e.SuppressKeyPress = true;
            }
        }

        private void CommandSearchTextChanged(object sender, EventArgs e)
        {
            if (!_suppressSearch && _commandSearch.Text.Length == 0)
            {
                RefreshCommandChoices("");
            }
        }

        private void ClearCommandSearchText()
        {
            if (_commandSearch == null || _commandSearch.Text.Length == 0)
            {
                return;
            }
            _suppressSearch = true;
            try
            {
                _commandSearch.Text = "";
            }
            finally
            {
                _suppressSearch = false;
            }
        }

        private void RefreshCommandChoices(string preferredCommand)
        {
            if (_commandCombo == null || _categoryButton == null)
            {
                return;
            }

            string category = string.IsNullOrEmpty(_categoryButton.Text)
                ? CommonCommandsLabel : _categoryButton.Text;
            _commandCombo.BeginUpdate();
            try
            {
                _commandCombo.Items.Clear();
                foreach (InstructionChoice option in GetAvailableInstructionChoices())
                {
                    if (category == CommonCommandsLabel ||
                        string.Equals(option.Category, category,
                            StringComparison.Ordinal))
                    {
                        _commandCombo.Items.Add(option.Display);
                    }
                }
            }
            finally
            {
                _commandCombo.EndUpdate();
            }

            if (!string.IsNullOrEmpty(preferredCommand))
            {
                foreach (InstructionChoice option in GetAvailableInstructionChoices())
                {
                    if (string.Equals(option.Command, preferredCommand,
                        StringComparison.OrdinalIgnoreCase) &&
                        (category == CommonCommandsLabel ||
                         string.Equals(option.Category, category,
                            StringComparison.Ordinal)))
                    {
                        _commandCombo.Text = option.Display;
                        break;
                    }
                }
            }
        }

        private void KeyTextChanged(object sender, EventArgs e)
        {
            ApplyAutomaticDescription();
            UpdatePreview();
        }

        private void DescriptionTextChanged(object sender, EventArgs e)
        {
            if (!string.Equals(_descriptionBox.Text.Trim(), _lastAutoDescription,
                StringComparison.Ordinal))
            {
                _lastAutoDescription = "";
            }
            UpdatePreview();
        }

        private void DescriptionBoxKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                if (e.Control)
                {
                    AddToPending(sender, EventArgs.Empty);
                }
                e.SuppressKeyPress = true;
            }
        }

        private void PreviewTextChanged(object sender, EventArgs e)
        {
            if (sender == _commandCombo)
            {
                ResetToggleStateIfCommandChanged();
            }
            if (sender == _commandCombo &&
                _selectedKeyToken != null &&
                _selectedKeyToken.Length > 0 &&
                _commandCombo.Text.Trim().Length > 0)
            {
                SetFeedback("已根据按键和指令生成说明，请检查预览。", false);
            }
            UpdateToggleCommandState();
            UpdatePreview();
        }

        private void ApplyAutomaticDescription()
        {
            if (_descriptionBox == null || _commandCombo == null ||
                _keyboardPicker == null)
            {
                return;
            }

            string currentDescription = _descriptionBox.Text.Trim();
            if (currentDescription.Length > 0 &&
                !string.Equals(currentDescription, _lastAutoDescription,
                    StringComparison.Ordinal))
            {
                return;
            }

            string descriptionCommand = _toggleActive
                ? _toggleOriginalCommand : _commandCombo.Text;
            string automatic = Catalog.BuildAutomaticDescription(_keyOptions,
                GetAvailableInstructionChoices(), _selectedKeyToken,
                descriptionCommand);
            if (automatic.Length == 0)
            {
                return;
            }
            if (_toggleActive && _toggleValuesDisplay.Length > 0)
            {
                automatic += "（循环：" + _toggleValuesDisplay + "）";
            }

            _lastAutoDescription = automatic;
            _descriptionBox.Text = automatic;
        }

        private void UpdatePreview()
        {
            if (_previewBox == null)
            {
                return;
            }

            string key = GetSelectedKeyCode();
            string command = Catalog.ResolveInstructionText(
                GetAvailableInstructionChoices(), _commandCombo.Text);
            string description = _descriptionBox.Text.Trim();
            if (_pendingBindings.Count > 0)
            {
                StringBuilder queuedText = new StringBuilder();
                foreach (BindingDraft draft in _pendingBindings)
                {
                    if (queuedText.Length > 0)
                    {
                        queuedText.AppendLine();
                    }
                    queuedText.Append(_service.BuildLine(draft.Key,
                        draft.Command, draft.Description));
                }
                _previewBox.ForeColor = AppColors.Text;
                _previewBox.Text = queuedText.ToString();
                return;
            }
            if (key.Length == 0 && command.Length == 0 && description.Length == 0)
            {
                _previewBox.Text = "填写按键、指令和说明后，这里会显示即将写入的配置行。";
                _previewBox.ForeColor = AppColors.Muted;
                return;
            }

            _previewBox.ForeColor = AppColors.Text;
            _previewBox.Text = _service.BuildLine(
                key.Length == 0 ? "按键" : key,
                command.Length == 0 ? "指令" : command,
                description.Length == 0 ? "说明" : description);
        }

        private void AddToPending(object sender, EventArgs e)
        {
            if (!_settings.IsValid())
            {
                MessageBox.Show(this, _settings.GetValidationMessage() +
                    "\r\n\r\n请先在设置中选择正确的 CFG 文件。",
                    "请先完成设置", MessageBoxButtons.OK, MessageBoxIcon.Information);
                if (!OpenSettings() || !_settings.IsValid())
                {
                    return;
                }
            }

            string key = GetSelectedKeyCode();
            string command = Catalog.ResolveInstructionText(
                GetAvailableInstructionChoices(), _commandCombo.Text);
            string description = _descriptionBox.Text.Trim();
            InputValidation validation = _service.Validate(key, command, description);
            if (!validation.IsValid)
            {
                SetFeedback(validation.Message, true);
                MessageBox.Show(this, validation.Message, "请检查输入",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            InstructionChoice selectedInstruction = Catalog.FindInstruction(
                GetAvailableInstructionChoices(), command);
            if (selectedInstruction == null && _toggleActive)
            {
                selectedInstruction = Catalog.FindInstruction(
                    GetAvailableInstructionChoices(), _toggleOriginalCommand);
            }
            string selectedRisk = selectedInstruction == null
                ? "" : selectedInstruction.Risk;
            if (Catalog.RequiresHighRiskConfirmation(command, selectedRisk))
            {
                DialogResult riskAnswer = MessageBox.Show(this,
                    "该指令或预设包含高风险操作：" + command +
                    "\r\n\r\n确定要加入待写入列表吗？",
                    "高风险指令确认", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
                if (riskAnswer != DialogResult.Yes)
                {
                    return;
                }
            }

            int existingIndex = -1;
            for (int index = 0; index < _pendingBindings.Count; index++)
            {
                if (string.Equals(_pendingBindings[index].Key, key,
                    StringComparison.OrdinalIgnoreCase))
                {
                    existingIndex = index;
                    break;
                }
            }
            if (existingIndex >= 0)
            {
                DialogResult replace = MessageBox.Show(this,
                    "按键 " + key + " 已经在待写入列表中。\r\n是否用当前指令替换它？",
                    "替换待写入绑定", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
                if (replace != DialogResult.Yes)
                {
                    return;
                }
                _pendingBindings[existingIndex] = new BindingDraft
                {
                    Key = key,
                    Command = command,
                    Description = description
                };
            }
            else
            {
                _pendingBindings.Add(new BindingDraft
                {
                    Key = key,
                    Command = command,
                    Description = description
                });
            }

            SetSelectedKey("");
            _commandCombo.Text = "";
            _descriptionBox.Text = "";
            _lastAutoDescription = "";
            RefreshPendingBindings();
            SetFeedback("已加入待写入列表，请继续选择下一个按键。", false);
            AppendSessionLog("加入待写入 | " + _service.BuildLine(key, command,
                description));
            _keyboardPicker.Focus();
        }

        private void CommitPendingBindings(object sender, EventArgs e)
        {
            if (_pendingBindings.Count == 0)
            {
                MessageBox.Show(this, "待写入列表为空。", "没有可写入的绑定",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!_settings.IsValid())
            {
                MessageBox.Show(this, _settings.GetValidationMessage(),
                    "配置不可用", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                if (!OpenSettings() || !_settings.IsValid())
                {
                    return;
                }
            }

            StringBuilder duplicatesPrompt = new StringBuilder();
            bool hasDuplicates = false;
            HashSet<string> checkedKeys = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            foreach (BindingDraft draft in _pendingBindings)
            {
                if (!checkedKeys.Add(draft.Key))
                {
                    continue;
                }

                List<string> existing;
                try
                {
                    existing = _service.FindExistingBindings(draft.Key);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "读取现有配置失败：" + ex.Message,
                        "无法检查重复键", MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    return;
                }
                if (existing.Count == 0)
                {
                    continue;
                }

                hasDuplicates = true;
                duplicatesPrompt.AppendLine("按键 " + draft.Key + " 已存在：");
                duplicatesPrompt.AppendLine(existing[0]);
                if (existing.Count > 1)
                {
                    duplicatesPrompt.AppendLine("另有 " + (existing.Count - 1) +
                        " 条同键绑定。");
                }
                duplicatesPrompt.AppendLine();
            }

            if (hasDuplicates)
            {
                duplicatesPrompt.Append("继续写入后，同一个按键会替换为最新绑定，" +
                    "其他重复的同键行会被清理。是否继续？");
                if (MessageBox.Show(this, duplicatesPrompt.ToString(),
                    "检测到重复按键", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) !=
                    DialogResult.Yes)
                {
                    SetFeedback("已取消写入，待写入列表未改变。", false);
                    return;
                }
            }

            int count = _pendingBindings.Count;
            BindResult result;
            try
            {
                UseWaitCursor = true;
                result = _service.AppendBindings(_pendingBindings);
            }
            finally
            {
                UseWaitCursor = false;
            }

            if (!result.Success)
            {
                SetFeedback(result.Message, true);
                MessageBox.Show(this, result.Message, "写入失败",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                RefreshLog();
                return;
            }

            SetFeedback("● 已同时写入 " + count + " 条绑定，原文件已备份。", false);
            _commandCombo.Text = "";
            _descriptionBox.Text = "";
            _lastAutoDescription = "";
            _pendingBindings.Clear();
            SetSelectedKey("");
            RefreshPendingBindings();
            AppendSessionLog("批量添加成功 | " + count + " 条");
            AppendSessionLog("备份文件 | " + result.BackupPath);
            RefreshConfigState();
            UpdatePreview();
            _keyboardPicker.Focus();
        }

        private void ClearInputs(object sender, EventArgs e)
        {
            SetSelectedKey("");
            _commandCombo.Text = "";
            _descriptionBox.Text = "";
            _lastAutoDescription = "";
            SetFeedback("输入已清空。", false);
            _keyboardPicker.Focus();
            UpdatePreview();
        }

        private void RefreshPendingBindings()
        {
            if (_pendingList == null)
            {
                return;
            }

            _pendingList.BeginUpdate();
            try
            {
                _pendingList.Items.Clear();
                foreach (BindingDraft draft in _pendingBindings)
                {
                    _pendingList.Items.Add(draft.Key + "  ·  " + draft.Command);
                }
            }
            finally
            {
                _pendingList.EndUpdate();
            }

            _pendingCountLabel.Text = "待写入绑定（" + _pendingBindings.Count + "）";
            _commitButton.Text = "添加绑定（" + _pendingBindings.Count + "）";
            _commitButton.Enabled = _pendingBindings.Count > 0 &&
                _settings.IsValid();

            List<string> queuedTokens = new List<string>();
            foreach (BindingDraft draft in _pendingBindings)
            {
                queuedTokens.Add(draft.Key);
            }
            _keyboardPicker.SetQueuedTokens(queuedTokens);
            _mouseStrip.SetQueuedTokens(queuedTokens);
            UpdatePreview();
        }

        private void RemovePendingBinding(object sender, EventArgs e)
        {
            if (_pendingList.SelectedIndex < 0 ||
                _pendingList.SelectedIndex >= _pendingBindings.Count)
            {
                SetFeedback("请先在待写入列表中选择一条绑定。", true);
                return;
            }

            _pendingBindings.RemoveAt(_pendingList.SelectedIndex);
            RefreshPendingBindings();
            SetFeedback("已从待写入列表移除。", false);
        }

        private void ClearPendingBindings(object sender, EventArgs e)
        {
            if (_pendingBindings.Count == 0)
            {
                return;
            }
            if (MessageBox.Show(this, "确定清空全部待写入绑定吗？",
                "清空待写入", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            {
                return;
            }

            _pendingBindings.Clear();
            RefreshPendingBindings();
            SetFeedback("待写入列表已清空。", false);
        }

        private void PendingListDoubleClick(object sender, EventArgs e)
        {
            if (_pendingList.SelectedIndex < 0 ||
                _pendingList.SelectedIndex >= _pendingBindings.Count)
            {
                return;
            }

            BindingDraft draft = _pendingBindings[_pendingList.SelectedIndex];
            _pendingBindings.RemoveAt(_pendingList.SelectedIndex);
            SetSelectedKey(draft.Key);

            InstructionChoice choice = Catalog.FindInstruction(
                GetAvailableInstructionChoices(),
                draft.Command);
            if (choice != null)
            {
                _categoryButton.Text = choice.Category;
                RefreshCommandChoices(draft.Command);
            }
            _commandCombo.Text = draft.Command;
            _descriptionBox.Text = draft.Description;
            string automatic = Catalog.BuildAutomaticDescription(_keyOptions,
                GetAvailableInstructionChoices(), draft.Key, draft.Command);
            _lastAutoDescription = string.Equals(automatic, draft.Description,
                StringComparison.Ordinal) ? automatic : "";
            RefreshPendingBindings();
            SetFeedback("已取出并载入当前编辑区，修改后可重新加入。", false);
        }

        private void ShowKeypadMenu(object sender, EventArgs e)
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Font = UiFonts.Body;
            menu.ShowImageMargin = false;

            for (int index = 0; index <= 9; index++)
            {
                string key = "KP_" + index;
                ToolStripMenuItem item = new ToolStripMenuItem(
                    "小键盘 " + index + "（" + key + "）");
                item.Click += delegate
                {
                    _keyCombo.Text = key;
                    ApplyAutomaticDescription();
                    UpdatePreview();
                    _keyCombo.Focus();
                };
                menu.Items.Add(item);
            }

            menu.Closed += delegate { menu.Dispose(); };
            Control anchor = sender as Control;
            if (anchor == null)
            {
                anchor = _keyCombo;
            }
            menu.Show(anchor, new Point(0, anchor.Height));
        }

        private void UndoLastBinding(object sender, EventArgs e)
        {
            if (!_service.CanUndo())
            {
                MessageBox.Show(this,
                    "没有可撤销的添加记录，或配置文件在添加后被其他程序修改过。\r\n" +
                    "可以在 backups 文件夹中手动恢复备份。",
                    "无法撤销", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (MessageBox.Show(this,
                "将移除上一次由本工具追加的绑定，并在 backups 中保存撤销前备份。\r\n" +
                "是否继续？", "撤销上一次添加",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            BindResult result = _service.UndoLast();
            if (!result.Success)
            {
                SetFeedback(result.Message, true);
                MessageBox.Show(this, result.Message, "撤销失败",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                RefreshLog();
                return;
            }

            SetFeedback("● 已撤销上一次添加。", false);
            AppendSessionLog("撤销成功 | " + result.BackupPath);
            RefreshConfigState();
        }

        private void OpenConfigDirectory(object sender, EventArgs e)
        {
            if (!_settings.IsValid())
            {
                MessageBox.Show(this, _settings.GetValidationMessage(), "配置不可用",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                string cfgPath = _settings.GetResolvedCfgPath();
                Process.Start("explorer.exe", "/select,\"" + cfgPath + "\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "无法打开配置目录：" + ex.Message, "打开失败",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenConfigFile(object sender, EventArgs e)
        {
            if (!_settings.IsValid())
            {
                MessageBox.Show(this, _settings.GetValidationMessage(), "配置不可用",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo();
                startInfo.FileName = _settings.GetResolvedCfgPath();
                startInfo.UseShellExecute = true;
                Process.Start(startInfo);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "无法打开 CFG 文件：" + ex.Message, "打开失败",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenDeveloperSettings()
        {
            using (DeveloperSettingsForm dialog = new DeveloperSettingsForm(_paths))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                PresetLoadResult<InstructionChoice> instructionResult =
                    InstructionPresetStore.TryLoad(_paths.Root);
                PresetLoadResult<KeyPreset> keyResult =
                    KeyPresetStore.TryLoad(_paths.Root);
                if (!instructionResult.Success || !keyResult.Success)
                {
                    MessageBox.Show(this,
                        "预设保存后重新加载失败，当前界面继续使用保存前的数据。" +
                        Environment.NewLine + instructionResult.Error +
                        Environment.NewLine + keyResult.Error,
                        "预设重新加载失败", MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }
                _instructionOptions = InstructionPresetStore.FilterEnabled(
                    instructionResult.Items);
                _keyPresets = KeyPresetStore.EnsureDefaults(_paths.Root,
                    keyResult.Items);
                if (_categoryMenu != null)
                {
                    _categoryMenu.Dispose();
                    _categoryMenu = null;
                }
                BuildCategoryMenu();
                _categoryButton.Text = CommonCommandsLabel;
                _commandCombo.Text = "";
                _descriptionBox.Text = "";
                _lastAutoDescription = "";
                RefreshCommandChoices("");
                SetSelectedKey(_selectedKeyToken);
                SetFeedback("开发者预设已保存并重新加载。", false);
                AppendSessionLog("更新开发者预设 | 指令 " +
                    _instructionOptions.Count + " 条 | 按键专属 " +
                    _keyPresets.Count + " 条");
            }
        }

        private bool OpenSettings()
        {
            using (SettingsForm dialog = new SettingsForm(_settings, _paths))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    RefreshConfigState();
                    return false;
                }
            }

            _settings = AppSettings.Load(_paths);
            _service = new BindService(_settings, _paths);
            _lastAutoDescription = "";
            RefreshConfigState();
            SetFeedback("设置已保存。", false);
            AppendSessionLog("更新设置 | " + (_settings.IsValid()
                ? _settings.GetResolvedCfgPath() : _settings.GetValidationMessage()));
            return _settings.IsValid();
        }

        private void RefreshConfigState()
        {
            string message = _settings.GetValidationMessage();
            bool valid = _settings.IsValid();
            if (valid)
            {
                _configPill.BackColor = AppColors.PrimarySoft;
                _configStateLabel.ForeColor = AppColors.Primary;
                _configStateLabel.Text = "● 配置已就绪";
                _pathLabel.Text = _settings.GetResolvedCfgPath();
                _pathLabel.ForeColor = AppColors.Text;
            }
            else
            {
                _configPill.BackColor = AppColors.DangerBg;
                _configStateLabel.ForeColor = AppColors.DangerText;
                _configStateLabel.Text = "● 配置不可用";
                _pathLabel.Text = message + "  请点击“更改设置”。";
                _pathLabel.ForeColor = AppColors.DangerText;
            }

            bool canUndo = _service.CanUndo();
            _undoButton.Enabled = canUndo;
            if (canUndo)
            {
                _undoButton.Text = "撤销上次添加";
            }
            else
            {
                _undoButton.Text = "无可用撤销";
            }
            if (_addButton != null)
            {
                _addButton.Enabled = valid;
            }
            if (_commitButton != null)
            {
                _commitButton.Enabled = valid && _pendingBindings.Count > 0;
            }
            if (_openCfgButton != null)
            {
                _openCfgButton.Enabled = valid;
            }
            _configPill.Invalidate(true);
        }

        private void SetFeedback(string text, bool error)
        {
            _feedbackLabel.Text = text;
            _feedbackLabel.ForeColor = error ? AppColors.DangerText : AppColors.Success;
        }

        private void LoadExistingLog()
        {
            string existing = PortableLog.ReadTail(_paths, 35);
            _logBox.Text = existing;
            if (existing.Length == 0)
            {
                _logBox.Text = "[" + DateTime.Now.ToString("HH:mm:ss") +
                    "] 程序已启动，设置、备份与操作记录均保存在程序目录。\r\n";
            }
        }

        private void RefreshLog()
        {
            _logBox.Text = PortableLog.ReadTail(_paths, 35);
            _logBox.SelectionStart = _logBox.TextLength;
            _logBox.ScrollToCaret();
        }

        private void AppendSessionLog(string message)
        {
            string line = "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + message + "\r\n";
            _logBox.AppendText(line);
            _logBox.SelectionStart = _logBox.TextLength;
            _logBox.ScrollToCaret();
        }

    }
}
