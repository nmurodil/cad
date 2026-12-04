using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Autodesk.Windows;
using AcadApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace BimCAD
{
    /// <summary>AutoCAD lentasida (ribbon) "BimCAD" tabini yaratadi.</summary>
    internal static class RibbonBuilder
    {
        private const string TabId = "BIMCAD_TAB";
        private static bool _hooked;
        private static bool _built;

        public static void Attach()
        {
            if (TryBuild())
                return;

            if (_hooked)
                return;

            AcadApp.Idle += OnIdle;
            _hooked = true;
        }

        public static void Detach()
        {
            if (!_hooked)
                return;

            AcadApp.Idle -= OnIdle;
            _hooked = false;
        }

        private static void OnIdle(object sender, EventArgs e)
        {
            if (TryBuild())
                Detach();
        }

        private static bool TryBuild()
        {
            if (_built)
                return true;

            RibbonControl ribbon = ComponentManager.Ribbon;
            if (ribbon == null)
                return false;

            foreach (RibbonTab existing in ribbon.Tabs)
            {
                if (existing.Id == TabId)
                {
                    _built = true;
                    return true;
                }
            }

            RibbonTab tab = new RibbonTab
            {
                Title = "BimCAD",
                Id = TabId
            };

            tab.Panels.Add(MakePanel("Loyiha",
                Button("Loyiha\nma'lumotlari", "BIMINFO", "Loyiha nomi, kodi, buyurtmachi va masshtabni kiritish", "L", Color.FromRgb(0x1F, 0x6F, 0xB2)),
                Button("Spetsifikatsiya", "BIMSPEC", "Tanlangan obyektlar bo'yicha spetsifikatsiya jadvalini yaratish", "S", Color.FromRgb(0x2E, 0x8B, 0x57)),
                Button("Maydon\nhisobi", "BIMAREA", "Tanlangan konturlar maydonini m2 da hisoblash", "M", Color.FromRgb(0xB2, 0x6C, 0x1F)),
                Button("Pardoz\nhisobi", "BIMFINISH", "Devor maydoni (prayomlar ayirilgan) bo'yicha jadval", "F", Color.FromRgb(0x8A, 0x6B, 0x1F))));

            tab.Panels.Add(MakePanel("Arxitektura",
                Button("Devor", "BIMWALL", "Devor o'qi bo'ylab belgilangan qalinlikda devor chizish", "D", Color.FromRgb(0x2F, 0x5D, 0x7A)),
                Button("Eshik", "BIMDOOR", "Devor ichida eshik ochilishi (prayom) ochish", "E", Color.FromRgb(0x8C, 0x5A, 0x2F)),
                Button("Deraza", "BIMWINDOW", "Devor ichida deraza ochilishi (prayom) ochish", "R", Color.FromRgb(0x4A, 0x7A, 0x4A)),
                Button("Sljit", "BIMSLIDE", "Eshik yoki derazani devor bo'ylab surish", "S", Color.FromRgb(0x6B, 0x4A, 0x7A)),
                Button("Devor\nqalinligi", "BIMWALLSET", "Devor qalinligi va standart balandligini sozlash", "Q", Color.FromRgb(0x3D, 0x6E, 0x8C)),
                Button("Balandlik", "BIMWALLHEIGHT", "Tanlangan devorni balandligini o'zgartirish", "B", Color.FromRgb(0x4F, 0x7A, 0x9C))));

            tab.Panels.Add(MakePanel("Chiqarish",
                Button("Xonalar\neksplikatsiyasi", "BIMROOMS", "Xona nomi, maydoni va perimetri bo'yicha jadval yaratish", "X", Color.FromRgb(0x8A, 0x4B, 0x6B)),
                Button("PDF", "BIMPDF", "Jadvallarni PDF ga chiqarish: bitta umumiy yoki har biri alohida fayl", "P", Color.FromRgb(0xB2, 0x3A, 0x3A))));

            tab.Panels.Add(MakePanel("Sozlamalar",
                Button("Qatlamlar", "BIMLAYERS", "BimCAD uchun standart qatlamlarni yaratish", "Q", Color.FromRgb(0x5B, 0x4B, 0x8A))));

            tab.Panels.Add(MakePanel("Yordam",
                Button("BimCAD", "BIMCAD", "BimCAD panelini ochish", "B", Color.FromRgb(0x33, 0x3A, 0x44)),
                Button("Ilova\nhaqida", "BIMABOUT", "BimCAD plagini haqida ma'lumot", "i", Color.FromRgb(0x55, 0x5E, 0x6B))));

            ribbon.Tabs.Add(tab);
            _built = true;
            Log.Info("BimCAD ribbon tabi yaratildi.");
            return true;
        }

        private static RibbonPanel MakePanel(string title, params RibbonItem[] items)
        {
            RibbonPanelSource source = new RibbonPanelSource { Title = title };
            foreach (RibbonItem item in items)
                source.Items.Add(item);

            return new RibbonPanel { Source = source };
        }

        private static RibbonButton Button(string text, string command, string tooltip, string glyph, Color color)
        {
            ImageSource icon = MakeIcon(glyph, color);
            return new RibbonButton
            {
                Text = text,
                ShowText = true,
                ShowImage = true,
                Size = RibbonItemSize.Large,
                Orientation = Orientation.Vertical,
                Image = icon,
                LargeImage = icon,
                ToolTip = tooltip,
                CommandHandler = RibbonCommandHandler.Instance,
                CommandParameter = command
            };
        }

        private static ImageSource MakeIcon(string glyph, Color background)
        {
            DrawingVisual visual = new DrawingVisual();
            using (DrawingContext dc = visual.RenderOpen())
            {
                dc.DrawRoundedRectangle(new SolidColorBrush(background), null, new Rect(0, 0, 32, 32), 5, 5);
                Typeface typeface = new Typeface(
                    new FontFamily("Segoe UI"),
                    FontStyles.Normal,
                    FontWeights.Bold,
                    FontStretches.Normal);
                FormattedText text = new FormattedText(
                    glyph,
                    CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight,
                    typeface,
                    17,
                    Brushes.White,
                    1.0);
                dc.DrawText(text, new Point((32 - text.Width) / 2.0, (32 - text.Height) / 2.0));
            }

            RenderTargetBitmap bitmap = new RenderTargetBitmap(32, 32, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            bitmap.Freeze();
            return bitmap;
        }
    }

    /// <summary>Ribbon tugmalarini AutoCAD buyruqlariga bog'laydi.</summary>
    internal sealed class RibbonCommandHandler : ICommand
    {
        public static readonly RibbonCommandHandler Instance = new RibbonCommandHandler();

        public event EventHandler CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object parameter)
        {
            return true;
        }

        public void Execute(object parameter)
        {
            string command = parameter as string;
            if (string.IsNullOrEmpty(command))
                return;

            var doc = AcadApp.DocumentManager.MdiActiveDocument;
            if (doc == null)
                return;

            doc.SendStringToExecute(command + "\n", true, false, false);
        }
    }
}
