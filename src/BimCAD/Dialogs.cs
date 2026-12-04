using System;
using System.Drawing;
using System.Windows.Forms;

namespace BimCAD
{
    /// <summary>BIMCAD buyrug'i ochadigan asosiy panel.</summary>
    internal sealed class BimCadForm : Form
    {
        public string SelectedCommand { get; private set; }

        public BimCadForm()
        {
            Text = "BimCAD";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(430, 740);
            Font = new Font("Segoe UI", 9f);
            BackColor = Color.White;

            Label title = new Label
            {
                Text = "BimCAD",
                Font = new Font("Segoe UI", 22f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0x1F, 0x6F, 0xB2),
                Location = new Point(20, 14),
                AutoSize = true
            };

            Label subtitle = new Label
            {
                Text = "AutoCAD uchun loyiha hujjatlari plagini · v" + VersionText(),
                ForeColor = Color.FromArgb(0x55, 0x5E, 0x6B),
                Location = new Point(22, 62),
                AutoSize = true
            };

            Controls.Add(title);
            Controls.Add(subtitle);

            int y = 96;
            y = AddButton("Loyiha ma'lumotlari (BIMINFO)", "BIMINFO", y);
            y = AddButton("Devor chizish (BIMWALL)", "BIMWALL", y);
            y = AddButton("Devor qalinligi (BIMWALLSET)", "BIMWALLSET", y);
            y = AddButton("Devor balandligi (BIMWALLHEIGHT)", "BIMWALLHEIGHT", y);
            y = AddButton("Eshik qo'yish (BIMDOOR)", "BIMDOOR", y);
            y = AddButton("Deraza qo'yish (BIMWINDOW)", "BIMWINDOW", y);
            y = AddButton("Eshik/derazani sljit qilish (BIMSLIDE)", "BIMSLIDE", y);
            y = AddButton("Spetsifikatsiya jadvali (BIMSPEC)", "BIMSPEC", y);
            y = AddButton("Maydon hisobi (BIMAREA)", "BIMAREA", y);
            y = AddButton("Xonalar eksplikatsiyasi (BIMROOMS)", "BIMROOMS", y);
            y = AddButton("Pardozlash hisobi (BIMFINISH)", "BIMFINISH", y);
            y = AddButton("PDF ga chiqarish (BIMPDF)", "BIMPDF", y);
            y = AddButton("Standart qatlamlar (BIMLAYERS)", "BIMLAYERS", y);

            Button about = new Button
            {
                Text = "Ilova haqida",
                Location = new Point(20, 688),
                Size = new Size(130, 32)
            };
            about.Click += delegate { SelectedCommand = "BIMABOUT"; DialogResult = DialogResult.OK; };

            Button close = new Button
            {
                Text = "Yopish",
                Location = new Point(280, 688),
                Size = new Size(130, 32)
            };
            close.Click += delegate { DialogResult = DialogResult.Cancel; };

            Controls.Add(about);
            Controls.Add(close);
            CancelButton = close;
        }

        private int AddButton(string text, string command, int y)
        {
            Button button = new Button
            {
                Text = text,
                Location = new Point(20, y),
                Size = new Size(390, 38),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 0, 0)
            };
            button.Click += delegate { SelectedCommand = command; DialogResult = DialogResult.OK; };
            Controls.Add(button);
            return y + 44;
        }

        internal static string VersionText()
        {
            Version version = typeof(BimCadPlugin).Assembly.GetName().Version;
            return version == null ? "0.1.0" : version.ToString(3);
        }
    }

    /// <summary>BIMINFO buyrug'i uchun ma'lumot kiritish oynasi.</summary>
    internal sealed class ProjectInfoForm : Form
    {
        private readonly TextBox _name = NewBox();
        private readonly TextBox _code = NewBox();
        private readonly TextBox _client = NewBox();
        private readonly TextBox _designer = NewBox();
        private readonly TextBox _date = NewBox();
        private readonly TextBox _scale = NewBox();

        public ProjectData Data { get; private set; }

        public ProjectInfoForm(ProjectData current)
        {
            Data = current;

            Text = "BimCAD — loyiha ma'lumotlari";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(486, 320);
            Font = new Font("Segoe UI", 9f);

            _name.Text = current.ProjectName;
            _code.Text = current.ProjectCode;
            _client.Text = current.Client;
            _designer.Text = current.Designer;
            _date.Text = string.IsNullOrEmpty(current.Date)
                ? DateTime.Now.ToString("dd.MM.yyyy")
                : current.Date;
            _scale.Text = current.Scale;

            int y = 18;
            AddRow("Loyiha nomi:", _name, ref y);
            AddRow("Loyiha kodi:", _code, ref y);
            AddRow("Buyurtmachi:", _client, ref y);
            AddRow("Loyihachi:", _designer, ref y);
            AddRow("Sana:", _date, ref y);
            AddRow("Masshtab:", _scale, ref y);

            Button ok = new Button
            {
                Text = "Saqlash",
                Location = new Point(238, 268),
                Size = new Size(110, 32),
                DialogResult = DialogResult.OK
            };
            ok.Click += OnSave;

            Button cancel = new Button
            {
                Text = "Bekor qilish",
                Location = new Point(356, 268),
                Size = new Size(110, 32),
                DialogResult = DialogResult.Cancel
            };

            Controls.Add(ok);
            Controls.Add(cancel);
            AcceptButton = ok;
            CancelButton = cancel;
        }

        private void OnSave(object sender, EventArgs e)
        {
            Data = new ProjectData
            {
                ProjectName = _name.Text.Trim(),
                ProjectCode = _code.Text.Trim(),
                Client = _client.Text.Trim(),
                Designer = _designer.Text.Trim(),
                Date = _date.Text.Trim(),
                Scale = _scale.Text.Trim()
            };
        }

        private static TextBox NewBox()
        {
            return new TextBox { Width = 300 };
        }

        private void AddRow(string caption, TextBox box, ref int y)
        {
            Label label = new Label
            {
                Text = caption,
                Location = new Point(18, y + 4),
                AutoSize = true
            };

            box.Location = new Point(162, y);
            Controls.Add(label);
            Controls.Add(box);
            y += 40;
        }
    }

    /// <summary>BIMWALLSET buyrug'i uchun qalinlik va balandlik oynasi.</summary>
    internal sealed class WallSettingsForm : Form
    {
        private readonly NumericUpDown _thickness = new NumericUpDown();
        private readonly NumericUpDown _height = new NumericUpDown();

        public double Thickness
        {
            get { return (double)_thickness.Value; }
        }

        public double WallHeightValue
        {
            get { return (double)_height.Value; }
        }

        public WallSettingsForm(double thickness, double height)
        {
            Text = "BimCAD — devor parametrlari";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(360, 310);
            Font = new Font("Segoe UI", 9f);

            Label caption = new Label
            {
                Text = "Devor qalinligi, mm:",
                Location = new Point(20, 22),
                AutoSize = true
            };

            _thickness.Location = new Point(170, 18);
            _thickness.Size = new Size(90, 26);
            _thickness.Minimum = 50;
            _thickness.Maximum = 1000;
            _thickness.Increment = 10;
            _thickness.DecimalPlaces = 0;
            _thickness.Value = (decimal)(thickness < 50 ? 50 : thickness > 1000 ? 1000 : thickness);

            Label heightCaption = new Label
            {
                Text = "Devor balandligi, mm:",
                Location = new Point(20, 62),
                AutoSize = true
            };

            _height.Location = new Point(170, 58);
            _height.Size = new Size(90, 26);
            _height.Minimum = 500;
            _height.Maximum = 20000;
            _height.Increment = 100;
            _height.DecimalPlaces = 0;
            _height.Value = (decimal)(height < 500 ? 500 : height > 20000 ? 20000 : height);

            Label hint = new Label
            {
                Text = "Tez tanlash (qalinlik):",
                Location = new Point(20, 108),
                AutoSize = true,
                ForeColor = Color.FromArgb(0x55, 0x5E, 0x6B)
            };

            Controls.Add(caption);
            Controls.Add(_thickness);
            Controls.Add(heightCaption);
            Controls.Add(_height);
            Controls.Add(hint);

            int[] presets = { 120, 200, 250, 380, 510 };
            int x = 20;
            foreach (int value in presets)
            {
                Button button = new Button
                {
                    Text = value.ToString(),
                    Location = new Point(x, 134),
                    Size = new Size(58, 30)
                };
                button.Click += delegate { _thickness.Value = value; };
                Controls.Add(button);
                x += 64;
            }

            Button ok = new Button
            {
                Text = "Saqlash",
                Location = new Point(112, 220),
                Size = new Size(110, 32),
                DialogResult = DialogResult.OK
            };

            Button cancel = new Button
            {
                Text = "Bekor qilish",
                Location = new Point(230, 220),
                Size = new Size(110, 32),
                DialogResult = DialogResult.Cancel
            };

            Controls.Add(ok);
            Controls.Add(cancel);
            AcceptButton = ok;
            CancelButton = cancel;
        }
    }

    /// <summary>BIMABOUT buyrug'i uchun oyna.</summary>
    internal sealed class AboutForm : Form
    {
        public AboutForm()
        {
            Text = "BimCAD haqida";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(430, 230);
            Font = new Font("Segoe UI", 9f);

            Label title = new Label
            {
                Text = "BimCAD " + BimCadForm.VersionText(),
                Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                Location = new Point(20, 18),
                AutoSize = true
            };

            Label body = new Label
            {
                Text = "AutoCAD 2024 uchun loyiha hujjatlari plagini." + Environment.NewLine +
                       Environment.NewLine +
                       "Buyruqlar: BIMCAD, BIMINFO, BIMWALL, BIMWALLSET," + Environment.NewLine +
                       "BIMWALLHEIGHT, BIMDOOR, BIMWINDOW, BIMSLIDE, BIMSPEC," + Environment.NewLine +
                       "BIMAREA, BIMROOMS, BIMFINISH, BIMPDF, BIMLAYERS, BIMABOUT." + Environment.NewLine +
                       Environment.NewLine +
                       "Barcha buyruqlar AutoCAD buyruq satridan ham ishlaydi.",
                Location = new Point(22, 62),
                Size = new Size(390, 110)
            };

            Button ok = new Button
            {
                Text = "Yopish",
                Location = new Point(290, 180),
                Size = new Size(120, 32),
                DialogResult = DialogResult.OK
            };

            Controls.Add(title);
            Controls.Add(body);
            Controls.Add(ok);
            AcceptButton = ok;
            CancelButton = ok;
        }
    }
}
