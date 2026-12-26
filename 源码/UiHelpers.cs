using System.Drawing;
using System.Windows.Forms;

namespace Cs2BindTool
{
    internal static class UiHelpers
    {
        public static Label MakeLabel(string text, Font font, Color color)
        {
            Label label = new Label();
            label.AutoSize = false;
            label.Text = text;
            label.Font = font;
            label.ForeColor = color;
            label.BackColor = Color.Transparent;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.Dock = DockStyle.Fill;
            label.Margin = new Padding(0);
            return label;
        }

        public static TextBox MakeTextBox(bool multiline)
        {
            TextBox textBox = new TextBox();
            textBox.Font = multiline ? UiFonts.Mono : UiFonts.Body;
            textBox.BorderStyle = BorderStyle.FixedSingle;
            textBox.BackColor = AppColors.Card;
            textBox.ForeColor = AppColors.Text;
            textBox.Multiline = multiline;
            textBox.Margin = new Padding(0);
            if (multiline)
            {
                textBox.ScrollBars = ScrollBars.Vertical;
            }
            return textBox;
        }

        public static ComboBox MakeComboBox()
        {
            ComboBox comboBox = new ComboBox();
            comboBox.DropDownStyle = ComboBoxStyle.DropDown;
            comboBox.FlatStyle = FlatStyle.Flat;
            comboBox.BackColor = AppColors.Card;
            comboBox.ForeColor = AppColors.Text;
            comboBox.Font = UiFonts.Body;
            comboBox.Margin = new Padding(0);
            comboBox.IntegralHeight = false;
            comboBox.DropDownHeight = 280;
            comboBox.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
            comboBox.AutoCompleteSource = AutoCompleteSource.ListItems;
            return comboBox;
        }

        public static RoundedPanel MakeInputShell(Control field)
        {
            RoundedPanel shell = new RoundedPanel();
            shell.Dock = DockStyle.Fill;
            shell.BackColor = AppColors.Card;
            shell.CornerRadius = 7;
            shell.Padding = new Padding(3, 2, 3, 2);
            shell.Margin = new Padding(0);

            field.Dock = DockStyle.Fill;
            field.Margin = new Padding(0);
            shell.Controls.Add(field);
            return shell;
        }

        public static void ConfigureForm(Form form)
        {
            form.Font = UiFonts.Body;
            form.BackColor = AppColors.Bg;
            form.ForeColor = AppColors.Text;
            form.AutoScaleMode = AutoScaleMode.Dpi;
            form.StartPosition = FormStartPosition.CenterScreen;
            form.ShowIcon = false;
        }
    }
}
