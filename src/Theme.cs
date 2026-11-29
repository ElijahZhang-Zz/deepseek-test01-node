using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Moji
{
    public class Palette
    {
        public bool IsDark;
        public Color Window;
        public Color Sidebar;
        public Color Card;
        public Color CardHover;
        public Color CardSelected;
        public Color Border;
        public Color Text;
        public Color Muted;
        public Color Faint;
        public Color Accent;
        public Color AccentHover;
        public Color AccentSoft;
        public Color AccentText;
        public Color Danger;
        public Color DangerHover;
        public Color DangerSoft;
        public Color Good;
        public Color Editor;
        public Color Selection;

        public static Palette Light()
        {
            Palette p = new Palette();
            p.IsDark = false;
            p.Window = Color.FromArgb(251, 250, 247);
            p.Sidebar = Color.FromArgb(243, 240, 234);
            p.Card = Color.FromArgb(255, 255, 255);
            p.CardHover = Color.FromArgb(248, 245, 239);
            p.CardSelected = Color.FromArgb(255, 255, 255);
            p.Border = Color.FromArgb(228, 223, 213);
            p.Text = Color.FromArgb(43, 41, 38);
            p.Muted = Color.FromArgb(123, 116, 106);
            p.Faint = Color.FromArgb(169, 161, 149);
            p.Accent = Color.FromArgb(182, 92, 61);
            p.AccentHover = Color.FromArgb(160, 77, 48);
            p.AccentSoft = Color.FromArgb(244, 228, 220);
            p.AccentText = Color.FromArgb(255, 255, 255);
            p.Danger = Color.FromArgb(190, 74, 56);
            p.DangerHover = Color.FromArgb(166, 59, 43);
            p.DangerSoft = Color.FromArgb(248, 228, 224);
            p.Good = Color.FromArgb(79, 122, 91);
            p.Editor = Color.FromArgb(251, 250, 247);
            p.Selection = Color.FromArgb(235, 217, 208);
            return p;
        }

        public static Palette Dark()
        {
            Palette p = new Palette();
            p.IsDark = true;
            p.Window = Color.FromArgb(28, 27, 24);
            p.Sidebar = Color.FromArgb(21, 20, 17);
            p.Card = Color.FromArgb(36, 34, 30);
            p.CardHover = Color.FromArgb(42, 40, 35);
            p.CardSelected = Color.FromArgb(48, 44, 38);
            p.Border = Color.FromArgb(55, 51, 44);
            p.Text = Color.FromArgb(240, 235, 226);
            p.Muted = Color.FromArgb(167, 158, 145);
            p.Faint = Color.FromArgb(123, 115, 104);
            p.Accent = Color.FromArgb(222, 137, 98);
            p.AccentHover = Color.FromArgb(231, 154, 118);
            p.AccentSoft = Color.FromArgb(58, 42, 34);
            p.AccentText = Color.FromArgb(33, 23, 19);
            p.Danger = Color.FromArgb(224, 122, 102);
            p.DangerHover = Color.FromArgb(235, 141, 122);
            p.DangerSoft = Color.FromArgb(62, 41, 37);
            p.Good = Color.FromArgb(143, 191, 155);
            p.Editor = Color.FromArgb(28, 27, 24);
            p.Selection = Color.FromArgb(74, 52, 43);
            return p;
        }
    }

    public static class ThemeManager
    {
        public static Palette Current = Palette.Light();

        public static void Set(Palette palette)
        {
            Current = palette;
        }
    }

    public static class Ui
    {
        public static readonly Font Brand = new Font("Microsoft YaHei UI", 21f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font BrandSub = new Font("Microsoft YaHei UI", 8.2f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font Button = new Font("Microsoft YaHei UI", 9.6f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font ButtonSmall = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font NoteTitle = new Font("Microsoft YaHei UI", 10.2f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font NoteSnippet = new Font("Microsoft YaHei UI", 8.8f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font NoteMeta = new Font("Microsoft YaHei UI", 8.2f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font NoteMetaBold = new Font("Microsoft YaHei UI", 8.2f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font Editor = new Font("Microsoft YaHei UI", 11.5f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font Title = new Font("Microsoft YaHei UI", 21f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font Meta = new Font("Microsoft YaHei UI", 8.6f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font DialogTitle = new Font("Microsoft YaHei UI", 13f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font DialogBody = new Font("Microsoft YaHei UI", 9.6f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font EmptyIcon = new Font("Segoe MDL2 Assets", 28f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font EmptyTitle = new Font("Microsoft YaHei UI", 13f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font EmptyBody = new Font("Microsoft YaHei UI", 9.2f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font Icon = new Font("Segoe MDL2 Assets", 11.5f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font IconSmall = new Font("Segoe MDL2 Assets", 8.8f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font IconLarge = new Font("Segoe MDL2 Assets", 22f, FontStyle.Regular, GraphicsUnit.Point);

        public const string GlyphAdd = "\uE710";
        public const string GlyphSearch = "\uE721";
        public const string GlyphPin = "\uE840";
        public const string GlyphStar = "\uE735";
        public const string GlyphStarOutline = "\uE734";
        public const string GlyphMore = "\uE712";
        public const string GlyphDelete = "\uE74D";
        public const string GlyphRestore = "\uE7A7";
        public const string GlyphCopy = "\uE8C8";
        public const string GlyphExport = "\uE78C";
        public const string GlyphSun = "\uE706";
        public const string GlyphMoon = "\uE708";
        public const string GlyphClose = "\uE711";
        public const string GlyphCheck = "\uE73E";
        public const string GlyphNote = "\uE70B";
        public const string GlyphInfo = "\uE946";
        public const string GlyphBack = "\uE72B";
        public const string GlyphPinOutline = "\uE718";
        public const string GlyphDuplicate = "\uE8C8";

        public static GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            int diameter = Math.Max(1, radius * 2);
            GraphicsPath path = new GraphicsPath();
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                return path;
            }
            diameter = Math.Min(diameter, Math.Min(bounds.Width, bounds.Height));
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

        public static void FillRounded(Graphics g, Color color, Rectangle bounds, int radius)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                return;
            }
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = RoundedRect(bounds, radius))
            using (SolidBrush brush = new SolidBrush(color))
            {
                g.FillPath(brush, path);
            }
            g.SmoothingMode = old;
        }

        public static void DrawRounded(Graphics g, Color color, Rectangle bounds, int radius, float width)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                return;
            }
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = RoundedRect(bounds, radius))
            using (Pen pen = new Pen(color, width))
            {
                g.DrawPath(pen, path);
            }
            g.SmoothingMode = old;
        }

        public static void Text(Graphics g, string text, Font font, Color color, Rectangle bounds, TextFormatFlags flags)
        {
            TextRenderer.DrawText(g, text, font, bounds, color, flags | TextFormatFlags.NoPrefix);
        }

        public static readonly TextFormatFlags SingleLine = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.Left;

        public static string RelativeDate(DateTime value)
        {
            DateTime now = DateTime.Now;
            DateTime today = now.Date;
            DateTime date = value.Date;
            if (date == today)
            {
                return "今天 " + value.ToString("HH:mm");
            }
            if (date == today.AddDays(-1))
            {
                return "昨天 " + value.ToString("HH:mm");
            }
            if (date.Year == now.Year)
            {
                return value.ToString("M月d日");
            }
            return value.ToString("yyyy/M/d");
        }

        public static string LongDate(DateTime value)
        {
            return value.ToString("yyyy年M月d日 HH:mm", CultureInfo.CurrentCulture);
        }

        public static Color Blend(Color from, Color to, double amount)
        {
            amount = Math.Max(0, Math.Min(1, amount));
            return Color.FromArgb(
                (int)(from.A + (to.A - from.A) * amount),
                (int)(from.R + (to.R - from.R) * amount),
                (int)(from.G + (to.G - from.G) * amount),
                (int)(from.B + (to.B - from.B) * amount));
        }


        public static void DrawLogoMark(Graphics g, Rectangle bounds, Palette p)
        {
            Ui.FillRounded(g, p.Accent, bounds, Math.Max(6, bounds.Width / 4));
            using (Font font = new Font("Microsoft YaHei UI", bounds.Height * 0.46f, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                Rectangle inner = new Rectangle(bounds.X, bounds.Y - 1, bounds.Width, bounds.Height);
                TextRenderer.DrawText(g, "墨", font, inner, p.AccentText,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            }
        }

        public static Color WithAlpha(Color color, int alpha)
        {
            return Color.FromArgb(Math.Max(0, Math.Min(255, alpha)), color);
        }

        public static string ShortcutText(string text)
        {
            return text ?? "";
        }

        public static void SetDoubleBuffered(Control control)
        {
            try
            {
                System.Reflection.PropertyInfo property = typeof(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (property != null)
                {
                    property.SetValue(control, true, null);
                }
            }
            catch
            {
            }
        }
    }

    public static class Native
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string subAppName, string subIdList);

        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        public const int WM_NCLBUTTONDOWN = 0xA1;
        public const int HTCAPTION = 0x2;
        private const int EM_SETCUEBANNER = 0x1501;

        public static void SetDarkTitleBar(Form form, bool dark)
        {
            if (form == null || !form.IsHandleCreated)
            {
                return;
            }
            try
            {
                int enabled = dark ? 1 : 0;
                int result = DwmSetWindowAttribute(form.Handle, 20, ref enabled, sizeof(int));
                if (result != 0)
                {
                    DwmSetWindowAttribute(form.Handle, 19, ref enabled, sizeof(int));
                }
            }
            catch
            {
            }
        }

        public static void RoundCorners(Form form)
        {
            if (form == null || !form.IsHandleCreated)
            {
                return;
            }
            try
            {
                int preference = 2;
                DwmSetWindowAttribute(form.Handle, 33, ref preference, sizeof(int));
            }
            catch
            {
            }
        }

        public static void ApplyScrollbarTheme(Control control, bool dark)
        {
            if (control == null || !control.IsHandleCreated)
            {
                return;
            }
            try
            {
                SetWindowTheme(control.Handle, dark ? "DarkMode_Explorer" : "Explorer", null);
            }
            catch
            {
            }
        }

        public static void SetCueBanner(TextBox textBox, string text)
        {
            if (textBox == null || !textBox.IsHandleCreated)
            {
                return;
            }
            try
            {
                SendMessage(textBox.Handle, EM_SETCUEBANNER, (IntPtr)1, text);
            }
            catch
            {
            }
        }

        public static void DragWindow(Control control)
        {
            if (control == null)
            {
                return;
            }
            ReleaseCapture();
            SendMessage(control.Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
        }
    }
}
