using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Moji
{
    public class ConfirmDialog : Form
    {
        private readonly Palette _p;
        private readonly FlatButton _confirmButton;
        private readonly FlatButton _cancelButton;

        public ConfirmDialog(string title, string message, string confirmText, bool danger)
        {
            _p = ThemeManager.Current;
            Text = title;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = _p.Window;
            ClientSize = new Size(438, 236);
            DoubleBuffered = true;
            KeyPreview = true;
            Padding = new Padding(1);

            Label titleLabel = new Label();
            titleLabel.Text = title;
            titleLabel.Font = Ui.DialogTitle;
            titleLabel.ForeColor = _p.Text;
            titleLabel.BackColor = Color.Transparent;
            titleLabel.AutoSize = false;
            titleLabel.SetBounds(30, 28, 378, 28);
            Controls.Add(titleLabel);

            Label messageLabel = new Label();
            messageLabel.Text = message;
            messageLabel.Font = Ui.DialogBody;
            messageLabel.ForeColor = _p.Muted;
            messageLabel.BackColor = Color.Transparent;
            messageLabel.AutoSize = true;
            messageLabel.MaximumSize = new Size(378, 110);
            messageLabel.SetBounds(30, 68, 378, 60);
            Controls.Add(messageLabel);

            _cancelButton = new FlatButton();
            _cancelButton.Text = "取消";
            _cancelButton.Style = ButtonStyle.Normal;
            _cancelButton.ShowBorder = true;
            _cancelButton.TextFont = Ui.ButtonSmall;
            _cancelButton.SetBounds(210, 178, 96, 36);
            _cancelButton.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(_cancelButton);

            _confirmButton = new FlatButton();
            _confirmButton.Text = string.IsNullOrEmpty(confirmText) ? "确定" : confirmText;
            _confirmButton.Style = danger ? ButtonStyle.Danger : ButtonStyle.Accent;
            _confirmButton.TextFont = Ui.ButtonSmall;
            _confirmButton.SetBounds(314, 178, 94, 36);
            _confirmButton.Click += delegate { DialogResult = DialogResult.OK; Close(); };
            Controls.Add(_confirmButton);

            MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                {
                    Native.DragWindow(this);
                }
            };
            titleLabel.MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                {
                    Native.DragWindow(this);
                }
            };
            messageLabel.MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                {
                    Native.DragWindow(this);
                }
            };

            KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape)
                {
                    DialogResult = DialogResult.Cancel;
                    Close();
                }
                else if (e.KeyCode == Keys.Enter)
                {
                    DialogResult = DialogResult.OK;
                    Close();
                }
            };

            Shown += delegate
            {
                Native.RoundCorners(this);
                Native.SetDarkTitleBar(this, _p.IsDark);
                _cancelButton.Focus();
            };
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle = cp.ClassStyle | 0x20000;
                return cp;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen pen = new Pen(_p.Border, 1f))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }
        }

        public static bool Ask(IWin32Window owner, string title, string message, string confirmText, bool danger)
        {
            using (ConfirmDialog dialog = new ConfirmDialog(title, message, confirmText, danger))
            {
                return dialog.ShowDialog(owner) == DialogResult.OK;
            }
        }
    }

    public class AboutDialog : Form
    {
        private readonly Palette _p;

        public AboutDialog(string dataDir)
        {
            _p = ThemeManager.Current;
            Text = "关于墨记";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = _p.Window;
            ClientSize = new Size(460, 340);
            DoubleBuffered = true;
            KeyPreview = true;

            MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                {
                    Native.DragWindow(this);
                }
            };

            Label name = new Label();
            name.Text = "墨记";
            name.Font = new Font("Microsoft YaHei UI", 19f, FontStyle.Bold, GraphicsUnit.Point);
            name.ForeColor = _p.Text;
            name.BackColor = Color.Transparent;
            name.SetBounds(112, 34, 160, 40);
            Controls.Add(name);

            Label version = new Label();
            version.Text = "Moji  ·  本地备忘录  1.0";
            version.Font = Ui.Meta;
            version.ForeColor = _p.Muted;
            version.BackColor = Color.Transparent;
            version.SetBounds(114, 74, 250, 20);
            Controls.Add(version);

            Label description = new Label();
            description.Text = "一个安静、轻量的本地备忘录。";
            description.Font = Ui.DialogBody;
            description.ForeColor = _p.Muted;
            description.BackColor = Color.Transparent;
            description.AutoSize = false;
            description.SetBounds(32, 118, 396, 22);
            Controls.Add(description);

            Label description2 = new Label();
            description2.Text = "没有账号，也没有云端，";
            description2.Font = Ui.DialogBody;
            description2.ForeColor = _p.Muted;
            description2.BackColor = Color.Transparent;
            description2.AutoSize = false;
            description2.SetBounds(32, 140, 396, 22);
            Controls.Add(description2);

            Label description3 = new Label();
            description3.Text = "随时打开，即时保存。";
            description3.Font = Ui.DialogBody;
            description3.ForeColor = _p.Muted;
            description3.BackColor = Color.Transparent;
            description3.AutoSize = false;
            description3.SetBounds(32, 162, 396, 22);
            Controls.Add(description3);

            Label dataCaption = new Label();
            dataCaption.Text = "数据保存在：";
            dataCaption.Font = Ui.NoteMeta;
            dataCaption.ForeColor = _p.Faint;
            dataCaption.BackColor = Color.Transparent;
            dataCaption.AutoSize = false;
            dataCaption.SetBounds(32, 194, 396, 16);
            Controls.Add(dataCaption);

            Label dataPath = new Label();
            dataPath.Text = dataDir;
            dataPath.Font = Ui.NoteMeta;
            dataPath.ForeColor = _p.Muted;
            dataPath.BackColor = Color.Transparent;
            dataPath.AutoSize = false;
            dataPath.AutoEllipsis = true;
            dataPath.SetBounds(32, 212, 396, 18);
            Controls.Add(dataPath);

            Label shortcuts = new Label();
            shortcuts.Text = "Ctrl+N 新建   Ctrl+F 搜索   Ctrl+S 保存";
            shortcuts.Font = Ui.NoteMeta;
            shortcuts.ForeColor = _p.Faint;
            shortcuts.BackColor = Color.Transparent;
            shortcuts.AutoSize = false;
            shortcuts.SetBounds(32, 244, 400, 18);
            Controls.Add(shortcuts);

            FlatButton close = new FlatButton();
            close.Text = "知道了";
            close.Style = ButtonStyle.Accent;
            close.TextFont = Ui.ButtonSmall;
            close.SetBounds(336, 284, 92, 36);
            close.Click += delegate { Close(); };
            Controls.Add(close);

            KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape || e.KeyCode == Keys.Enter)
                {
                    Close();
                }
            };

            Shown += delegate
            {
                Native.RoundCorners(this);
                Native.SetDarkTitleBar(this, _p.IsDark);
                close.Focus();
            };

            Paint += delegate(object sender, PaintEventArgs e)
            {
                using (SolidBrush brush = new SolidBrush(_p.Accent))
                {
                    e.Graphics.FillRectangle(brush, 0, 0, 5, Height);
                }
                Ui.DrawLogoMark(e.Graphics, new Rectangle(32, 30, 58, 58), _p);
                using (Pen pen = new Pen(_p.Border, 1f))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
                }
            };
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle = cp.ClassStyle | 0x20000;
                return cp;
            }
        }
    }

    public class MenuColorTable : ProfessionalColorTable
    {
        private readonly Palette _p;

        public MenuColorTable(Palette palette)
        {
            _p = palette;
        }

        public override Color ToolStripDropDownBackground { get { return _p.Card; } }
        public override Color ImageMarginGradientBegin { get { return _p.Card; } }
        public override Color ImageMarginGradientMiddle { get { return _p.Card; } }
        public override Color ImageMarginGradientEnd { get { return _p.Card; } }
        public override Color MenuBorder { get { return _p.Border; } }
        public override Color MenuItemBorder { get { return _p.Accent; } }
        public override Color MenuItemSelected { get { return _p.AccentSoft; } }
        public override Color MenuItemSelectedGradientBegin { get { return _p.AccentSoft; } }
        public override Color MenuItemSelectedGradientEnd { get { return _p.AccentSoft; } }
        public override Color MenuItemPressedGradientBegin { get { return _p.CardHover; } }
        public override Color MenuItemPressedGradientEnd { get { return _p.CardHover; } }
        public override Color SeparatorDark { get { return _p.Border; } }
        public override Color SeparatorLight { get { return _p.Border; } }
        public override Color CheckBackground { get { return _p.AccentSoft; } }
        public override Color CheckSelectedBackground { get { return _p.AccentSoft; } }
    }
}
