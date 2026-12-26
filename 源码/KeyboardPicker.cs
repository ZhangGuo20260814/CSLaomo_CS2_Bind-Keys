using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Cs2BindTool
{
    public sealed class KeyboardKeySpec
    {
        public string Label { get; set; }
        public string SubLabel { get; set; }
        public string Token { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public float WidthUnits { get; set; }
        public float HeightUnits { get; set; }
        public bool Disabled { get; set; }

        public KeyboardKeySpec()
        {
            WidthUnits = 1F;
            HeightUnits = 1F;
        }
    }

    public static class FullKeyboardLayout
    {
        public const float RowUnit = 1.12F;
        public const int RowCount = 6;

        public static List<KeyboardKeySpec> Build()
        {
            List<KeyboardKeySpec> keys = new List<KeyboardKeySpec>();

            Add(keys, "Esc", "ESCAPE", 0F, 0F, 1F);
            Add(keys, "F1", "F1", 2F, 0F, 1F);
            Add(keys, "F2", "F2", 3F, 0F, 1F);
            Add(keys, "F3", "F3", 4F, 0F, 1F);
            Add(keys, "F4", "F4", 5F, 0F, 1F);
            Add(keys, "F5", "F5", 6.25F, 0F, 1F);
            Add(keys, "F6", "F6", 7.25F, 0F, 1F);
            Add(keys, "F7", "F7", 8.25F, 0F, 1F);
            Add(keys, "F8", "F8", 9.25F, 0F, 1F);
            Add(keys, "F9", "F9", 10.5F, 0F, 1F);
            Add(keys, "F10", "F10", 11.5F, 0F, 1F);
            Add(keys, "F11", "F11", 12.5F, 0F, 1F);
            Add(keys, "F12", "F12", 13.5F, 0F, 1F);

            Add(keys, "`  ~", "SCANCODE53", 0F, 1.12F, 1F);
            string[] digits = new string[] { "1", "2", "3", "4", "5", "6", "7",
                "8", "9", "0" };
            for (int index = 0; index < digits.Length; index++)
            {
                Add(keys, digits[index], digits[index], index + 1F, 1.12F, 1F);
            }
            Add(keys, "-", "-", 11F, 1.12F, 1F);
            Add(keys, "=", "=", 12F, 1.12F, 1F);
            Add(keys, "Backspace", "BACKSPACE", 13F, 1.12F, 2F);

            Add(keys, "Tab", "TAB", 0F, 2.24F, 1.5F);
            string[] qwerty = new string[] { "Q", "W", "E", "R", "T", "Y", "U",
                "I", "O", "P" };
            for (int index = 0; index < qwerty.Length; index++)
            {
                Add(keys, qwerty[index], qwerty[index], 1.5F + index, 2.24F, 1F);
            }
            Add(keys, "[", "[", 11.5F, 2.24F, 1F);
            Add(keys, "]", "]", 12.5F, 2.24F, 1F);
            Add(keys, "\\", "\\", 13.5F, 2.24F, 1.5F);

            Add(keys, "Caps", "CAPSLOCK", 0F, 3.36F, 1.75F);
            string[] home = new string[] { "A", "S", "D", "F", "G", "H", "J",
                "K", "L" };
            for (int index = 0; index < home.Length; index++)
            {
                Add(keys, home[index], home[index], 1.75F + index, 3.36F, 1F);
            }
            Add(keys, ";", "semicolon", 10.75F, 3.36F, 1F);
            Add(keys, "'", "'", 11.75F, 3.36F, 1F);
            Add(keys, "Enter", "ENTER", 12.75F, 3.36F, 2.25F);

            Add(keys, "Shift", "LSHIFT", 0F, 4.48F, 2.25F);
            string[] bottomLetters = new string[] { "Z", "X", "C", "V", "B",
                "N", "M" };
            for (int index = 0; index < bottomLetters.Length; index++)
            {
                Add(keys, bottomLetters[index], bottomLetters[index],
                    2.25F + index, 4.48F, 1F);
            }
            Add(keys, ",", ",", 9.25F, 4.48F, 1F);
            Add(keys, ".", ".", 10.25F, 4.48F, 1F);
            Add(keys, "/", "/", 11.25F, 4.48F, 1F);
            Add(keys, "Shift", "RSHIFT", 12.25F, 4.48F, 2.75F);

            Add(keys, "Ctrl", "LCTRL", 0F, 5.6F, 1.25F);
            Add(keys, "Win", "WIN", 1.25F, 5.6F, 1.25F, true);
            Add(keys, "Alt", "LALT", 2.5F, 5.6F, 1.25F);
            Add(keys, "Space", "SPACE", 3.75F, 5.6F, 6.25F);
            Add(keys, "Alt", "RALT", 10F, 5.6F, 1.25F);
            Add(keys, "Win", "WIN", 11.25F, 5.6F, 1.25F, true);
            Add(keys, "Menu", "MENU", 12.5F, 5.6F, 1.25F, true);
            Add(keys, "Ctrl", "RCTRL", 13.75F, 5.6F, 1.25F);

            Add(keys, "PrtSc", "PRINTSCREEN", 15.4F, 0F, 1F, true);
            Add(keys, "Scroll", "SCROLLLOCK", 16.4F, 0F, 1F, true);
            Add(keys, "Pause", "PAUSE", 17.4F, 0F, 1F, true);
            Add(keys, "Ins", "INS", 15.4F, 1.12F, 1F);
            Add(keys, "Home", "HOME", 16.4F, 1.12F, 1F);
            Add(keys, "PgUp", "PGUP", 17.4F, 1.12F, 1F);
            Add(keys, "Del", "DEL", 15.4F, 2.24F, 1F);
            Add(keys, "End", "END", 16.4F, 2.24F, 1F);
            Add(keys, "PgDn", "PGDN", 17.4F, 2.24F, 1F);
            Add(keys, "↑", "UPARROW", 16.4F, 4.48F, 1F);
            Add(keys, "←", "LEFTARROW", 15.4F, 5.6F, 1F);
            Add(keys, "↓", "DOWNARROW", 16.4F, 5.6F, 1F);
            Add(keys, "→", "RIGHTARROW", 17.4F, 5.6F, 1F);

            Add(keys, "Num", "KP_NUMLOCK", 18.8F, 1.12F, 1F, true);
            Add(keys, "/", "KP_DIVIDE", 19.8F, 1.12F, 1F);
            Add(keys, "*", "KP_MULTIPLY", 20.8F, 1.12F, 1F);
            Add(keys, "-", "KP_MINUS", 21.8F, 1.12F, 1F);
            AddNumpad(keys, "7", 18.8F, 2.24F);
            AddNumpad(keys, "8", 19.8F, 2.24F);
            AddNumpad(keys, "9", 20.8F, 2.24F);
            Add(keys, "+", "KP_PLUS", 21.8F, 2.24F, 1F, 2.24F, false);
            AddNumpad(keys, "4", 18.8F, 3.36F);
            AddNumpad(keys, "5", 19.8F, 3.36F);
            AddNumpad(keys, "6", 20.8F, 3.36F);
            Add(keys, "1", "KP_1", 18.8F, 4.48F, 1F, 1F, false, "KP_1");
            Add(keys, "2", "KP_2", 19.8F, 4.48F, 1F, 1F, false, "KP_2");
            Add(keys, "3", "KP_3", 20.8F, 4.48F, 1F, 1F, false, "KP_3");
            Add(keys, "Enter", "KP_ENTER", 21.8F, 4.48F, 1F, 2.24F, false);
            Add(keys, "0", "KP_0", 18.8F, 5.6F, 2F, 1F, false, "KP_0");
            Add(keys, ".", "KP_DEL", 20.8F, 5.6F, 1F, 1F, false, "KP_DEL");

            return keys;
        }

        private static void AddNumpad(List<KeyboardKeySpec> keys, string label,
            float x, float y)
        {
            Add(keys, label, "KP_" + label, x, y, 1F, 1F, false, "KP_" + label);
        }

        private static void Add(List<KeyboardKeySpec> keys, string label, string token,
            float x, float y, float width)
        {
            Add(keys, label, token, x, y, width, 1F, false, "");
        }

        private static void Add(List<KeyboardKeySpec> keys, string label, string token,
            float x, float y, float width, bool disabled)
        {
            Add(keys, label, token, x, y, width, 1F, disabled, "");
        }

        private static void Add(List<KeyboardKeySpec> keys, string label, string token,
            float x, float y, float width, float height, bool disabled)
        {
            Add(keys, label, token, x, y, width, height, disabled, "");
        }

        private static void Add(List<KeyboardKeySpec> keys, string label, string token,
            float x, float y, float width, float height, bool disabled, string subLabel)
        {
            keys.Add(new KeyboardKeySpec
            {
                Label = label,
                Token = token,
                SubLabel = subLabel,
                X = x,
                Y = y,
                WidthUnits = width,
                HeightUnits = height,
                Disabled = disabled
            });
        }
    }

    public sealed class KeyboardPicker : Control
    {
        private readonly List<KeyboardKeySpec> _keys;
        private readonly ToolTip _toolTip;
        private readonly HashSet<string> _queuedTokens;
        private string _selectedToken;
        private string _hoverToken;

        public event EventHandler SelectedKeyChanged;

        public string SelectedToken
        {
            get { return _selectedToken; }
            set
            {
                _selectedToken = value == null ? "" : value.Trim();
                Invalidate();
            }
        }

        public KeyboardPicker()
        {
            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            _keys = FullKeyboardLayout.Build();
            _queuedTokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            _selectedToken = "";
            _toolTip = new ToolTip();
            _toolTip.InitialDelay = 250;
            _toolTip.ReshowDelay = 100;
            Cursor = Cursors.Default;
            TabStop = true;
        }

        public void SetQueuedTokens(IEnumerable<string> tokens)
        {
            _queuedTokens.Clear();
            if (tokens != null)
            {
                foreach (string token in tokens)
                {
                    if (!string.IsNullOrEmpty(token))
                    {
                        _queuedTokens.Add(token);
                    }
                }
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Rectangle deck = new Rectangle(1, 1, Width - 3, Height - 3);
            using (GraphicsPath deckPath = RoundedGeometry.Create(deck, 12))
            using (SolidBrush deckBrush = new SolidBrush(ColorTranslator.FromHtml("#F3F6FA")))
            using (Pen deckPen = new Pen(ColorTranslator.FromHtml("#DCE3EC"), 1F))
            {
                e.Graphics.FillPath(deckBrush, deckPath);
                e.Graphics.DrawPath(deckPen, deckPath);
            }

            float unitX = (Width - 34F) / 22.8F;
            float unitY = (Height - 24F) / 6.72F;
            float unit = Math.Min(unitX, unitY);
            float originX = (Width - unit * 22.8F) / 2F;
            float originY = (Height - unit * 6.72F) / 2F;
            float gap = Math.Max(3F, unit * 0.11F);

            foreach (KeyboardKeySpec key in _keys)
            {
                float left = originX + key.X * unit + gap / 2F;
                float top = originY + key.Y * unit + gap / 2F;
                float width = key.WidthUnits * unit - gap;
                float height = key.HeightUnits * unit - gap;
                bool selected = string.Equals(key.Token, _selectedToken,
                    StringComparison.OrdinalIgnoreCase);
                bool queued = _queuedTokens.Contains(key.Token);
                bool hovered = string.Equals(key.Token, _hoverToken,
                    StringComparison.OrdinalIgnoreCase);
                DrawKey(e.Graphics, new RectangleF(left, top, width, height), key,
                    selected, queued, hovered, unit);
            }
        }

        private void DrawKey(Graphics graphics, RectangleF bounds, KeyboardKeySpec key,
            bool selected, bool queued, bool hovered, float unit)
        {
            Color fill = selected ? AppColors.Primary
                : queued ? ColorTranslator.FromHtml("#DBEAFE")
                : key.Disabled ? ColorTranslator.FromHtml("#EEF1F5")
                : hovered ? AppColors.PrimarySoft
                : Color.White;
            Color border = selected ? AppColors.PrimaryHover
                : queued ? ColorTranslator.FromHtml("#60A5FA")
                : key.Disabled ? ColorTranslator.FromHtml("#D8DEE8")
                : hovered ? AppColors.PrimaryBorder
                : ColorTranslator.FromHtml("#CAD3E1");
            Color text = selected ? Color.White
                : queued ? ColorTranslator.FromHtml("#1D4ED8")
                : key.Disabled ? ColorTranslator.FromHtml("#9AA4B2")
                : hovered ? AppColors.Primary
                : AppColors.Text;

            Rectangle shadow = Rectangle.Round(new RectangleF(bounds.X,
                bounds.Y + 2F, bounds.Width, bounds.Height));
            using (GraphicsPath shadowPath = RoundedGeometry.Create(shadow, 6))
            using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(22, 15, 23, 42)))
            {
                graphics.FillPath(shadowBrush, shadowPath);
            }

            Rectangle keyBounds = Rectangle.Round(bounds);
            using (GraphicsPath path = RoundedGeometry.Create(keyBounds, 6))
            using (SolidBrush brush = new SolidBrush(fill))
            using (Pen pen = new Pen(border, 1F))
            {
                graphics.FillPath(brush, path);
                graphics.DrawPath(pen, path);
            }

            float fontSize = Math.Max(7.2F, Math.Min(9.5F, unit * 0.205F));
            if (key.WidthUnits < 1.7F && key.Label.Length >= 5)
            {
                fontSize = Math.Max(5.8F, fontSize - 1.7F);
            }
            else if (key.WidthUnits < 1.7F && key.Label.Length == 4)
            {
                fontSize = Math.Max(6F, fontSize - 1F);
            }
            using (Font font = new Font(UiFonts.Body.FontFamily, fontSize,
                selected ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Point))
            using (SolidBrush textBrush = new SolidBrush(text))
            using (StringFormat format = new StringFormat())
            {
                format.Alignment = StringAlignment.Center;
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.EllipsisCharacter;
                format.FormatFlags = StringFormatFlags.NoWrap;
                graphics.DrawString(key.Label, font, textBrush, bounds, format);
            }

            if (!string.IsNullOrEmpty(key.SubLabel))
            {
                using (Font subFont = new Font(UiFonts.Body.FontFamily,
                    Math.Max(5.5F, fontSize - 2.2F), FontStyle.Regular,
                    GraphicsUnit.Point))
                using (SolidBrush subBrush = new SolidBrush(
                    selected ? Color.White : AppColors.Muted))
                using (StringFormat subFormat = new StringFormat())
                {
                    subFormat.Alignment = StringAlignment.Center;
                    subFormat.LineAlignment = StringAlignment.Far;
                    subFormat.FormatFlags = StringFormatFlags.NoWrap;
                    RectangleF subBounds = new RectangleF(bounds.X,
                        bounds.Y + bounds.Height * 0.47F, bounds.Width,
                        bounds.Height * 0.42F);
                    graphics.DrawString(key.SubLabel, subFont, subBrush,
                        subBounds, subFormat);
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            KeyboardKeySpec hit = HitTest(e.Location);
            string token = hit == null ? "" : hit.Token;
            if (!string.Equals(token, _hoverToken, StringComparison.OrdinalIgnoreCase))
            {
                _hoverToken = token;
                if (hit != null && !hit.Disabled)
                {
                    string detail = string.IsNullOrEmpty(hit.SubLabel)
                        ? hit.Token : hit.SubLabel;
                    _toolTip.SetToolTip(this, hit.Label + "  ·  " + detail);
                    Cursor = Cursors.Hand;
                }
                else if (hit != null)
                {
                    _toolTip.SetToolTip(this, hit.Label + "  ·  当前不支持直接绑定");
                    Cursor = Cursors.No;
                }
                else
                {
                    _toolTip.SetToolTip(this, "");
                    Cursor = Cursors.Default;
                }
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_hoverToken.Length > 0)
            {
                _hoverToken = "";
                Cursor = Cursors.Default;
                Invalidate();
            }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                KeyboardKeySpec hit = HitTest(e.Location);
                if (hit != null && !hit.Disabled)
                {
                    SelectToken(hit.Token);
                }
            }
            base.OnMouseClick(e);
        }

        public bool SelectToken(string token)
        {
            foreach (KeyboardKeySpec key in _keys)
            {
                if (!key.Disabled &&
                    string.Equals(key.Token, token, StringComparison.OrdinalIgnoreCase))
                {
                    SelectedToken = key.Token;
                    EventHandler handler = SelectedKeyChanged;
                    if (handler != null)
                    {
                        handler(this, EventArgs.Empty);
                    }
                    return true;
                }
            }
            return false;
        }

        private KeyboardKeySpec HitTest(Point point)
        {
            float unitX = (Width - 34F) / 22.8F;
            float unitY = (Height - 24F) / 6.72F;
            float unit = Math.Min(unitX, unitY);
            float originX = (Width - unit * 22.8F) / 2F;
            float originY = (Height - unit * 6.72F) / 2F;
            float gap = Math.Max(3F, unit * 0.11F);

            foreach (KeyboardKeySpec key in _keys)
            {
                RectangleF bounds = new RectangleF(
                    originX + key.X * unit + gap / 2F,
                    originY + key.Y * unit + gap / 2F,
                    key.WidthUnits * unit - gap,
                    key.HeightUnits * unit - gap);
                if (bounds.Contains(point))
                {
                    return key;
                }
            }
            return null;
        }
    }

    public sealed class MouseKeyStrip : Control
    {
        private readonly string[] _mainLabels;
        private readonly string[] _tokens;
        private readonly ToolTip _toolTip;
        private readonly HashSet<string> _queuedTokens;
        private string _selectedToken;
        private int _hoverIndex;

        public event EventHandler SelectedKeyChanged;

        public string SelectedToken
        {
            get { return _selectedToken; }
            set
            {
                _selectedToken = value == null ? "" : value.Trim();
                Invalidate();
            }
        }

        public MouseKeyStrip()
        {
            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            _selectedToken = "";
            _hoverIndex = -1;
            _toolTip = new ToolTip();
            _queuedTokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            _mainLabels = new string[] { "左键", "右键", "滚轮按下", "侧键 1",
                "侧键 2", "滚轮上", "滚轮下" };
            _tokens = new string[] { "MOUSE1", "MOUSE2", "MOUSE3", "MOUSE4",
                "MOUSE5", "MWHEELUP", "MWHEELDOWN" };
        }

        public void SetQueuedTokens(IEnumerable<string> tokens)
        {
            _queuedTokens.Clear();
            if (tokens != null)
            {
                foreach (string token in tokens)
                {
                    if (!string.IsNullOrEmpty(token))
                    {
                        _queuedTokens.Add(token);
                    }
                }
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float gap = 8F;
            float width = (Width - gap * (_mainLabels.Length - 1)) /
                _mainLabels.Length;
            using (Font font = new Font(UiFonts.Body.FontFamily, 8.4F,
                FontStyle.Regular, GraphicsUnit.Point))
            using (Font tokenFont = new Font(UiFonts.Body.FontFamily, 7F,
                FontStyle.Regular, GraphicsUnit.Point))
            {
                for (int index = 0; index < _mainLabels.Length; index++)
                {
                    Rectangle bounds = new Rectangle(
                        (int)(index * (width + gap)), 3,
                        (int)width, Math.Max(30, Height - 8));
                    bool selected = string.Equals(_tokens[index], _selectedToken,
                        StringComparison.OrdinalIgnoreCase);
                    bool queued = _queuedTokens.Contains(_tokens[index]);
                    Color fill = selected ? AppColors.Primary
                        : queued ? ColorTranslator.FromHtml("#DBEAFE")
                        : index == _hoverIndex ? AppColors.PrimarySoft : Color.White;
                    Color border = selected ? AppColors.PrimaryHover
                        : queued ? ColorTranslator.FromHtml("#60A5FA")
                        : index == _hoverIndex ? AppColors.PrimaryBorder
                        : ColorTranslator.FromHtml("#CAD3E1");
                    Color mainColor = selected ? Color.White
                        : queued ? ColorTranslator.FromHtml("#1D4ED8") : AppColors.Text;
                    Color tokenColor = selected ? Color.White
                        : queued ? ColorTranslator.FromHtml("#1D4ED8")
                        : AppColors.Muted;
                    using (GraphicsPath path = RoundedGeometry.Create(bounds, 7))
                    using (SolidBrush fillBrush = new SolidBrush(fill))
                    using (Pen borderPen = new Pen(border, 1F))
                    {
                        e.Graphics.FillPath(fillBrush, path);
                        e.Graphics.DrawPath(borderPen, path);
                    }
                    Rectangle mainBounds = new Rectangle(bounds.X,
                        bounds.Y + 4, bounds.Width, bounds.Height / 2);
                    Rectangle tokenBounds = new Rectangle(bounds.X,
                        bounds.Y + bounds.Height / 2 - 1, bounds.Width,
                        bounds.Height / 2);
                    TextRenderer.DrawText(e.Graphics, _mainLabels[index], font,
                        mainBounds, mainColor, TextFormatFlags.HorizontalCenter |
                        TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                    TextRenderer.DrawText(e.Graphics, _tokens[index], tokenFont,
                        tokenBounds, tokenColor,
                        TextFormatFlags.HorizontalCenter |
                        TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int index = HitTest(e.Location);
            if (index != _hoverIndex)
            {
                _hoverIndex = index;
                Cursor = index >= 0 ? Cursors.Hand : Cursors.Default;
                if (index >= 0)
                {
                    _toolTip.SetToolTip(this, _mainLabels[index] + "  ·  " +
                        _tokens[index]);
                }
                else
                {
                    _toolTip.SetToolTip(this, "");
                }
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_hoverIndex >= 0)
            {
                _hoverIndex = -1;
                Cursor = Cursors.Default;
                Invalidate();
            }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                int index = HitTest(e.Location);
                if (index >= 0)
                {
                    SelectToken(_tokens[index]);
                }
            }
            base.OnMouseClick(e);
        }

        public bool SelectToken(string token)
        {
            for (int index = 0; index < _tokens.Length; index++)
            {
                if (string.Equals(_tokens[index], token,
                    StringComparison.OrdinalIgnoreCase))
                {
                    SelectedToken = _tokens[index];
                    EventHandler handler = SelectedKeyChanged;
                    if (handler != null)
                    {
                        handler(this, EventArgs.Empty);
                    }
                    return true;
                }
            }
            return false;
        }

        private int HitTest(Point point)
        {
            float gap = 8F;
            float width = (Width - gap * (_mainLabels.Length - 1)) /
                _mainLabels.Length;
            for (int index = 0; index < _mainLabels.Length; index++)
            {
                float left = index * (width + gap);
                if (point.X >= left && point.X <= left + width &&
                    point.Y >= 3 && point.Y <= Height - 5)
                {
                    return index;
                }
            }
            return -1;
        }
    }
}
