using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Cs2BindTool
{
    public static class AppColors
    {
        public static readonly Color Bg = ColorTranslator.FromHtml("#F4F6F9");
        public static readonly Color Card = ColorTranslator.FromHtml("#FFFFFF");
        public static readonly Color Border = ColorTranslator.FromHtml("#E3E8EF");
        public static readonly Color Text = ColorTranslator.FromHtml("#1F2937");
        public static readonly Color Muted = ColorTranslator.FromHtml("#6B7280");
        public static readonly Color Primary = ColorTranslator.FromHtml("#2563EB");
        public static readonly Color PrimaryHover = ColorTranslator.FromHtml("#1D4ED8");
        public static readonly Color PrimarySoft = ColorTranslator.FromHtml("#EEF4FF");
        public static readonly Color PrimaryBorder = ColorTranslator.FromHtml("#CFDCFF");
        public static readonly Color DangerText = ColorTranslator.FromHtml("#B91C1C");
        public static readonly Color DangerBg = ColorTranslator.FromHtml("#FFF7F7");
        public static readonly Color DangerBorder = ColorTranslator.FromHtml("#F0C4C4");
        public static readonly Color Success = ColorTranslator.FromHtml("#0F766E");
        public static readonly Color ToolbarHover = ColorTranslator.FromHtml("#F3F6FB");
        public static readonly Color ToolbarPressed = ColorTranslator.FromHtml("#E9EEF7");
        public static readonly Color DisabledText = ColorTranslator.FromHtml("#9CA3AF");
        public static readonly Color DisabledBg = ColorTranslator.FromHtml("#F3F4F6");
    }

    public enum ButtonKind
    {
        Normal,
        Primary,
        Danger
    }

    internal static class RoundedGeometry
    {
        public static GraphicsPath Create(Rectangle bounds, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = Math.Max(1, radius * 2);
            if (bounds.Width <= diameter || bounds.Height <= diameter)
            {
                path.AddRectangle(bounds);
                path.CloseFigure();
                return path;
            }

            Rectangle arc = new Rectangle(bounds.Location, new Size(diameter, diameter));
            path.AddArc(arc, 180, 90);
            arc.X = bounds.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = bounds.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = bounds.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    public class RoundedPanel : Panel
    {
        private int _cornerRadius = 10;

        public int CornerRadius
        {
            get { return _cornerRadius; }
            set
            {
                _cornerRadius = Math.Max(0, value);
                Invalidate();
            }
        }

        public RoundedPanel()
        {
            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            BackColor = AppColors.Card;
            Padding = new Padding(12);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = RoundedGeometry.Create(bounds, _cornerRadius))
            using (SolidBrush fill = new SolidBrush(BackColor))
            using (Pen border = new Pen(AppColors.Border, 1F))
            {
                e.Graphics.FillPath(fill, path);
                e.Graphics.DrawPath(border, path);
            }
        }
    }

    public class RoundedButton : Button
    {
        private bool _hovered;
        private bool _pressed;
        private int _cornerRadius = 8;
        private ButtonKind _kind = ButtonKind.Normal;

        public int CornerRadius
        {
            get { return _cornerRadius; }
            set
            {
                _cornerRadius = Math.Max(0, value);
                Invalidate();
            }
        }

        public ButtonKind Kind
        {
            get { return _kind; }
            set
            {
                _kind = value;
                Invalidate();
            }
        }

        public RoundedButton()
        {
            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Height = 36;
            MinimumSize = new Size(50, 30);
            UseVisualStyleBackColor = false;
            Font = UiFonts.Body;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hovered = false;
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            if (mevent.Button == MouseButtons.Left)
            {
                _pressed = true;
                Invalidate();
            }
            base.OnMouseDown(mevent);
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            _pressed = false;
            Invalidate();
            base.OnMouseUp(mevent);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            _hovered = false;
            _pressed = false;
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            pevent.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            pevent.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            Color background;
            Color border;
            Color foreground;
            GetColors(out background, out border, out foreground);

            using (GraphicsPath path = RoundedGeometry.Create(bounds, _cornerRadius))
            using (SolidBrush fill = new SolidBrush(background))
            using (Pen outline = new Pen(border, 1F))
            {
                pevent.Graphics.FillPath(fill, path);
                pevent.Graphics.DrawPath(outline, path);
            }

            Rectangle textBounds = new Rectangle(8, 2, Math.Max(0, Width - 16), Height - 4);
            TextFormatFlags flags = TextFormatFlags.HorizontalCenter |
                                    TextFormatFlags.VerticalCenter |
                                    TextFormatFlags.SingleLine |
                                    TextFormatFlags.EndEllipsis |
                                    TextFormatFlags.NoPrefix;
            TextRenderer.DrawText(pevent.Graphics, Text, Font, textBounds,
                foreground, flags);

            if (Focused && ShowFocusCues)
            {
                Rectangle focusBounds = new Rectangle(4, 4,
                    Math.Max(0, Width - 9), Math.Max(0, Height - 9));
                ControlPaint.DrawFocusRectangle(pevent.Graphics, focusBounds,
                    foreground, background);
            }
        }

        private void GetColors(out Color background, out Color border, out Color foreground)
        {
            if (!Enabled)
            {
                background = AppColors.DisabledBg;
                border = AppColors.Border;
                foreground = AppColors.DisabledText;
                return;
            }

            if (_kind == ButtonKind.Primary)
            {
                background = _hovered || _pressed ? AppColors.PrimaryHover : AppColors.Primary;
                border = background;
                foreground = Color.White;
                return;
            }

            if (_kind == ButtonKind.Danger)
            {
                background = _pressed ? ColorTranslator.FromHtml("#FEE2E2")
                    : _hovered ? ColorTranslator.FromHtml("#FEEFEF") : AppColors.DangerBg;
                border = AppColors.DangerBorder;
                foreground = AppColors.DangerText;
                return;
            }

            background = _pressed ? AppColors.ToolbarPressed
                : _hovered ? AppColors.ToolbarHover : AppColors.Card;
            border = _hovered ? ColorTranslator.FromHtml("#B9C6DC") : ColorTranslator.FromHtml("#D5DBE5");
            foreground = ColorTranslator.FromHtml("#374151");
        }
    }

    public class LogoPanel : Control
    {
        public LogoPanel()
        {
            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(56, 56);
            MinimumSize = new Size(40, 40);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Rectangle outer = new Rectangle(1, 1, Width - 3, Height - 3);
            Color navy = ColorTranslator.FromHtml("#253044");
            using (GraphicsPath outerPath = RoundedGeometry.Create(outer, 13))
            using (SolidBrush outerBrush = new SolidBrush(navy))
            {
                e.Graphics.FillPath(outerBrush, outerPath);
            }

            float scale = Math.Min(Width, Height) / 56F;
            Rectangle keyboard = ScaleRectangle(new Rectangle(13, 18, 30, 21), scale);
            using (GraphicsPath keyboardPath = RoundedGeometry.Create(keyboard, 4))
            using (Pen keyboardPen = new Pen(Color.White, Math.Max(1.5F, 2F * scale)))
            {
                e.Graphics.DrawPath(keyboardPen, keyboardPath);
            }

            Color blue = ColorTranslator.FromHtml("#2F80ED");
            Size keySize = new Size(Math.Max(2, (int)(4 * scale)),
                Math.Max(2, (int)(4 * scale)));
            for (int row = 0; row < 2; row++)
            {
                for (int column = 0; column < 5; column++)
                {
                    Rectangle key = new Rectangle(
                        keyboard.Left + (int)(4 * scale + column * 4.6 * scale),
                        keyboard.Top + (int)(4 * scale + row * 5.2 * scale),
                        keySize.Width, keySize.Height);
                    using (SolidBrush keyBrush = new SolidBrush(row == 0 && column == 2 ? blue : Color.White))
                    {
                        e.Graphics.FillRectangle(keyBrush, key);
                    }
                }
            }

            Rectangle accent = ScaleRectangle(new Rectangle(37, 33, 10, 10), scale);
            using (SolidBrush accentBrush = new SolidBrush(blue))
            {
                e.Graphics.FillEllipse(accentBrush, accent);
            }
            using (Pen linkPen = new Pen(Color.White, Math.Max(1.2F, 1.6F * scale)))
            {
                linkPen.StartCap = LineCap.Round;
                linkPen.EndCap = LineCap.Round;
                e.Graphics.DrawLine(linkPen,
                    ScalePoint(new Point(39, 35), scale),
                    ScalePoint(new Point(35, 27), scale));
            }
        }

        private Rectangle ScaleRectangle(Rectangle rectangle, float scale)
        {
            return new Rectangle(
                (int)Math.Round(rectangle.X * scale),
                (int)Math.Round(rectangle.Y * scale),
                Math.Max(1, (int)Math.Round(rectangle.Width * scale)),
                Math.Max(1, (int)Math.Round(rectangle.Height * scale)));
        }

        private Point ScalePoint(Point point, float scale)
        {
            return new Point((int)Math.Round(point.X * scale),
                (int)Math.Round(point.Y * scale));
        }
    }

    public static class UiFonts
    {
        private static readonly string UiFamily = ChooseFamily(
            new string[] { "Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI" });
        private static readonly string MonoFamily = ChooseFamily(
            new string[] { "Consolas", "Cascadia Mono", "Courier New" });

        public static readonly Font Title = Create(UiFamily, 21F, FontStyle.Bold);
        public static readonly Font Subtitle = Create(UiFamily, 9F, FontStyle.Regular);
        public static readonly Font Section = Create(UiFamily, 11F, FontStyle.Bold);
        public static readonly Font Body = Create(UiFamily, 9.5F, FontStyle.Regular);
        public static readonly Font BodyBold = Create(UiFamily, 9.5F, FontStyle.Bold);
        public static readonly Font Small = Create(UiFamily, 8.5F, FontStyle.Regular);
        public static readonly Font Mono = Create(MonoFamily, 9F, FontStyle.Regular);

        public static Font MakeTitleFont()
        {
            return Title;
        }

        public static Font MakeSubtitleFont()
        {
            return Subtitle;
        }

        public static Font MakeSectionFont()
        {
            return Section;
        }

        public static Font MakeBodyFont()
        {
            return Body;
        }

        public static Font MakeMonoFont()
        {
            return Mono;
        }

        public static Font CreateTitleFont()
        {
            return Title;
        }

        public static Font CreateSubtitleFont()
        {
            return Subtitle;
        }

        public static Font CreateSectionFont()
        {
            return Section;
        }

        public static Font CreateBodyFont()
        {
            return Body;
        }

        public static Font CreateMonoFont()
        {
            return Mono;
        }

        private static Font Create(string family, float size, FontStyle style)
        {
            try
            {
                return new Font(family, size, style, GraphicsUnit.Point);
            }
            catch
            {
                return new Font(FontFamily.GenericSansSerif, size, style, GraphicsUnit.Point);
            }
        }

        private static string ChooseFamily(string[] preferred)
        {
            try
            {
                using (InstalledFontCollection collection = new InstalledFontCollection())
                {
                    for (int preference = 0; preference < preferred.Length; preference++)
                    {
                        for (int installed = 0; installed < collection.Families.Length; installed++)
                        {
                            if (string.Equals(collection.Families[installed].Name,
                                preferred[preference], StringComparison.OrdinalIgnoreCase))
                            {
                                return preferred[preference];
                            }
                        }
                    }
                }
            }
            catch
            {
            }
            return FontFamily.GenericSansSerif.Name;
        }
    }
}
