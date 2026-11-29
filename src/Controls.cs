using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Moji
{
    public enum ButtonStyle
    {
        Normal,
        Accent,
        Danger,
        Ghost
    }

    public class FlatButton : Control
    {
        public string Glyph = "";
        public ButtonStyle Style = ButtonStyle.Normal;
        public bool IsChecked = false;
        public bool ShowBorder = false;
        public bool CenterContent = true;
        public Font TextFont = Ui.Button;
        public int CornerRadius = 10;
        public string TooltipText = "";

        private bool _hover;
        private bool _down;

        public FlatButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = true;
            Font = Ui.Button;
            Height = 38;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette p = ThemeManager.Current;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle bounds = new Rectangle(1, 1, Width - 3, Height - 3);
            Color fill = Color.Transparent;
            Color foreground = p.Text;

            if (Style == ButtonStyle.Accent)
            {
                fill = _down ? p.AccentHover : (_hover ? p.AccentHover : p.Accent);
                foreground = p.AccentText;
            }
            else if (Style == ButtonStyle.Danger)
            {
                fill = _down ? p.DangerHover : (_hover ? p.DangerHover : p.Danger);
                foreground = p.IsDark ? p.AccentText : Color.White;
            }
            else if (Style == ButtonStyle.Ghost)
            {
                if (IsChecked)
                {
                    fill = p.AccentSoft;
                    foreground = p.Accent;
                }
                else if (_hover || _down)
                {
                    fill = p.CardHover;
                    foreground = p.Text;
                }
                else
                {
                    foreground = p.Muted;
                }
            }
            else
            {
                if (IsChecked)
                {
                    fill = p.AccentSoft;
                    foreground = p.Accent;
                }
                else if (_hover || _down)
                {
                    fill = p.CardHover;
                    foreground = p.Text;
                }
            }

            if (!Enabled)
            {
                foreground = p.Faint;
            }

            if (fill != Color.Transparent)
            {
                Ui.FillRounded(g, fill, bounds, CornerRadius);
            }

            if (ShowBorder && Style == ButtonStyle.Normal)
            {
                Ui.DrawRounded(g, p.Border, bounds, CornerRadius, 1f);
            }

            Rectangle content = new Rectangle(0, 0, Width, Height);
            if (string.IsNullOrEmpty(Glyph) && string.IsNullOrEmpty(Text))
            {
                return;
            }

            if (!string.IsNullOrEmpty(Glyph) && string.IsNullOrEmpty(Text))
            {
                TextRenderer.DrawText(g, Glyph, Ui.Icon, content, foreground,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            }
            else if (!string.IsNullOrEmpty(Glyph))
            {
                int iconWidth = 22;
                Size textSize = TextRenderer.MeasureText(g, Text, TextFont, new Size(int.MaxValue, Height), TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                int totalWidth = iconWidth + 6 + textSize.Width;
                int startX;
                if (CenterContent)
                {
                    startX = Math.Max(8, (Width - totalWidth) / 2);
                }
                else
                {
                    startX = 18;
                }
                Rectangle iconRect = new Rectangle(startX, 0, iconWidth, Height);
                TextRenderer.DrawText(g, Glyph, Ui.Icon, iconRect, foreground,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                Rectangle textRect = new Rectangle(startX + iconWidth + 6, 0, Width - startX - iconWidth - 10, Height);
                TextRenderer.DrawText(g, Text, TextFont, textRect, foreground,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }
            else
            {
                TextRenderer.DrawText(g, Text, TextFont, content, foreground,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }

            if (Focused && Enabled)
            {
                Ui.DrawRounded(g, p.Accent, new Rectangle(1, 1, Width - 3, Height - 3), CornerRadius, 1f);
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            _down = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _down = true;
                Focus();
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            bool shouldClick = _down && e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location);
            _down = false;
            Invalidate();
            base.OnMouseUp(e);
            if (shouldClick)
            {
                OnClick(EventArgs.Empty);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
                return;
            }
            base.OnKeyDown(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
            base.OnEnabledChanged(e);
        }
    }

    public class SearchBox : Panel
    {
        private readonly TextBox _box;
        private string _cue = "搜索备忘录…";
        private bool _focused;

        public event EventHandler SearchChanged;

        public string Query
        {
            get { return _box.Text; }
            set { _box.Text = value ?? ""; }
        }

        public SearchBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = ThemeManager.Current.Sidebar;
            Height = 40;
            Padding = new Padding(0);

            _box = new TextBox();
            _box.BorderStyle = BorderStyle.None;
            _box.Font = new Font("Microsoft YaHei UI", 9.4f, FontStyle.Regular, GraphicsUnit.Point);
            _box.BackColor = ThemeManager.Current.Card;
            _box.ForeColor = ThemeManager.Current.Text;
            _box.TextChanged += delegate
            {
                Invalidate();
                if (SearchChanged != null)
                {
                    SearchChanged(this, EventArgs.Empty);
                }
            };
            _box.GotFocus += delegate { _focused = true; Invalidate(); };
            _box.LostFocus += delegate { _focused = false; Invalidate(); };
            _box.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape)
                {
                    if (_box.Text.Length > 0)
                    {
                        _box.Clear();
                        e.SuppressKeyPress = true;
                    }
                }
            };
            Controls.Add(_box);
            Resize += delegate { LayoutBox(); };
            _box.HandleCreated += delegate { Native.SetCueBanner(_box, _cue); };
            HandleCreated += delegate { Native.SetCueBanner(_box, _cue); LayoutBox(); };
            LayoutBox();
        }

        public TextBox InnerTextBox
        {
            get { return _box; }
        }

        public void FocusSearch()
        {
            _box.Focus();
            _box.SelectAll();
        }

        public void Clear()
        {
            _box.Clear();
        }

        private void LayoutBox()
        {
            if (_box == null)
            {
                return;
            }
            int top = Math.Max(6, (Height - _box.PreferredHeight) / 2);
            _box.SetBounds(34, top, Math.Max(20, Width - 62), _box.PreferredHeight);
        }

        public void ApplyTheme()
        {
            Palette p = ThemeManager.Current;
            BackColor = p.Sidebar;
            _box.BackColor = p.Card;
            _box.ForeColor = p.Text;
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutBox();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette p = ThemeManager.Current;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            Ui.FillRounded(g, p.Card, bounds, 10);
            Ui.DrawRounded(g, _focused ? p.Accent : p.Border, bounds, 10, 1f);

            Rectangle iconRect = new Rectangle(10, 0, 22, Height);
            TextRenderer.DrawText(g, Ui.GlyphSearch, Ui.IconSmall, iconRect, _focused ? p.Accent : p.Faint,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            if (_box.Text.Length > 0)
            {
                Rectangle clearRect = new Rectangle(Width - 30, 0, 24, Height);
                TextRenderer.DrawText(g, Ui.GlyphClose, Ui.IconSmall, clearRect, p.Faint,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (_box.Text.Length > 0 && e.X >= Width - 32)
            {
                _box.Clear();
                _box.Focus();
                return;
            }
            _box.Focus();
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            Cursor = (_box.Text.Length > 0 && e.X >= Width - 32) ? Cursors.Hand : Cursors.IBeam;
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            Cursor = Cursors.IBeam;
            base.OnMouseLeave(e);
        }
    }

    public class NoteListBox : ListBox
    {
        private int _hoverIndex = -1;

        public NoteListBox()
        {
            DrawMode = DrawMode.OwnerDrawFixed;
            ItemHeight = 84;
            BorderStyle = BorderStyle.None;
            IntegralHeight = false;
            ScrollAlwaysVisible = false;
            Font = Ui.NoteTitle;
            BackColor = ThemeManager.Current.Sidebar;
            ForeColor = ThemeManager.Current.Text;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Ui.SetDoubleBuffered(this);
        }

        public void ApplyTheme()
        {
            Palette p = ThemeManager.Current;
            BackColor = p.Sidebar;
            ForeColor = p.Text;
            Invalidate();
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= Items.Count)
            {
                return;
            }

            Note note = Items[e.Index] as Note;
            if (note == null)
            {
                return;
            }

            Palette p = ThemeManager.Current;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected || e.Index == SelectedIndex;
            bool hover = e.Index == _hoverIndex;

            Rectangle card = e.Bounds;
            card = new Rectangle(card.X + 3, card.Y + 3, card.Width - 6, card.Height - 6);

            if (selected)
            {
                Ui.FillRounded(g, p.CardSelected, card, 10);
                Ui.DrawRounded(g, p.Border, card, 10, 1f);
                Rectangle bar = new Rectangle(card.X + 1, card.Y + (card.Height - 30) / 2, 3, 30);
                Ui.FillRounded(g, p.Accent, bar, 2);
            }
            else if (hover)
            {
                Ui.FillRounded(g, p.CardHover, card, 10);
            }

            int left = card.X + 14;
            int right = card.Right - 12;
            Rectangle titleRect = new Rectangle(left, card.Y + 8, right - left - 76, 22);
            Rectangle dateRect = new Rectangle(right - 78, card.Y + 10, 78, 18);

            Color titleColor = note.IsDeleted ? p.Muted : p.Text;
            TextRenderer.DrawText(g, note.DisplayTitle, Ui.NoteTitle, titleRect,
                selected ? (note.IsDeleted ? p.Muted : p.Text) : titleColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            DateTime stamp = note.IsDeleted && note.DeletedAt.HasValue ? note.DeletedAt.Value : note.UpdatedAt;
            TextRenderer.DrawText(g, Ui.RelativeDate(stamp), Ui.NoteMeta, dateRect, p.Faint,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            Rectangle snippetRect = new Rectangle(left, card.Y + 32, card.Width - 28, 18);
            TextRenderer.DrawText(g, note.Snippet(46), Ui.NoteSnippet, snippetRect, p.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            Rectangle countRect = new Rectangle(left, card.Y + 56, 110, 16);
            string countText = note.IsDeleted ? "已删除 · " + note.CharacterCount + " 字" : note.CharacterCount + " 字";
            TextRenderer.DrawText(g, countText, Ui.NoteMeta, countRect, p.Faint,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            int iconX = right - 18;
            if (note.IsFavorite)
            {
                TextRenderer.DrawText(g, Ui.GlyphStar, Ui.IconSmall, new Rectangle(iconX, card.Y + 54, 18, 18), p.Accent,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                iconX -= 20;
            }
            if (note.IsPinned)
            {
                TextRenderer.DrawText(g, Ui.GlyphPin, Ui.IconSmall, new Rectangle(iconX, card.Y + 54, 18, 18), p.Accent,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int index = IndexFromPoint(e.Location);
            if (index != _hoverIndex)
            {
                int previous = _hoverIndex;
                _hoverIndex = index;
                if (previous >= 0 && previous < Items.Count)
                {
                    Invalidate(GetItemRectangle(previous));
                }
                if (_hoverIndex >= 0 && _hoverIndex < Items.Count)
                {
                    Invalidate(GetItemRectangle(_hoverIndex));
                }
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            int previous = _hoverIndex;
            _hoverIndex = -1;
            if (previous >= 0 && previous < Items.Count)
            {
                Invalidate(GetItemRectangle(previous));
            }
            base.OnMouseLeave(e);
        }
    }

    public class PlainRichTextBox : RichTextBox
    {
        public PlainRichTextBox()
        {
            BorderStyle = BorderStyle.None;
            DetectUrls = true;
        }

        public void PastePlain()
        {
            try
            {
                if (Clipboard.ContainsText())
                {
                    SelectedText = Clipboard.GetText();
                }
            }
            catch
            {
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.B) ||
                keyData == (Keys.Control | Keys.I) ||
                keyData == (Keys.Control | Keys.U))
            {
                return true;
            }
            if (keyData == (Keys.Control | Keys.V) || keyData == (Keys.Control | Keys.Shift | Keys.V))
            {
                PastePlain();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    public class Toast : Control
    {
        private readonly Timer _timer;
        private DateTime _hideAt;
        private double _opacity;
        private string _message = "";

        public Toast()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Visible = false;
            Height = 42;
            Width = 260;
            _timer = new Timer();
            _timer.Interval = 30;
            _timer.Tick += delegate { TickToast(); };
        }

        public void ShowToast(string message)
        {
            _message = message ?? "";
            using (Graphics g = CreateGraphics())
            {
                Size size = TextRenderer.MeasureText(g, _message, Ui.ButtonSmall, new Size(460, 40), TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                Width = Math.Min(500, size.Width + 44);
            }
            Height = 40;
            _opacity = 1.0;
            _hideAt = DateTime.Now.AddMilliseconds(1900);
            Visible = true;
            BringToFront();
            Invalidate();
            _timer.Start();
        }

        public void HideToast()
        {
            _timer.Stop();
            Visible = false;
        }

        private void TickToast()
        {
            if (DateTime.Now < _hideAt)
            {
                return;
            }
            _opacity -= 0.14;
            if (_opacity <= 0)
            {
                _timer.Stop();
                Visible = false;
                return;
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (string.IsNullOrEmpty(_message))
            {
                return;
            }
            Palette p = ThemeManager.Current;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color targetFill = p.IsDark ? Color.FromArgb(240, 235, 226) : Color.FromArgb(45, 42, 38);
            Color targetText = p.IsDark ? Color.FromArgb(30, 27, 23) : Color.White;
            Color fill = Ui.Blend(p.Editor, targetFill, _opacity);
            Color text = Ui.Blend(p.Editor, targetText, _opacity);
            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            Ui.FillRounded(g, Color.FromArgb(245, fill), bounds, 12);
            TextRenderer.DrawText(g, _message, Ui.ButtonSmall, bounds, text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }
    }
}
