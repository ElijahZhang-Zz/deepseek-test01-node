using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Moji
{
    public class MainForm : Form
    {
        private readonly NoteStore _store;
        private Palette _p;
        private Note _current;
        private NoteFilter _filter;
        private bool _loading;
        private bool _refreshing;
        private bool _dirty;
        private bool _suspendSearch;
        private bool _themeBusy;
        private string _lastSelectedId = "";
        private string _emptyIcon = Ui.GlyphNote;
        private string _emptyTitle = "";
        private string _emptyBody = "";
        private string _emptyAction = "new";

        private Timer _saveTimer;
        private ToolTip _toolTip;
        private Toast _toast;

        private Panel _sidebar;
        private Panel _brand;
        private Panel _sidebarFooter;
        private Panel _editor;
        private Panel _paper;
        private Panel _topBar;
        private Panel _banner;
        private Panel _editorBody;
        private Panel _editorFooter;
        private Panel _emptyState;

        private FlatButton _newButton;
        private FlatButton _chipAll;
        private FlatButton _chipFavorites;
        private FlatButton _chipPinned;
        private FlatButton _chipTrash;
        private FlatButton _pinButton;
        private FlatButton _favButton;
        private FlatButton _moreButton;
        private FlatButton _restoreButton;
        private FlatButton _purgeButton;
        private FlatButton _emptyTrashButton;
        private FlatButton _aboutButton;
        private FlatButton _themeButton;
        private FlatButton _emptyButton;

        private SearchBox _search;
        private NoteListBox _list;
        private TextBox _titleBox;
        private PlainRichTextBox _editorBox;
        private Label _metaLabel;
        private Label _countLabel;
        private Label _wordLabel;
        private Label _saveLabel;
        private Label _bannerLabel;

        private ContextMenuStrip _moreMenu;
        private ContextMenuStrip _editorMenu;
        private ToolStripMenuItem _copyMenuItem;
        private ToolStripMenuItem _exportMenuItem;
        private ToolStripMenuItem _duplicateMenuItem;
        private ToolStripMenuItem _undoMenuItem;
        private ToolStripMenuItem _cutMenuItem;
        private ToolStripMenuItem _copyEditorMenuItem;
        private ToolStripMenuItem _pasteMenuItem;

        public MainForm(NoteStore store)
        {
            _store = store;
            _p = string.Equals(store.Settings.Theme, "dark", StringComparison.OrdinalIgnoreCase)
                ? Palette.Dark()
                : Palette.Light();
            ThemeManager.Set(_p);
            _filter = ParseFilter(store.Settings.LastFilter);
            _lastSelectedId = store.Settings.LastNoteId ?? "";

            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            DoubleBuffered = true;
            Text = "墨记 — 本地备忘录";
            BackColor = _p.Window;
            ForeColor = _p.Text;
            MinimumSize = new Size(1000, 660);
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            KeyPreview = true;
            ShowIcon = true;
            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
            }

            _saveTimer = new Timer();
            _saveTimer.Interval = 700;
            _saveTimer.Tick += delegate
            {
                _saveTimer.Stop();
                if (_dirty)
                {
                    SaveCurrentNow(false);
                }
            };

            _toolTip = new ToolTip();
            _toolTip.InitialDelay = 380;
            _toolTip.AutoPopDelay = 6000;
            _toolTip.ReshowDelay = 100;
            _toolTip.ShowAlways = true;

            BuildUi();
            UpdateChips();
            ApplyWindowBounds();
            ApplyTheme(_p);
            RefreshList(false);

            Shown += OnShown;
            FormClosing += OnFormClosing;
        }

        private void BuildUi()
        {
            _sidebar = new Panel();
            _sidebar.BackColor = _p.Sidebar;
            _sidebar.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(_p.Border, 1f))
                {
                    e.Graphics.DrawLine(pen, _sidebar.Width - 1, 0, _sidebar.Width - 1, _sidebar.Height);
                }
            };
            Controls.Add(_sidebar);

            _brand = new Panel();
            _brand.BackColor = _p.Sidebar;
            _brand.Paint += delegate(object sender, PaintEventArgs e)
            {
                Ui.DrawLogoMark(e.Graphics, new Rectangle(22, 24, 44, 44), _p);
                Ui.Text(e.Graphics, "墨记", Ui.Brand, _p.Text, new Rectangle(78, 22, 220, 40),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                Ui.Text(e.Graphics, "本地备忘录  ·  Moji", Ui.BrandSub, _p.Faint, new Rectangle(80, 58, 220, 18),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            };
            _sidebar.Controls.Add(_brand);

            _newButton = new FlatButton();
            _newButton.Text = "新建备忘录";
            _newButton.Glyph = Ui.GlyphAdd;
            _newButton.Style = ButtonStyle.Accent;
            _newButton.CenterContent = false;
            _newButton.TextFont = Ui.Button;
            _newButton.CornerRadius = 10;
            _newButton.Click += delegate { NewNote(); };
            _sidebar.Controls.Add(_newButton);

            _search = new SearchBox();
            _search.SearchChanged += delegate
            {
                if (!_suspendSearch)
                {
                    OnSearchChanged();
                }
            };
            _sidebar.Controls.Add(_search);

            _chipAll = CreateChip("全部", NoteFilter.All);
            _chipFavorites = CreateChip("收藏", NoteFilter.Favorites);
            _chipPinned = CreateChip("置顶", NoteFilter.Pinned);
            _chipTrash = CreateChip("回收站", NoteFilter.Trash);

            _list = new NoteListBox();
            _list.SelectedIndexChanged += OnListSelectionChanged;
            _list.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter && _current != null)
                {
                    _editorBox.Focus();
                    e.SuppressKeyPress = true;
                }
            };
            _sidebar.Controls.Add(_list);

            _sidebarFooter = new Panel();
            _sidebarFooter.BackColor = _p.Sidebar;
            _sidebarFooter.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(_p.Border, 1f))
                {
                    e.Graphics.DrawLine(pen, 20, 0, _sidebarFooter.Width - 20, 0);
                }
            };
            _sidebar.Controls.Add(_sidebarFooter);

            _countLabel = new Label();
            _countLabel.AutoSize = false;
            _countLabel.Font = Ui.NoteMeta;
            _countLabel.ForeColor = _p.Faint;
            _countLabel.BackColor = Color.Transparent;
            _countLabel.TextAlign = ContentAlignment.MiddleLeft;
            _sidebarFooter.Controls.Add(_countLabel);

            _emptyTrashButton = new FlatButton();
            _emptyTrashButton.Text = "清空回收站";
            _emptyTrashButton.Style = ButtonStyle.Ghost;
            _emptyTrashButton.TextFont = Ui.NoteMeta;
            _emptyTrashButton.Visible = false;
            _emptyTrashButton.Click += delegate { EmptyTrash(); };
            _sidebarFooter.Controls.Add(_emptyTrashButton);

            _aboutButton = new FlatButton();
            _aboutButton.Glyph = Ui.GlyphInfo;
            _aboutButton.Style = ButtonStyle.Ghost;
            _aboutButton.CornerRadius = 8;
            _aboutButton.Click += delegate { ShowAbout(); };
            _sidebarFooter.Controls.Add(_aboutButton);

            _themeButton = new FlatButton();
            _themeButton.Glyph = _p.IsDark ? Ui.GlyphSun : Ui.GlyphMoon;
            _themeButton.Style = ButtonStyle.Ghost;
            _themeButton.CornerRadius = 8;
            _themeButton.Click += delegate { ToggleTheme(); };
            _sidebarFooter.Controls.Add(_themeButton);

            _editor = new Panel();
            _editor.BackColor = _p.Window;
            Controls.Add(_editor);

            _paper = new Panel();
            _paper.BackColor = _p.Card;
            _paper.Paint += delegate(object sender, PaintEventArgs e)
            {
                Ui.DrawRounded(e.Graphics, _p.Border, new Rectangle(0, 0, _paper.Width - 1, _paper.Height - 1), 16, 1f);
            };
            _editor.Controls.Add(_paper);

            _topBar = new Panel();
            _topBar.BackColor = _p.Card;
            _topBar.Paint += delegate(object sender, PaintEventArgs e)
            {
                bool hasNote = _current != null;
                bool deleted = hasNote && _current.IsDeleted;
                string hint;
                Color dot;
                if (!hasNote)
                {
                    hint = "本地存储  ·  自动保存";
                    dot = _p.Faint;
                }
                else if (deleted)
                {
                    hint = "回收站  ·  只读";
                    dot = _p.Accent;
                }
                else
                {
                    hint = "自动保存已开启";
                    dot = _p.Good;
                }
                using (SolidBrush brush = new SolidBrush(dot))
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    e.Graphics.FillEllipse(brush, 26, 25, 7, 7);
                }
                Ui.Text(e.Graphics, hint, Ui.NoteMeta, _p.Faint, new Rectangle(40, 18, 280, 22),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            };
            _paper.Controls.Add(_topBar);

            _pinButton = CreateToolButton(Ui.GlyphPin, "置顶");
            _pinButton.Click += delegate { TogglePin(); };
            _topBar.Controls.Add(_pinButton);

            _favButton = CreateToolButton(Ui.GlyphStarOutline, "收藏");
            _favButton.Click += delegate { ToggleFavorite(); };
            _topBar.Controls.Add(_favButton);

            _moreButton = CreateToolButton(Ui.GlyphMore, "更多");
            _moreButton.Click += delegate { ShowMoreMenu(); };
            _topBar.Controls.Add(_moreButton);

            _banner = new Panel();
            _banner.BackColor = _p.AccentSoft;
            _banner.Visible = false;
            _paper.Controls.Add(_banner);

            _bannerLabel = new Label();
            _bannerLabel.AutoSize = false;
            _bannerLabel.Font = Ui.ButtonSmall;
            _bannerLabel.ForeColor = _p.Text;
            _bannerLabel.BackColor = Color.Transparent;
            _bannerLabel.TextAlign = ContentAlignment.MiddleLeft;
            _bannerLabel.Text = "这条备忘录在回收站中，只能查看。";
            _banner.Controls.Add(_bannerLabel);

            _restoreButton = new FlatButton();
            _restoreButton.Text = "恢复";
            _restoreButton.Style = ButtonStyle.Accent;
            _restoreButton.TextFont = Ui.NoteMetaBold;
            _restoreButton.CornerRadius = 8;
            _restoreButton.Click += delegate { RestoreCurrent(); };
            _banner.Controls.Add(_restoreButton);

            _purgeButton = new FlatButton();
            _purgeButton.Text = "彻底删除";
            _purgeButton.Style = ButtonStyle.Ghost;
            _purgeButton.TextFont = Ui.NoteMeta;
            _purgeButton.CornerRadius = 8;
            _purgeButton.Click += delegate { PurgeCurrent(); };
            _banner.Controls.Add(_purgeButton);

            _editorBody = new Panel();
            _editorBody.BackColor = _p.Card;
            _paper.Controls.Add(_editorBody);

            _titleBox = new TextBox();
            _titleBox.BorderStyle = BorderStyle.None;
            _titleBox.Font = Ui.Title;
            _titleBox.BackColor = _p.Card;
            _titleBox.ForeColor = _p.Text;
            _titleBox.HideSelection = false;
            _titleBox.TextChanged += OnEditorChanged;
            _titleBox.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    _editorBox.Focus();
                    e.SuppressKeyPress = true;
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    _list.Focus();
                    e.SuppressKeyPress = true;
                }
            };
            _editorBody.Controls.Add(_titleBox);

            _metaLabel = new Label();
            _metaLabel.AutoSize = false;
            _metaLabel.AutoEllipsis = true;
            _metaLabel.Font = Ui.Meta;
            _metaLabel.ForeColor = _p.Faint;
            _metaLabel.BackColor = Color.Transparent;
            _metaLabel.TextAlign = ContentAlignment.MiddleLeft;
            _editorBody.Controls.Add(_metaLabel);

            _editorBox = new PlainRichTextBox();
            _editorBox.Font = Ui.Editor;
            _editorBox.BackColor = _p.Card;
            _editorBox.ForeColor = _p.Text;
            _editorBox.ScrollBars = RichTextBoxScrollBars.Vertical;
            _editorBox.WordWrap = true;
            _editorBox.AcceptsTab = true;
            _editorBox.HideSelection = false;
            _editorBox.TextChanged += OnEditorChanged;
            _editorBox.LinkClicked += delegate(object sender, LinkClickedEventArgs e)
            {
                try
                {
                    Process.Start(e.LinkText);
                }
                catch
                {
                    Toast("无法打开这个链接");
                }
            };
            _editorBody.Controls.Add(_editorBox);

            _emptyState = new Panel();
            _emptyState.BackColor = _p.Card;
            _emptyState.Paint += PaintEmptyState;
            _editorBody.Controls.Add(_emptyState);
            _emptyState.BringToFront();

            _emptyButton = new FlatButton();
            _emptyButton.Text = "新建备忘录";
            _emptyButton.Glyph = Ui.GlyphAdd;
            _emptyButton.Style = ButtonStyle.Accent;
            _emptyButton.TextFont = Ui.ButtonSmall;
            _emptyButton.CornerRadius = 9;
            _emptyButton.Click += delegate
            {
                if (_emptyAction == "clear")
                {
                    _search.Clear();
                }
                else if (_emptyAction == "new")
                {
                    NewNote();
                }
            };
            _emptyState.Controls.Add(_emptyButton);

            _editorFooter = new Panel();
            _editorFooter.BackColor = _p.Card;
            _editorFooter.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(_p.Border, 1f))
                {
                    e.Graphics.DrawLine(pen, 56, 0, _editorFooter.Width - 56, 0);
                }
            };
            _paper.Controls.Add(_editorFooter);

            _wordLabel = new Label();
            _wordLabel.AutoSize = false;
            _wordLabel.Font = Ui.NoteMeta;
            _wordLabel.ForeColor = _p.Faint;
            _wordLabel.BackColor = Color.Transparent;
            _wordLabel.TextAlign = ContentAlignment.MiddleLeft;
            _editorFooter.Controls.Add(_wordLabel);

            _saveLabel = new Label();
            _saveLabel.AutoSize = false;
            _saveLabel.Font = Ui.NoteMeta;
            _saveLabel.ForeColor = _p.Faint;
            _saveLabel.BackColor = Color.Transparent;
            _saveLabel.TextAlign = ContentAlignment.MiddleRight;
            _editorFooter.Controls.Add(_saveLabel);

            _toast = new Toast();
            _paper.Controls.Add(_toast);
            _toast.BringToFront();

            Resize += delegate { LayoutAll(); };
            LayoutAll();
        }

        private FlatButton CreateChip(string text, NoteFilter filter)
        {
            FlatButton chip = new FlatButton();
            chip.Text = text;
            chip.Style = ButtonStyle.Ghost;
            chip.TextFont = Ui.ButtonSmall;
            chip.CornerRadius = 8;
            chip.Height = 30;
            chip.Click += delegate { SetFilter(filter); };
            _sidebar.Controls.Add(chip);
            return chip;
        }

        private FlatButton CreateToolButton(string glyph, string tip)
        {
            FlatButton button = new FlatButton();
            button.Glyph = glyph;
            button.Style = ButtonStyle.Normal;
            button.CornerRadius = 9;
            button.TooltipText = tip;
            _toolTip.SetToolTip(button, tip);
            return button;
        }

        private void ApplyWindowBounds()
        {
            AppSettings settings = _store.Settings;
            int width = Math.Max(MinimumSize.Width, settings.WindowWidth);
            int height = Math.Max(MinimumSize.Height, settings.WindowHeight);
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            width = Math.Min(width, Math.Max(MinimumSize.Width, area.Width));
            height = Math.Min(height, Math.Max(MinimumSize.Height, area.Height));
            Rectangle desired = new Rectangle(
                area.X + (area.Width - width) / 2,
                area.Y + (area.Height - height) / 2,
                width,
                height);

            if (settings.WindowX != int.MinValue && settings.WindowY != int.MinValue)
            {
                Rectangle saved = new Rectangle(settings.WindowX, settings.WindowY, width, height);
                if (IsVisibleOnAnyScreen(saved))
                {
                    desired = saved;
                }
            }

            Bounds = desired;
            if (settings.WindowMaximized)
            {
                WindowState = FormWindowState.Maximized;
            }
        }

        private static bool IsVisibleOnAnyScreen(Rectangle bounds)
        {
            foreach (Screen screen in Screen.AllScreens)
            {
                Rectangle intersection = Rectangle.Intersect(screen.WorkingArea, bounds);
                if (intersection.Width >= 120 && intersection.Height >= 80)
                {
                    return true;
                }
            }
            return false;
        }

        private void SaveWindowSettings()
        {
            Rectangle bounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            if (bounds.Width < MinimumSize.Width)
            {
                bounds.Width = MinimumSize.Width;
            }
            if (bounds.Height < MinimumSize.Height)
            {
                bounds.Height = MinimumSize.Height;
            }
            _store.Settings.WindowX = bounds.X;
            _store.Settings.WindowY = bounds.Y;
            _store.Settings.WindowWidth = bounds.Width;
            _store.Settings.WindowHeight = bounds.Height;
            _store.Settings.WindowMaximized = WindowState == FormWindowState.Maximized;
            _store.Settings.LastFilter = FilterKey(_filter);
            _store.Settings.LastNoteId = _lastSelectedId ?? "";
            _store.Settings.Theme = _p.IsDark ? "dark" : "light";
            _store.SaveSettings();
        }

        private void LayoutAll()
        {
            if (_sidebar == null || _editor == null || ClientSize.Width < 10)
            {
                return;
            }

            int width = ClientSize.Width;
            int height = ClientSize.Height;
            _sidebar.SetBounds(0, 0, 326, height);
            _brand.SetBounds(0, 0, 326, 86);
            _newButton.SetBounds(20, 94, 286, 44);
            _search.SetBounds(20, 152, 286, 40);

            int chipX = 20;
            _chipAll.SetBounds(chipX, 204, 56, 30);
            chipX += 62;
            _chipFavorites.SetBounds(chipX, 204, 56, 30);
            chipX += 62;
            _chipPinned.SetBounds(chipX, 204, 56, 30);
            chipX += 62;
            _chipTrash.SetBounds(chipX, 204, 76, 30);

            _list.SetBounds(7, 246, 312, Math.Max(80, height - 246 - 56));
            _sidebarFooter.SetBounds(0, height - 56, 326, 56);
            _countLabel.SetBounds(20, 10, 92, 36);
            _emptyTrashButton.SetBounds(112, 14, 108, 28);
            _aboutButton.SetBounds(246, 13, 30, 30);
            _themeButton.SetBounds(282, 13, 30, 30);

            _editor.SetBounds(326, 0, Math.Max(20, width - 326), height);
            int margin = 16;
            _paper.SetBounds(margin, margin, Math.Max(40, _editor.Width - margin * 2), Math.Max(40, _editor.Height - margin * 2));
            SetPaperRegion();

            int paperWidth = _paper.Width;
            int paperHeight = _paper.Height;
            _topBar.SetBounds(0, 0, paperWidth, 56);

            int moreX = paperWidth - 18 - 36;
            _moreButton.SetBounds(moreX, 10, 36, 36);
            _favButton.SetBounds(moreX - 40, 10, 36, 36);
            _pinButton.SetBounds(moreX - 80, 10, 36, 36);

            int top = 56;
            if (_banner.Visible)
            {
                _banner.SetBounds(0, top, paperWidth, 44);
                _bannerLabel.SetBounds(26, 0, Math.Max(80, paperWidth - 280), 44);
                _purgeButton.SetBounds(paperWidth - 18 - 88, 8, 88, 28);
                _restoreButton.SetBounds(paperWidth - 18 - 88 - 8 - 64, 8, 64, 28);
                top += 44;
            }

            _editorFooter.SetBounds(0, paperHeight - 46, paperWidth, 46);
            _wordLabel.SetBounds(56, 0, 220, 46);
            _saveLabel.SetBounds(Math.Max(56, paperWidth - 56 - 260), 0, 260, 46);

            int bodyHeight = paperHeight - top - 46;
            _editorBody.SetBounds(0, top, paperWidth, bodyHeight);
            _titleBox.SetBounds(56, 24, Math.Max(80, paperWidth - 112), 46);
            _metaLabel.SetBounds(58, 74, Math.Max(80, paperWidth - 116), 20);
            _editorBox.SetBounds(52, 102, Math.Max(80, paperWidth - 104), Math.Max(60, bodyHeight - 142));
            _emptyState.SetBounds(0, 0, paperWidth, bodyHeight);
            LayoutEmptyButton();

            if (_toast.Visible)
            {
                _toast.SetBounds((paperWidth - _toast.Width) / 2, paperHeight - _toast.Height - 18, _toast.Width, _toast.Height);
                _toast.BringToFront();
            }
        }

        private void SetPaperRegion()
        {
            int width = _paper.Width;
            int height = _paper.Height;
            if (width <= 2 || height <= 2)
            {
                return;
            }
            using (GraphicsPath path = Ui.RoundedRect(new Rectangle(0, 0, width, height), 16))
            {
                Region old = _paper.Region;
                _paper.Region = new Region(path);
                if (old != null)
                {
                    old.Dispose();
                }
            }
        }

        private void LayoutEmptyButton()
        {
            if (_emptyButton == null || _emptyState == null)
            {
                return;
            }
            int width = 150;
            int x = Math.Max(10, (_emptyState.Width - width) / 2);
            int y = EmptyTop() + 184;
            _emptyButton.SetBounds(x, y, width, 38);
        }

        private int EmptyTop()
        {
            return Math.Max(16, (_emptyState.Height - 252) / 2);
        }

        private void PaintEmptyState(object sender, PaintEventArgs e)
        {
            if (_emptyState == null)
            {
                return;
            }
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int top = EmptyTop();
            int center = _emptyState.Width / 2;
            Rectangle iconBounds = new Rectangle(center - 36, top, 72, 72);
            Ui.FillRounded(g, _p.AccentSoft, iconBounds, 24);
            Ui.Text(g, _emptyIcon, Ui.EmptyIcon, _p.Accent,
                new Rectangle(iconBounds.X, iconBounds.Y - 1, iconBounds.Width, iconBounds.Height),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            Ui.Text(g, _emptyTitle, Ui.EmptyTitle, _p.Text,
                new Rectangle(24, top + 88, Math.Max(40, _emptyState.Width - 48), 28),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            int bodyWidth = Math.Min(500, Math.Max(100, _emptyState.Width - 100));
            Ui.Text(g, _emptyBody, Ui.EmptyBody, _p.Muted,
                new Rectangle((_emptyState.Width - bodyWidth) / 2, top + 120, bodyWidth, 56),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak);
        }

        private void ApplyTheme(Palette palette)
        {
            _p = palette;
            ThemeManager.Set(palette);
            BackColor = _p.Window;
            ForeColor = _p.Text;

            _sidebar.BackColor = _p.Sidebar;
            _brand.BackColor = _p.Sidebar;
            _sidebarFooter.BackColor = _p.Sidebar;
            _search.ApplyTheme();
            _list.ApplyTheme();

            _countLabel.ForeColor = _p.Faint;
            _aboutButton.Glyph = Ui.GlyphInfo;

            _editor.BackColor = _p.Window;
            _paper.BackColor = _p.Card;
            _topBar.BackColor = _p.Card;
            _banner.BackColor = _p.AccentSoft;
            _editorBody.BackColor = _p.Card;
            _editorFooter.BackColor = _p.Card;
            _emptyState.BackColor = _p.Card;

            _titleBox.BackColor = _p.Card;
            _titleBox.ForeColor = _p.Text;
            _editorBox.BackColor = _p.Card;
            _editorBox.ForeColor = _p.Text;
            _metaLabel.ForeColor = _p.Faint;
            _wordLabel.ForeColor = _p.Faint;
            _saveLabel.ForeColor = _p.Faint;
            _bannerLabel.ForeColor = _p.Text;

            _themeButton.Glyph = _p.IsDark ? Ui.GlyphSun : Ui.GlyphMoon;
            _restoreButton.Style = ButtonStyle.Accent;
            _purgeButton.Style = ButtonStyle.Ghost;
            _emptyButton.Style = ButtonStyle.Accent;

            _toolTip.SetToolTip(_themeButton, _p.IsDark ? "切换到浅色主题" : "切换到深色主题");
            _toolTip.SetToolTip(_aboutButton, "关于墨记");
            _toolTip.SetToolTip(_emptyTrashButton, "彻底删除回收站中的全部备忘录");

            if (_saveLabel.Text.Length == 0 && _current == null)
            {
                _saveLabel.Text = "";
            }

            Native.SetDarkTitleBar(this, _p.IsDark);
            Native.RoundCorners(this);
            Native.ApplyScrollbarTheme(_list, _p.IsDark);
            Native.ApplyScrollbarTheme(_editorBox, _p.IsDark);

            BuildMenus();
            UpdateActionButtons();
            _brand.Invalidate();
            _sidebarFooter.Invalidate();
            _topBar.Invalidate();
            _banner.Invalidate();
            _emptyState.Invalidate();
            _paper.Invalidate();
            _editorFooter.Invalidate();
            Invalidate(true);
        }

        private void BuildMenus()
        {
            if (_moreButton == null || _editorBox == null)
            {
                return;
            }

            _moreButton.ContextMenuStrip = null;
            _editorBox.ContextMenuStrip = null;
            if (_moreMenu != null)
            {
                _moreMenu.Dispose();
                _moreMenu = null;
            }
            if (_editorMenu != null)
            {
                _editorMenu.Dispose();
                _editorMenu = null;
            }

            _moreMenu = CreateThemedMenu();
            _copyMenuItem = CreateMenuItem("复制全文", "Ctrl+Shift+C", delegate { CopyCurrent(); });
            _duplicateMenuItem = CreateMenuItem("创建副本", "Ctrl+D", delegate { DuplicateCurrent(); });
            _exportMenuItem = CreateMenuItem("导出为文本…", "Ctrl+E", delegate { ExportCurrent(); });
            ToolStripMenuItem exportAll = CreateMenuItem("导出全部备忘录…", "", delegate { ExportAll(); });
            ToolStripMenuItem delete = CreateMenuItem("移入回收站", "Delete", delegate { SoftDeleteCurrent(); });
            ToolStripMenuItem folder = CreateMenuItem("打开数据文件夹", "", delegate { OpenDataFolder(); });
            ToolStripMenuItem about = CreateMenuItem("关于墨记", "", delegate { ShowAbout(); });
            _moreMenu.Items.Add(_copyMenuItem);
            _moreMenu.Items.Add(_duplicateMenuItem);
            _moreMenu.Items.Add(_exportMenuItem);
            _moreMenu.Items.Add(exportAll);
            _moreMenu.Items.Add(new ToolStripSeparator());
            _moreMenu.Items.Add(delete);
            _moreMenu.Items.Add(new ToolStripSeparator());
            _moreMenu.Items.Add(folder);
            _moreMenu.Items.Add(about);
            _moreMenu.Opening += delegate
            {
                bool hasNote = _current != null;
                bool deleted = hasNote && _current.IsDeleted;
                _copyMenuItem.Enabled = hasNote;
                _duplicateMenuItem.Enabled = hasNote && !deleted;
                _exportMenuItem.Enabled = hasNote;
                delete.Enabled = hasNote;
                delete.Text = deleted ? "彻底删除…" : "移入回收站";
            };
            _moreButton.ContextMenuStrip = _moreMenu;

            _editorMenu = CreateThemedMenu();
            _undoMenuItem = CreateMenuItem("撤销", "Ctrl+Z", delegate
            {
                if (_editorBox.CanUndo)
                {
                    _editorBox.Undo();
                }
            });
            _cutMenuItem = CreateMenuItem("剪切", "Ctrl+X", delegate { _editorBox.Cut(); });
            _copyEditorMenuItem = CreateMenuItem("复制", "Ctrl+C", delegate { _editorBox.Copy(); });
            _pasteMenuItem = CreateMenuItem("粘贴", "Ctrl+V", delegate { _editorBox.PastePlain(); });
            ToolStripMenuItem selectAll = CreateMenuItem("全选", "Ctrl+A", delegate { _editorBox.SelectAll(); });
            _editorMenu.Items.Add(_undoMenuItem);
            _editorMenu.Items.Add(new ToolStripSeparator());
            _editorMenu.Items.Add(_cutMenuItem);
            _editorMenu.Items.Add(_copyEditorMenuItem);
            _editorMenu.Items.Add(_pasteMenuItem);
            _editorMenu.Items.Add(new ToolStripSeparator());
            _editorMenu.Items.Add(selectAll);
            _editorMenu.Opening += delegate
            {
                _undoMenuItem.Enabled = _editorBox.CanUndo;
                _cutMenuItem.Enabled = _editorBox.SelectionLength > 0;
                _copyEditorMenuItem.Enabled = _editorBox.SelectionLength > 0;
                bool hasText = false;
                try
                {
                    hasText = Clipboard.ContainsText();
                }
                catch
                {
                }
                _pasteMenuItem.Enabled = hasText && !_editorBox.ReadOnly;
            };
            _editorBox.ContextMenuStrip = _editorMenu;
        }

        private ContextMenuStrip CreateThemedMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Font = Ui.ButtonSmall;
            menu.BackColor = _p.Card;
            menu.ForeColor = _p.Text;
            menu.ShowImageMargin = false;
            menu.Renderer = new ToolStripProfessionalRenderer(new MenuColorTable(_p));
            menu.MinimumSize = new Size(216, 0);
            menu.Padding = new Padding(4, 5, 4, 5);
            return menu;
        }

        private ToolStripMenuItem CreateMenuItem(string text, string shortcut, EventHandler click)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text);
            item.ForeColor = _p.Text;
            item.Padding = new Padding(8, 3, 8, 3);
            if (!string.IsNullOrEmpty(shortcut))
            {
                item.ShortcutKeyDisplayString = shortcut;
            }
            item.Click += click;
            return item;
        }

        private void ShowMoreMenu()
        {
            if (_moreMenu == null)
            {
                return;
            }
            _moreMenu.Show(_moreButton, new Point(0, _moreButton.Height + 4));
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (WindowState == FormWindowState.Normal)
            {
                ApplyWindowBounds();
            }
        }

        private void OnShown(object sender, EventArgs e)
        {
            if (WindowState == FormWindowState.Normal)
            {
                ApplyWindowBounds();
            }

            Native.RoundCorners(this);
            Native.SetDarkTitleBar(this, _p.IsDark);
            Native.ApplyScrollbarTheme(_list, _p.IsDark);
            Native.ApplyScrollbarTheme(_editorBox, _p.IsDark);

            if (!string.IsNullOrEmpty(_store.LoadWarning))
            {
                Toast(_store.LoadWarning);
            }

            if (_store.FreshInstall)
            {
                _newButton.Focus();
            }
            else
            {
                _list.Focus();
            }
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            _saveTimer.Stop();
            if (_dirty && _current != null && !_current.IsDeleted)
            {
                if (!SaveCurrentNow(false))
                {
                    DialogResult choice = MessageBox.Show(this,
                        "这条备忘录暂时无法保存。仍然要退出吗？",
                        "墨记",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning);
                    if (choice != DialogResult.Yes)
                    {
                        e.Cancel = true;
                        return;
                    }
                }
            }

            try
            {
                SaveWindowSettings();
            }
            catch
            {
            }
        }

        private void OnSearchChanged()
        {
            if (_current != null)
            {
                _lastSelectedId = _current.Id;
            }
            RefreshList(true);
        }

        private void SetFilter(NoteFilter filter)
        {
            if (_filter == filter)
            {
                _list.Focus();
                return;
            }
            if (_current != null)
            {
                _lastSelectedId = _current.Id;
            }
            _filter = filter;
            UpdateChips();
            RefreshList(true);
            _list.Focus();
        }

        private void UpdateChips()
        {
            if (_chipAll == null)
            {
                return;
            }
            _chipAll.IsChecked = _filter == NoteFilter.All;
            _chipFavorites.IsChecked = _filter == NoteFilter.Favorites;
            _chipPinned.IsChecked = _filter == NoteFilter.Pinned;
            _chipTrash.IsChecked = _filter == NoteFilter.Trash;
            _chipAll.Invalidate();
            _chipFavorites.Invalidate();
            _chipPinned.Invalidate();
            _chipTrash.Invalidate();
        }

        private void OnListSelectionChanged(object sender, EventArgs e)
        {
            if (_refreshing || _loading)
            {
                return;
            }
            Note note = _list.SelectedItem as Note;
            if (note == null)
            {
                return;
            }
            if (_current != null && _current.Id == note.Id)
            {
                return;
            }
            FlushEditor();
            LoadNote(note);
        }

        private void RefreshList(bool flush)
        {
            if (_refreshing)
            {
                return;
            }
            if (flush)
            {
                FlushEditor();
            }

            _refreshing = true;
            string keepId = _lastSelectedId;
            List<Note> notes = _store.Query(_filter, _search.Query);
            _list.BeginUpdate();
            _list.Items.Clear();
            for (int i = 0; i < notes.Count; i++)
            {
                _list.Items.Add(notes[i]);
            }
            _list.EndUpdate();
            _refreshing = false;

            UpdateFooter();

            if (notes.Count == 0)
            {
                ShowEmptyState();
                return;
            }

            int index = 0;
            if (!string.IsNullOrEmpty(keepId))
            {
                for (int i = 0; i < notes.Count; i++)
                {
                    if (notes[i].Id == keepId)
                    {
                        index = i;
                        break;
                    }
                }
            }

            _refreshing = true;
            _list.SelectedIndex = index;
            _refreshing = false;

            Note selected = notes[index];
            _lastSelectedId = selected.Id;
            if (_current == null || _current.Id != selected.Id)
            {
                LoadNote(selected);
            }
            else
            {
                UpdateActionButtons();
                UpdateMeta();
                UpdateWordCount();
            }
        }

        private void LoadNote(Note note)
        {
            if (note == null)
            {
                ShowEmptyState();
                return;
            }

            _current = note;
            _lastSelectedId = note.Id;
            _loading = true;
            _titleBox.Text = note.Title ?? "";
            _editorBox.Text = note.Content ?? "";
            _titleBox.SelectionStart = _titleBox.TextLength;
            _editorBox.SelectionStart = _editorBox.TextLength;
            _editorBox.ScrollToCaret();
            _loading = false;

            _saveTimer.Stop();
            _dirty = false;

            bool deleted = note.IsDeleted;
            _emptyState.Visible = false;
            _titleBox.Visible = true;
            _metaLabel.Visible = true;
            _editorBox.Visible = true;
            _titleBox.ReadOnly = deleted;
            _editorBox.ReadOnly = deleted;
            _banner.Visible = deleted;

            UpdateActionButtons();
            UpdateMeta();
            UpdateWordCount();
            SetSaveState(deleted ? "只读 · 回收站" : "已保存", _p.Faint);
            Text = "墨记 — " + note.DisplayTitle;
            _topBar.Invalidate();
            LayoutAll();
        }

        private void ShowEmptyState()
        {
            _current = null;
            _loading = true;
            _titleBox.Text = "";
            _editorBox.Text = "";
            _loading = false;
            _dirty = false;
            _saveTimer.Stop();

            _titleBox.Visible = false;
            _metaLabel.Visible = false;
            _editorBox.Visible = false;
            _banner.Visible = false;
            _emptyState.Visible = true;
            _emptyState.BringToFront();
            UpdateEmptyCopy();
            _wordLabel.Text = "";
            _saveLabel.Text = "";
            UpdateActionButtons();
            Text = "墨记 — 本地备忘录";
            _topBar.Invalidate();
            LayoutAll();
        }

        private void UpdateEmptyCopy()
        {
            bool searching = _search != null && _search.Query.Trim().Length > 0;
            if (searching)
            {
                _emptyIcon = Ui.GlyphSearch;
                _emptyTitle = "没有找到相关备忘录";
                _emptyBody = "换一个关键词试试，或者清除搜索，回到全部内容。";
                _emptyAction = "clear";
                _emptyButton.Text = "清除搜索";
                _emptyButton.Glyph = Ui.GlyphClose;
                _emptyButton.Visible = true;
            }
            else if (_filter == NoteFilter.Favorites)
            {
                _emptyIcon = Ui.GlyphStarOutline;
                _emptyTitle = "还没有收藏";
                _emptyBody = "打开一条备忘录，点击右上角的星标，把它留在这里。";
                _emptyAction = "new";
                _emptyButton.Text = "新建备忘录";
                _emptyButton.Glyph = Ui.GlyphAdd;
                _emptyButton.Visible = true;
            }
            else if (_filter == NoteFilter.Pinned)
            {
                _emptyIcon = Ui.GlyphPin;
                _emptyTitle = "还没有置顶";
                _emptyBody = "点击右上角的图钉，让重要的内容一直排在前面。";
                _emptyAction = "new";
                _emptyButton.Text = "新建备忘录";
                _emptyButton.Glyph = Ui.GlyphAdd;
                _emptyButton.Visible = true;
            }
            else if (_filter == NoteFilter.Trash)
            {
                _emptyIcon = Ui.GlyphDelete;
                _emptyTitle = "回收站是空的";
                _emptyBody = "删除的备忘录会先留在这里，确认之后再彻底清除。";
                _emptyAction = "none";
                _emptyButton.Visible = false;
            }
            else
            {
                _emptyIcon = Ui.GlyphNote;
                _emptyTitle = "还没有备忘录";
                _emptyBody = "点击左侧的「新建备忘录」，记下此刻的想法。";
                _emptyAction = "new";
                _emptyButton.Text = "新建备忘录";
                _emptyButton.Glyph = Ui.GlyphAdd;
                _emptyButton.Visible = true;
            }
            _emptyState.Invalidate();
            LayoutEmptyButton();
        }

        private void UpdateFooter()
        {
            bool searching = _search != null && _search.Query.Trim().Length > 0;
            int count = searching ? _list.Items.Count : _store.Count(_filter);
            int trash = _store.Count(NoteFilter.Trash);
            if (searching)
            {
                _countLabel.Text = "找到 " + count + " 条";
            }
            else
            {
                switch (_filter)
                {
                    case NoteFilter.Favorites:
                        _countLabel.Text = "收藏 " + count + " 条";
                        break;
                    case NoteFilter.Pinned:
                        _countLabel.Text = "置顶 " + count + " 条";
                        break;
                    case NoteFilter.Trash:
                        _countLabel.Text = "已删除 " + count + " 条";
                        break;
                    default:
                        _countLabel.Text = "共 " + count + " 条";
                        break;
                }
            }
            _emptyTrashButton.Visible = _filter == NoteFilter.Trash && trash > 0;
        }

        private void UpdateActionButtons()
        {
            bool hasNote = _current != null;
            bool editable = hasNote && !_current.IsDeleted;
            _pinButton.Enabled = editable;
            _favButton.Enabled = editable;
            _pinButton.IsChecked = hasNote && _current.IsPinned;
            _favButton.IsChecked = hasNote && _current.IsFavorite;
            _favButton.Glyph = hasNote && _current.IsFavorite ? Ui.GlyphStar : Ui.GlyphStarOutline;
            if (hasNote)
            {
                _toolTip.SetToolTip(_pinButton, _current.IsPinned ? "取消置顶" : "置顶");
                _toolTip.SetToolTip(_favButton, _current.IsFavorite ? "取消收藏" : "收藏");
            }
            else
            {
                _toolTip.SetToolTip(_pinButton, "置顶");
                _toolTip.SetToolTip(_favButton, "收藏");
            }
            _pinButton.Invalidate();
            _favButton.Invalidate();
        }

        private void UpdateMeta()
        {
            if (_current == null)
            {
                _metaLabel.Text = "";
                return;
            }
            string created = _current.CreatedAt.ToString("yyyy年M月d日 HH:mm");
            string updated;
            if (_current.UpdatedAt.Date == _current.CreatedAt.Date)
            {
                updated = _current.UpdatedAt.ToString("HH:mm");
            }
            else
            {
                updated = _current.UpdatedAt.ToString("yyyy年M月d日 HH:mm");
            }
            StringBuilder builder = new StringBuilder();
            builder.Append("创建于 ");
            builder.Append(created);
            builder.Append("   ·   更新于 ");
            builder.Append(updated);
            if (_current.IsDeleted)
            {
                builder.Append("   ·   已移入回收站");
            }
            _metaLabel.Text = builder.ToString();
        }

        private void UpdateWordCount()
        {
            if (_current == null)
            {
                _wordLabel.Text = "";
                return;
            }
            _wordLabel.Text = _current.CharacterCount + " 字";
        }

        private void SetSaveState(string text, Color color)
        {
            _saveLabel.Text = text;
            _saveLabel.ForeColor = color;
        }

        private void OnEditorChanged(object sender, EventArgs e)
        {
            if (_loading || _current == null || _current.IsDeleted)
            {
                return;
            }

            _current.Title = _titleBox.Text;
            _current.Content = _editorBox.Text;
            _current.UpdatedAt = DateTime.Now;
            _dirty = true;

            _saveTimer.Stop();
            _saveTimer.Start();
            SetSaveState("正在输入…", _p.Muted);
            UpdateWordCount();
            _list.Invalidate();
            _topBar.Invalidate();
            Text = "墨记 — " + _current.DisplayTitle;
        }

        private bool SaveCurrentNow(bool showToast)
        {
            _saveTimer.Stop();
            if (_current == null || _current.IsDeleted)
            {
                if (showToast)
                {
                    Toast(_current != null && _current.IsDeleted ? "回收站中的备忘录为只读" : "没有需要保存的内容");
                }
                return true;
            }
            if (!_dirty)
            {
                if (showToast)
                {
                    Toast("已保存");
                }
                return true;
            }

            try
            {
                _store.SaveNow();
                _dirty = false;
                SetSaveState("已保存 " + DateTime.Now.ToString("HH:mm"), _p.Faint);
                UpdateMeta();
                _list.Invalidate();
                if (showToast)
                {
                    Toast("已保存");
                }
                return true;
            }
            catch (Exception ex)
            {
                SetSaveState("保存失败", _p.Danger);
                Toast("保存失败：" + ex.Message);
                return false;
            }
        }

        private bool FlushEditor()
        {
            _saveTimer.Stop();
            if (_dirty && _current != null && !_current.IsDeleted)
            {
                return SaveCurrentNow(false);
            }
            return true;
        }

        private void NewNote()
        {
            if (!FlushEditor())
            {
                return;
            }
            _suspendSearch = true;
            _search.Clear();
            _suspendSearch = false;
            _filter = NoteFilter.All;
            UpdateChips();

            Note note;
            try
            {
                note = _store.AddNote("", "");
            }
            catch (Exception ex)
            {
                Toast("创建失败：" + ex.Message);
                return;
            }

            _lastSelectedId = note.Id;
            RefreshList(false);
            _titleBox.Focus();
        }

        private void DuplicateCurrent()
        {
            if (_current == null)
            {
                return;
            }
            if (_current.IsDeleted)
            {
                Toast("回收站中的备忘录不能创建副本");
                return;
            }
            if (!FlushEditor())
            {
                return;
            }

            Note copy;
            try
            {
                copy = _store.Duplicate(_current);
            }
            catch (Exception ex)
            {
                Toast("创建副本失败：" + ex.Message);
                return;
            }

            _suspendSearch = true;
            _search.Clear();
            _suspendSearch = false;
            _filter = NoteFilter.All;
            UpdateChips();
            _lastSelectedId = copy.Id;
            RefreshList(false);
            Toast("已创建副本");
        }

        private void TogglePin()
        {
            if (_current == null || _current.IsDeleted)
            {
                return;
            }
            if (!FlushEditor())
            {
                return;
            }
            _current.IsPinned = !_current.IsPinned;
            _current.UpdatedAt = DateTime.Now;
            try
            {
                _store.SaveNow();
                _dirty = false;
            }
            catch (Exception ex)
            {
                Toast("保存失败：" + ex.Message);
                return;
            }
            Toast(_current.IsPinned ? "已置顶" : "已取消置顶");
            _lastSelectedId = _current.Id;
            RefreshList(false);
        }

        private void ToggleFavorite()
        {
            if (_current == null || _current.IsDeleted)
            {
                return;
            }
            if (!FlushEditor())
            {
                return;
            }
            _current.IsFavorite = !_current.IsFavorite;
            _current.UpdatedAt = DateTime.Now;
            try
            {
                _store.SaveNow();
                _dirty = false;
            }
            catch (Exception ex)
            {
                Toast("保存失败：" + ex.Message);
                return;
            }
            Toast(_current.IsFavorite ? "已收藏" : "已取消收藏");
            _lastSelectedId = _current.Id;
            RefreshList(false);
        }

        private void SoftDeleteCurrent()
        {
            if (_current == null)
            {
                return;
            }
            if (_current.IsDeleted)
            {
                PurgeCurrent();
                return;
            }
            if (!FlushEditor())
            {
                return;
            }

            Note note = _current;
            try
            {
                _store.SoftDelete(note);
            }
            catch (Exception ex)
            {
                Toast("删除失败：" + ex.Message);
                return;
            }
            _lastSelectedId = "";
            Toast("已移入回收站");
            RefreshList(false);
        }

        private void RestoreCurrent()
        {
            if (_current == null || !_current.IsDeleted)
            {
                return;
            }
            Note note = _current;
            try
            {
                _store.Restore(note);
            }
            catch (Exception ex)
            {
                Toast("恢复失败：" + ex.Message);
                return;
            }
            _current = null;
            _filter = NoteFilter.All;
            _lastSelectedId = note.Id;
            UpdateChips();
            RefreshList(false);
            Toast("已恢复到全部备忘录");
        }

        private void PurgeCurrent()
        {
            if (_current == null || !_current.IsDeleted)
            {
                return;
            }
            string message = "此操作无法撤销。确定要彻底删除「" + _current.DisplayTitle + "」吗？";
            if (!ConfirmDialog.Ask(this, "彻底删除", message, "彻底删除", true))
            {
                return;
            }
            Note note = _current;
            try
            {
                _store.PermanentlyDelete(note);
            }
            catch (Exception ex)
            {
                Toast("删除失败：" + ex.Message);
                return;
            }
            _current = null;
            _lastSelectedId = "";
            RefreshList(false);
            Toast("已彻底删除");
        }

        private void EmptyTrash()
        {
            int count = _store.Count(NoteFilter.Trash);
            if (count == 0)
            {
                return;
            }
            string message = "将彻底删除 " + count + " 条备忘录，此操作无法撤销。";
            if (!ConfirmDialog.Ask(this, "清空回收站", message, "清空回收站", true))
            {
                return;
            }

            int removed;
            try
            {
                removed = _store.EmptyTrash();
            }
            catch (Exception ex)
            {
                Toast("清空失败：" + ex.Message);
                return;
            }
            _current = null;
            _lastSelectedId = "";
            RefreshList(false);
            Toast("已彻底删除 " + removed + " 条备忘录");
        }

        private void CopyCurrent()
        {
            if (_current == null)
            {
                return;
            }
            string text = _editorBox.Text;
            if (string.IsNullOrEmpty(text))
            {
                text = _current.Title;
            }
            if (string.IsNullOrEmpty(text))
            {
                Toast("这条备忘录还是空的");
                return;
            }
            try
            {
                Clipboard.SetText(text);
                Toast("已复制全文");
            }
            catch
            {
                Toast("复制失败，请稍后再试");
            }
        }

        private void ExportCurrent()
        {
            if (_current == null)
            {
                return;
            }
            if (!FlushEditor())
            {
                return;
            }

            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = "导出备忘录";
                dialog.Filter = "文本文件 (*.txt)|*.txt|所有文件 (*.*)|*.*";
                dialog.DefaultExt = "txt";
                dialog.AddExtension = true;
                dialog.OverwritePrompt = true;
                dialog.FileName = SafeFileName(_current.DisplayTitle) + ".txt";
                string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (!string.IsNullOrEmpty(documents) && Directory.Exists(documents))
                {
                    dialog.InitialDirectory = documents;
                }

                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                try
                {
                    NoteStore.ExportNote(_current, dialog.FileName);
                    Toast("已导出 " + Path.GetFileName(dialog.FileName));
                }
                catch (Exception ex)
                {
                    Toast("导出失败：" + ex.Message);
                }
            }
        }

        private void ExportAll()
        {
            List<Note> notes = _store.Query(NoteFilter.All, "");
            if (notes.Count == 0)
            {
                Toast("还没有可以导出的备忘录");
                return;
            }

            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = "导出全部备忘录";
                dialog.Filter = "文本文件 (*.txt)|*.txt|所有文件 (*.*)|*.*";
                dialog.DefaultExt = "txt";
                dialog.AddExtension = true;
                dialog.OverwritePrompt = true;
                dialog.FileName = "墨记备份-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".txt";
                string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (!string.IsNullOrEmpty(documents) && Directory.Exists(documents))
                {
                    dialog.InitialDirectory = documents;
                }

                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                try
                {
                    NoteStore.ExportAll(notes, dialog.FileName);
                    Toast("已导出 " + notes.Count + " 条备忘录");
                }
                catch (Exception ex)
                {
                    Toast("导出失败：" + ex.Message);
                }
            }
        }

        private void OpenDataFolder()
        {
            try
            {
                Process.Start("explorer.exe", "\"" + _store.DataDir + "\"");
            }
            catch
            {
                Toast("无法打开数据文件夹");
            }
        }

        private void ShowAbout()
        {
            using (AboutDialog dialog = new AboutDialog(_store.DataDir))
            {
                dialog.ShowDialog(this);
            }
        }

        private void ToggleTheme()
        {
            if (_themeBusy)
            {
                return;
            }
            _themeBusy = true;
            try
            {
                Palette next = _p.IsDark ? Palette.Light() : Palette.Dark();
                ApplyTheme(next);
                _store.Settings.Theme = next.IsDark ? "dark" : "light";
                try
                {
                    _store.SaveSettings();
                }
                catch
                {
                }
                Toast(next.IsDark ? "已切换到深色主题" : "已切换到浅色主题");
            }
            finally
            {
                _themeBusy = false;
            }
        }

        private void Toast(string message)
        {
            if (_toast == null)
            {
                return;
            }
            _toast.ShowToast(message);
            if (_paper != null)
            {
                _toast.SetBounds((_paper.Width - _toast.Width) / 2, _paper.Height - _toast.Height - 18, _toast.Width, _toast.Height);
                _toast.BringToFront();
            }
        }

        private static string SafeFileName(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "备忘录";
            }
            StringBuilder builder = new StringBuilder();
            char[] invalid = Path.GetInvalidFileNameChars();
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                bool bad = false;
                for (int j = 0; j < invalid.Length; j++)
                {
                    if (c == invalid[j])
                    {
                        bad = true;
                        break;
                    }
                }
                builder.Append(bad ? ' ' : c);
            }
            string result = builder.ToString().Trim();
            if (result.Length == 0)
            {
                return "备忘录";
            }
            if (result.Length > 50)
            {
                result = result.Substring(0, 50);
            }
            return result;
        }

        private static string FilterKey(NoteFilter filter)
        {
            switch (filter)
            {
                case NoteFilter.Favorites:
                    return "favorites";
                case NoteFilter.Pinned:
                    return "pinned";
                case NoteFilter.Trash:
                    return "trash";
                default:
                    return "all";
            }
        }

        private static NoteFilter ParseFilter(string key)
        {
            if (string.Equals(key, "favorites", StringComparison.OrdinalIgnoreCase))
            {
                return NoteFilter.Favorites;
            }
            if (string.Equals(key, "pinned", StringComparison.OrdinalIgnoreCase))
            {
                return NoteFilter.Pinned;
            }
            if (string.Equals(key, "trash", StringComparison.OrdinalIgnoreCase))
            {
                return NoteFilter.Trash;
            }
            return NoteFilter.All;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.N))
            {
                NewNote();
                return true;
            }
            if (keyData == (Keys.Control | Keys.F))
            {
                _search.FocusSearch();
                return true;
            }
            if (keyData == (Keys.Control | Keys.S))
            {
                SaveCurrentNow(true);
                return true;
            }
            if (keyData == (Keys.Control | Keys.D))
            {
                DuplicateCurrent();
                return true;
            }
            if (keyData == (Keys.Control | Keys.E))
            {
                ExportCurrent();
                return true;
            }
            if (keyData == (Keys.Control | Keys.Shift | Keys.C))
            {
                CopyCurrent();
                return true;
            }
            if (keyData == (Keys.Control | Keys.D1))
            {
                SetFilter(NoteFilter.All);
                return true;
            }
            if (keyData == (Keys.Control | Keys.D2))
            {
                SetFilter(NoteFilter.Favorites);
                return true;
            }
            if (keyData == (Keys.Control | Keys.D3))
            {
                SetFilter(NoteFilter.Pinned);
                return true;
            }
            if (keyData == (Keys.Control | Keys.D4))
            {
                SetFilter(NoteFilter.Trash);
                return true;
            }
            if (keyData == Keys.F2 && _current != null && !_current.IsDeleted)
            {
                _titleBox.Focus();
                _titleBox.SelectAll();
                return true;
            }
            if (keyData == Keys.Delete && _list.Focused)
            {
                SoftDeleteCurrent();
                return true;
            }
            if (keyData == Keys.Escape && _search.InnerTextBox.Focused && _search.Query.Length > 0)
            {
                _search.Clear();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
