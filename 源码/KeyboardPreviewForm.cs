using System;
using System.Drawing;
using System.Windows.Forms;

namespace Cs2BindTool
{
    public sealed class KeyboardPreviewForm : Form
    {
        public KeyboardPreviewForm()
        {
            Text = "全键盘布局方案";
            ClientSize = new Size(1120, 620);
            MinimumSize = new Size(1000, 580);
            UiHelpers.ConfigureForm(this);
            BuildInterface();
        }

        private void BuildInterface()
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.BackColor = AppColors.Bg;
            root.Padding = new Padding(20, 16, 20, 16);
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            Controls.Add(root);

            root.Controls.Add(BuildHeader(), 0, 0);
            root.Controls.Add(BuildKeyboardCard(), 0, 1);

            Label footer = UiHelpers.MakeLabel(
                "蓝色键为当前示例选择；灰色键暂不直接绑定；小键盘按键会使用 KP_ 前缀。",
                UiFonts.Small, AppColors.Muted);
            footer.TextAlign = ContentAlignment.MiddleLeft;
            root.Controls.Add(footer, 0, 2);
        }

        private Control BuildHeader()
        {
            TableLayoutPanel header = new TableLayoutPanel();
            header.Dock = DockStyle.Fill;
            header.BackColor = Color.Transparent;
            header.ColumnCount = 2;
            header.RowCount = 1;
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 66F));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            LogoPanel logo = new LogoPanel();
            logo.Dock = DockStyle.Fill;
            logo.Margin = new Padding(0, 4, 12, 4);
            header.Controls.Add(logo, 0, 0);

            TableLayoutPanel titles = new TableLayoutPanel();
            titles.Dock = DockStyle.Fill;
            titles.BackColor = Color.Transparent;
            titles.ColumnCount = 1;
            titles.RowCount = 2;
            titles.RowStyles.Add(new RowStyle(SizeType.Absolute, 43F));
            titles.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            header.Controls.Add(titles, 1, 0);

            Label title = UiHelpers.MakeLabel("全键盘按键选择", UiFonts.Title,
                AppColors.Text);
            title.Font = new Font(UiFonts.Title.FontFamily, 20F, FontStyle.Bold);
            titles.Controls.Add(title, 0, 0);
            Label subtitle = UiHelpers.MakeLabel(
                "静态布局预览 · 主键盘 · 方向键 · 小键盘 · 鼠标键",
                UiFonts.Subtitle, AppColors.Muted);
            titles.Controls.Add(subtitle, 0, 1);
            return header;
        }

        private Control BuildKeyboardCard()
        {
            RoundedPanel card = new RoundedPanel();
            card.Dock = DockStyle.Fill;
            card.CornerRadius = 12;
            card.Padding = new Padding(16, 12, 16, 12);
            card.Margin = new Padding(0, 2, 0, 8);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.BackColor = Color.Transparent;
            layout.ColumnCount = 1;
            layout.RowCount = 5;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 25F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 27F));
            card.Controls.Add(layout);

            RoundedPanel selected = new RoundedPanel();
            selected.Dock = DockStyle.Fill;
            selected.BackColor = AppColors.PrimarySoft;
            selected.CornerRadius = 8;
            selected.Padding = new Padding(12, 4, 12, 4);
            selected.Margin = new Padding(0, 0, 0, 8);
            layout.Controls.Add(selected, 0, 0);

            Label selectedLabel = UiHelpers.MakeLabel(
                "已选按键    小键盘 2    ·    KP_2",
                UiFonts.BodyBold, AppColors.Primary);
            selectedLabel.TextAlign = ContentAlignment.MiddleLeft;
            selected.Controls.Add(selectedLabel);

            KeyboardPicker keyboard = new KeyboardPicker();
            keyboard.Dock = DockStyle.Fill;
            keyboard.Margin = new Padding(0, 0, 0, 4);
            keyboard.SelectedToken = "KP_2";
            layout.Controls.Add(keyboard, 0, 1);

            Label mouseTitle = UiHelpers.MakeLabel("鼠标按键", UiFonts.BodyBold,
                AppColors.Text);
            mouseTitle.Margin = new Padding(2, 2, 0, 0);
            layout.Controls.Add(mouseTitle, 0, 2);

            MouseKeyStrip mouseStrip = new MouseKeyStrip();
            mouseStrip.Dock = DockStyle.Fill;
            mouseStrip.Margin = new Padding(0, 0, 0, 4);
            layout.Controls.Add(mouseStrip, 0, 3);

            Label hint = UiHelpers.MakeLabel(
                "主键盘数字键 2 = 2；小键盘数字键 2 = KP_2。点击后由蓝色键帽标记当前选择。",
                UiFonts.Small, AppColors.Muted);
            layout.Controls.Add(hint, 0, 4);
            return card;
        }
    }
}
