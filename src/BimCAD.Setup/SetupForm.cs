using System;
using System.Drawing;
using System.Windows.Forms;

namespace BimCAD.Setup
{
    internal sealed class SetupForm : Form
    {
        private readonly Label _status = new Label();
        private readonly TextBox _log = new TextBox();
        private readonly Button _install = new Button();
        private readonly Button _close = new Button();

        public SetupForm()
        {
            Text = "BimCAD o'rnatuvchisi";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(520, 380);
            Font = new Font("Segoe UI", 9f);

            Label title = new Label
            {
                Text = "BimCAD " + Installer.Version,
                Font = new Font("Segoe UI", 18f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0x1F, 0x6F, 0xB2),
                Location = new Point(20, 16),
                AutoSize = true
            };

            Label description = new Label
            {
                Text = "AutoCAD 2024 uchun loyiha hujjatlari plagini." + Environment.NewLine +
                       "O'rnatish joriy foydalanuvchi uchun, administrator huquqi talab qilinmaydi.",
                Location = new Point(22, 58),
                Size = new Size(470, 46)
            };

            _status.Text = "Tayyor.";
            _status.Location = new Point(22, 110);
            _status.Size = new Size(470, 20);

            _log.Location = new Point(22, 134);
            _log.Multiline = true;
            _log.ReadOnly = true;
            _log.ScrollBars = ScrollBars.Vertical;
            _log.Size = new Size(474, 168);
            _log.BackColor = Color.White;

            _install.Text = "O'rnatish";
            _install.Location = new Point(268, 322);
            _install.Size = new Size(110, 34);
            _install.Click += OnInstall;

            _close.Text = "Chiqish";
            _close.Location = new Point(386, 322);
            _close.Size = new Size(110, 34);
            _close.Click += delegate { Close(); };

            Controls.Add(title);
            Controls.Add(description);
            Controls.Add(_status);
            Controls.Add(_log);
            Controls.Add(_install);
            Controls.Add(_close);
            AcceptButton = _install;
            CancelButton = _close;
        }

        private void OnInstall(object sender, EventArgs e)
        {
            _install.Enabled = false;
            _status.Text = "O'rnatilmoqda...";
            _log.Clear();
            Cursor = Cursors.WaitCursor;

            try
            {
                Installer.Install(AppendLog);
                _status.Text = "Muvaffaqiyatli o'rnatildi.";
                MessageBox.Show(
                    this,
                    "BimCAD o'rnatildi." + Environment.NewLine +
                    Environment.NewLine +
                    "AutoCAD 2024 ni qayta ishga tushiring — yuqori lentada \"BimCAD\" tabi paydo bo'ladi.",
                    "BimCAD",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _status.Text = "Xatolik: " + ex.Message;
                AppendLog("XATOLIK: " + ex);
                MessageBox.Show(this, "O'rnatishda xatolik:\n" + ex.Message, "BimCAD",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
                _install.Enabled = true;
            }
        }

        private void AppendLog(string message)
        {
            _log.AppendText(message + Environment.NewLine);
            _log.SelectionStart = _log.TextLength;
            _log.ScrollToCaret();
            _status.Text = message;
            Application.DoEvents();
        }
    }
}
