using System;
using System.Collections.Generic;
using System.Globalization;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using WinRegistry = Microsoft.Win32.Registry;
using WinRegistryKey = Microsoft.Win32.RegistryKey;
using AcadApp = Autodesk.AutoCAD.ApplicationServices.Application;
using WinForms = System.Windows.Forms;
using Exception = System.Exception;

namespace BimCAD
{
    /// <summary>Devor: o'q chizig'i bo'ylab belgilangan qalinlikda kontur chizadi.</summary>
    internal static class Walls
    {
        internal const string LayerName = "BIMCAD-WALL";

        private const string SettingsKey = @"Software\BimCAD\Wall";
        private const double DefaultThickness = 200.0;

        /// <summary>Devor qalinligi (mm), HKCU da saqlanadi.</summary>
        internal static double Thickness
        {
            get { return ReadInt("Thickness", DefaultThickness); }
            set { WriteInt("Thickness", value); }
        }

        /// <summary>Yangi devorlar uchun standart balandlik (mm), HKCU da saqlanadi.</summary>
        internal static double WallHeight
        {
            get { return ReadInt("WallHeight", WallData.DefaultHeight); }
            set { WriteInt("WallHeight", value); }
        }

        internal static double ReadInt(string name, double fallback)
        {
            try
            {
                using (WinRegistryKey key = WinRegistry.CurrentUser.OpenSubKey(SettingsKey))
                {
                    object value = key == null ? null : key.GetValue(name);
                    if (value is int)
                        return Convert.ToDouble((int)value, CultureInfo.InvariantCulture);
                    if (value is string)
                    {
                        double parsed;
                        if (double.TryParse((string)value, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
                            return parsed;
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error("Walls.ReadInt", ex);
            }

            return fallback;
        }

        internal static void WriteInt(string name, double value)
        {
            try
            {
                using (WinRegistryKey key = WinRegistry.CurrentUser.CreateSubKey(SettingsKey))
                {
                    if (key != null)
                        key.SetValue(name, (int)Math.Round(value), Microsoft.Win32.RegistryValueKind.DWord);
                }
            }
            catch (Exception ex)
            {
                Log.Error("Walls.WriteInt", ex);
            }
        }

        [CommandMethod("BIMWALLSET", CommandFlags.Modal)]
        public static void ShowSettings()
        {
            var doc = AcadApp.DocumentManager.MdiActiveDocument;
            if (doc == null)
                return;

            try
            {
                using (WallSettingsForm form = new WallSettingsForm(Thickness, WallHeight))
                {
                    AcadApp.ShowModalDialog(form);
                    if (form.DialogResult != WinForms.DialogResult.OK)
                        return;

                    Thickness = form.Thickness;
                    WallHeight = form.WallHeightValue;
                }

                doc.Editor.WriteMessage(
                    "\nBimCAD: devor qalinligi {0} mm, balandligi {1} mm.",
                    Thickness.ToString("0", CultureInfo.InvariantCulture),
                    WallHeight.ToString("0", CultureInfo.InvariantCulture));
            }
            catch (Exception ex)
            {
                Commands.Report(doc, "BIMWALLSET", ex);
            }
        }

        [CommandMethod("BIMWALL", CommandFlags.Modal)]
        public static void Draw()
        {
            var doc = AcadApp.DocumentManager.MdiActiveDocument;
            if (doc == null)
                return;

            try
            {
                Editor ed = doc.Editor;
                double thickness = Thickness;
                if (thickness <= 0.0)
                    thickness = DefaultThickness;

                PromptPointResult start = ed.GetPoint("\nDevor boshlanish nuqtasi: ");
                if (start.Status != PromptStatus.OK)
                    return;

                int created = 0;
                Point3d previous = start.Value;

                while (true)
                {
                    PromptPointOptions options = new PromptPointOptions("\nKeyingi nuqta (tugatish uchun Enter): ")
                    {
                        BasePoint = previous,
                        UseBasePoint = true,
                        AllowNone = true
                    };

                    PromptPointResult next = ed.GetPoint(options);
                    if (next.Status != PromptStatus.OK)
                        break;

                    if (previous.DistanceTo(next.Value) > 1e-9)
                    {
                        AddWall(doc.Database, previous, next.Value, thickness);
                        created++;
                    }

                    previous = next.Value;
                }

                if (created == 0)
                {
                    ed.WriteMessage("\nBimCAD: devor chizilmadi.");
                    return;
                }

                ed.WriteMessage(
                    "\nBimCAD: {0} ta devor chizildi (qalinlik {1} mm).",
                    created,
                    thickness.ToString("0", CultureInfo.InvariantCulture));
            }
            catch (Exception ex)
            {
                Commands.Report(doc, "BIMWALL", ex);
            }
        }

        /// <summary>Bitta devor: o'q atrofida to'rtburchak kontur + devor ma'lumoti.</summary>
        private static void AddWall(Database db, Point3d start, Point3d end, double thickness)
        {
            WallData wall = new WallData(Guid.NewGuid().ToString("N"), thickness, start, end)
            {
                Height = WallHeight
            };

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                WallGeometry.Rebuild(tr, db, wall);
                tr.Commit();
            }
        }

        /// <summary>Tanlangan devor(lar)ning balandligini o'zgartiradi.</summary>
        [CommandMethod("BIMWALLHEIGHT", CommandFlags.Modal)]
        public static void ChangeHeight()
        {
            var doc = AcadApp.DocumentManager.MdiActiveDocument;
            if (doc == null)
                return;

            try
            {
                Editor ed = doc.Editor;
                Database db = doc.Database;

                PromptSelectionResult selection = ed.GetSelection(new PromptSelectionOptions
                {
                    MessageForAdding = "\nBalandligi o'zgartiriladigan devorlarni tanlang: "
                });

                if (selection.Status != PromptStatus.OK)
                    return;

                List<string> walls = new List<string>();
                using (Transaction tr = db.TransactionManager.StartTransaction())
                {
                    foreach (SelectedObject item in selection.Value)
                    {
                        if (item == null)
                            continue;

                        WallData wall = WallData.ReadFrom(tr, tr.GetObject(item.ObjectId, OpenMode.ForRead));
                        if (wall == null || string.IsNullOrEmpty(wall.Id))
                            continue;

                        if (!walls.Contains(wall.Id))
                            walls.Add(wall.Id);
                    }

                    tr.Commit();
                }

                if (walls.Count == 0)
                {
                    ed.WriteMessage("\nBimCAD: tanlangan obyektlar orasida devor topilmadi.");
                    return;
                }

                PromptDoubleOptions options = new PromptDoubleOptions("\nDevor balandligi, mm: ")
                {
                    DefaultValue = WallHeight,
                    UseDefaultValue = true,
                    AllowNone = false,
                    AllowNegative = false,
                    AllowZero = false
                };

                PromptDoubleResult value = ed.GetDouble(options);
                if (value.Status != PromptStatus.OK)
                    return;

                int changed = 0;
                using (Transaction tr = db.TransactionManager.StartTransaction())
                {
                    foreach (string wallId in walls)
                        changed += ApplyHeight(tr, db, wallId, value.Value);

                    tr.Commit();
                }

                WallHeight = value.Value;
                ed.WriteMessage(
                    "\nBimCAD: {0} ta devor balandligi {1} mm ga o'zgartirildi.",
                    changed,
                    value.Value.ToString("0", CultureInfo.InvariantCulture));
            }
            catch (Exception ex)
            {
                Commands.Report(doc, "BIMWALLHEIGHT", ex);
            }
        }

        /// <summary>Devorning barcha bo'laklaridagi yozuvga yangi balandlikni yozadi.</summary>
        private static int ApplyHeight(Transaction tr, Database db, string wallId, double height)
        {
            BlockTableRecord space = (BlockTableRecord)tr.GetObject(db.CurrentSpaceId, OpenMode.ForRead);
            List<ObjectId> pieces = new List<ObjectId>();

            foreach (ObjectId id in space)
            {
                Entity entity = tr.GetObject(id, OpenMode.ForRead, false) as Entity;
                if (entity == null)
                    continue;

                WallData wall = WallData.ReadFrom(tr, entity);
                if (wall != null && string.Equals(wall.Id, wallId, StringComparison.OrdinalIgnoreCase))
                    pieces.Add(id);
            }

            foreach (ObjectId id in pieces)
            {
                DBObject entity = tr.GetObject(id, OpenMode.ForWrite);
                WallData wall = WallData.ReadFrom(tr, entity);
                if (wall == null)
                    continue;

                wall.Height = height;
                wall.WriteTo(tr, entity);
            }

            return pieces.Count > 0 ? 1 : 0;
        }

        internal static void EnsureLayer(Transaction tr, Database db, string name, short colorIndex)
        {
            LayerTable layers = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
            if (layers.Has(name))
                return;

            layers.UpgradeOpen();
            LayerTableRecord layer = new LayerTableRecord
            {
                Name = name,
                Color = Color.FromColorIndex(ColorMethod.ByAci, colorIndex)
            };

            layers.Add(layer);
            tr.AddNewlyCreatedDBObject(layer, true);
        }
    }
}
