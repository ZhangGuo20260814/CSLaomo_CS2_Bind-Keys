using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Cs2BindTool
{
    public sealed class SettingsForm : Form
    {
        private readonly AppSettings _settings;
        private readonly AppPaths _paths;
        private readonly TextBox _pathBox;
        private readonly Label _statusLabel;
        private readonly RoundedButton _saveButton;

        public SettingsForm(AppSettings settings, AppPaths paths)
        {
            _settings = settings;
            _paths = paths;
            Text = "CFG 路径设置";
            ClientSize = new Size(760, 360);
            MinimumSize = new Size(680, 340);
            MaximizeBox = false;
            MinimizeBox = false;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            UiHelpers.ConfigureForm(this);
            StartPosition = FormStartPosition.CenterParent;

            RoundedPanel card = new RoundedPanel();
            card.Dock = DockStyle.Fill;
            card.Padding = new Padding(20);
            Controls.Add(card);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 2;
            layout.RowCount = 7;
            layout.BackColor = Color.Transparent;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            card.Controls.Add(layout);

            Label title = UiHelpers.MakeLabel("CFG 路径设置", UiFonts.Section,
                AppColors.Text);
            title.Font = new Font(UiFonts.Section.FontFamily, 15F, FontStyle.Bold);
            layout.SetColumnSpan(title, 2);
            layout.Controls.Add(title, 0, 0);

            Label pathLabel = UiHelpers.MakeLabel("CFG 文件路径", UiFonts.BodyBold,
                AppColors.Text);
            layout.SetColumnSpan(pathLabel, 2);
            layout.Controls.Add(pathLabel, 0, 1);

            _pathBox = new TextBox();
            _pathBox.Font = UiFonts.Body;
            _pathBox.BorderStyle = BorderStyle.FixedSingle;
            _pathBox.Dock = DockStyle.Fill;
            _pathBox.Margin = new Padding(0, 2, 8, 4);
            _pathBox.Text = _settings.CfgPath;
            _pathBox.TextChanged += PathBoxTextChanged;
            layout.Controls.Add(_pathBox, 0, 2);

            RoundedButton browseButton = new RoundedButton();
            browseButton.Text = "浏览";
            browseButton.Dock = DockStyle.Fill;
            browseButton.Margin = new Padding(0, 1, 0, 3);
            browseButton.Click += BrowseButtonClick;
            layout.Controls.Add(browseButton, 1, 2);

            _statusLabel = UiHelpers.MakeLabel("", UiFonts.Small, AppColors.Muted);
            _statusLabel.Padding = new Padding(1, 0, 0, 4);
            layout.SetColumnSpan(_statusLabel, 2);
            layout.Controls.Add(_statusLabel, 0, 3);

            RoundedPanel hintPanel = new RoundedPanel();
            hintPanel.BackColor = ColorTranslator.FromHtml("#F8FAFC");
            hintPanel.Padding = new Padding(14, 10, 14, 10);
            hintPanel.Dock = DockStyle.Fill;
            hintPanel.Margin = new Padding(0, 4, 0, 12);
            layout.SetColumnSpan(hintPanel, 2);
            layout.Controls.Add(hintPanel, 0, 4);

            Label hint = new Label();
            hint.Dock = DockStyle.Fill;
            hint.Font = UiFonts.Small;
            hint.ForeColor = AppColors.Muted;
            hint.BackColor = Color.Transparent;
            hint.Text = "程序不写死任何电脑的路径。\r\n" +
                        "可以把程序目录整体复制到其他电脑，再在这里重新选择 CFG 文件。\r\n" +
                        "也支持使用环境变量，例如 %ProgramFiles%\\Steam\\steamapps\\common\\...。";
            hintPanel.Controls.Add(hint);

            _saveButton = new RoundedButton();
            _saveButton.Text = "保存";
            _saveButton.Kind = ButtonKind.Primary;
            _saveButton.Width = 108;
            _saveButton.Height = 36;
            _saveButton.Anchor = AnchorStyles.Right;
            _saveButton.Click += SaveButtonClick;

            RoundedButton cancelButton = new RoundedButton();
            cancelButton.Text = "取消";
            cancelButton.Width = 96;
            cancelButton.Height = 36;
            cancelButton.Anchor = AnchorStyles.Right;
            cancelButton.DialogResult = DialogResult.Cancel;

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.Dock = DockStyle.Fill;
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.WrapContents = false;
            buttons.BackColor = Color.Transparent;
            buttons.Margin = new Padding(0);
            buttons.Controls.Add(_saveButton);
            buttons.Controls.Add(cancelButton);
            layout.SetColumnSpan(buttons, 2);
            layout.Controls.Add(buttons, 0, 6);
            layout.Controls.Add(new Label(), 0, 5);

            AcceptButton = _saveButton;
            CancelButton = cancelButton;
            UpdateStatus();
        }

        private void PathBoxTextChanged(object sender, EventArgs e)
        {
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            string oldPath = _settings.CfgPath;
            _settings.CfgPath = _pathBox.Text;
            string message = _settings.GetValidationMessage();
            bool valid = string.Equals(message, "配置已就绪", StringComparison.Ordinal);
            _statusLabel.Text = valid ? "● " + message : "● " + message;
            _statusLabel.ForeColor = valid ? AppColors.Success : AppColors.DangerText;
            _saveButton.Enabled = valid;
            _settings.CfgPath = oldPath;
        }

        private void BrowseButtonClick(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "选择 CS2 的 CFG 文件";
                dialog.Filter = "CS2 配置文件 (*.cfg)|*.cfg|所有文件 (*.*)|*.*";
                dialog.CheckFileExists = true;
                dialog.Multiselect = false;

                string currentValue = _pathBox.Text.Trim();
                if (currentValue.Length > 0)
                {
                    try
                    {
                        string expanded = Environment.ExpandEnvironmentVariables(currentValue);
                        string directory = Path.GetDirectoryName(expanded);
                        if (!string.IsNullOrEmpty(directory) && Directory.Exists(directory))
                        {
                            dialog.InitialDirectory = directory;
                        }
                    }
                    catch
                    {
                    }
                }

                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    _pathBox.Text = dialog.FileName;
                }
            }
        }

        private void SaveButtonClick(object sender, EventArgs e)
        {
            string value = _pathBox.Text.Trim();
            if (value.Length == 0)
            {
                MessageBox.Show(this, "请选择 CFG 文件。", "无法保存",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            AppSettings candidate = new AppSettings(_paths);
            candidate.CfgPath = value;
            if (!candidate.IsValid())
            {
                MessageBox.Show(this, candidate.GetValidationMessage(), "配置无效",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                candidate.Save();
                _settings.CfgPath = candidate.CfgPath;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "保存设置失败：" + ex.Message, "保存失败",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
