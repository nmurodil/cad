using System;
using System.Collections.Generic;
using System.Globalization;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using AcadApp = Autodesk.AutoCAD.ApplicationServices.Application;
using WinForms = System.Windows.Forms;
using Exception = System.Exception;

namespace BimCAD
{
    /// <summary>BimCAD buyruqlari.</summary>
    public static class Commands
    {
        [CommandMethod("BIMCAD", CommandFlags.Modal)]
        public static void ShowPanel()
        {
            var doc = AcadApp.DocumentManager.MdiActiveDocument;
            if (doc == null)
                return;

            using (BimCadForm form = new BimCadForm())
            {
                AcadApp.ShowModalDialog(form);
                if (form.DialogResult == WinForms.DialogResult.OK && !string.IsNullOrEmpty(form.SelectedCommand))
                    doc.SendStringToExecute(form.SelectedCommand + "\n", true, false, false);
            }
        }

        [CommandMethod("BIMABOUT", CommandFlags.Modal)]
        public static void ShowAbout()
        {
            using (AboutForm form = new AboutForm())
                AcadApp.ShowModalDialog(form);
        }

        [CommandMethod("BIMINFO", CommandFlags.Modal)]
        public static void ProjectInfo()
        {
            var doc = AcadApp.DocumentManager.MdiActiveDocument;
            if (doc == null)
                return;

            try
            {
                Database db = doc.Database;
                ProjectData data = ProjectData.Load(db);

                using (ProjectInfoForm form = new ProjectInfoForm(data))
                {
                    AcadApp.ShowModalDialog(form);
                    if (form.DialogResult != WinForms.DialogResult.OK)
                        return;
                    data = form.Data;
                }

                ProjectData.Save(db, data);
                doc.Editor.WriteMessage(
                    "\nBimCAD: loyiha ma'lumotlari saqlandi ({0}).",
                    string.IsNullOrEmpty(data.ProjectName) ? "nomsiz" : data.ProjectName);
            }
            catch (Exception ex)
            {
                Report(doc, "BIMINFO", ex);
            }
        }

        [CommandMethod("BIMSPEC", CommandFlags.Modal)]
        public static void Specification()
        {
            var doc = AcadApp.DocumentManager.MdiActiveDocument;
            if (doc == null)
                return;

            try
            {
                Editor ed = doc.Editor;
                PromptSelectionResult selection = ed.GetSelection(
                    new PromptSelectionOptions { MessageForAdding = "\nSpetsifikatsiya uchun obyektlarni tanlang: " });

                if (selection.Status != PromptStatus.OK)
                    return;

                SortedDictionary<string, int> counts = new SortedDictionary<string, int>(StringComparer.OrdinalIgnoreCase);

                using (Transaction tr = doc.Database.TransactionManager.StartTransaction())
                {
                    foreach (SelectedObject item in selection.Value)
                    {
                        if (item == null)
                            continue;

                        Entity entity = tr.GetObject(item.ObjectId, OpenMode.ForRead) as Entity;
                        if (entity == null)
                            continue;

                        string name = EntityName(tr, entity);
                        int current;
                        counts.TryGetValue(name, out current);
                        counts[name] = current + 1;
                    }

                    tr.Commit();
                }

                if (counts.Count == 0)
                {
                    ed.WriteMessage("\nBimCAD: hisoblash uchun obyekt topilmadi.");
                    return;
                }

                PromptPointResult point = ed.GetPoint("\nJadval joylashuvini ko'rsating: ");
                if (point.Status != PromptStatus.OK)
                    return;

                string[] headers = { "№", "Nomi", "Miqdor", "Birlik" };
                List<string[]> rows = new List<string[]>();
                int index = 1;

                foreach (KeyValuePair<string, int> pair in counts)
                {
                    rows.Add(new[]
                    {
                        index.ToString(CultureInfo.InvariantCulture),
                        pair.Key,
                        pair.Value.ToString(CultureInfo.InvariantCulture),
                        "dona"
                    });
                    index++;
                }

                InsertTable(doc.Database, point.Value, headers, rows);
                ed.WriteMessage("\nBimCAD: spetsifikatsiya jadvali qo'shildi ({0} pozitsiya).", counts.Count);
            }
            catch (Exception ex)
            {
                Report(doc, "BIMSPEC", ex);
            }
        }

        [CommandMethod("BIMAREA", CommandFlags.Modal)]
        public static void AreaReport()
        {
            var doc = AcadApp.DocumentManager.MdiActiveDocument;
            if (doc == null)
                return;

            try
            {
                Editor ed = doc.Editor;
                PromptSelectionResult selection = ed.GetSelection(
                    new PromptSelectionOptions { MessageForAdding = "\nMaydoni hisoblanadigan konturlarni tanlang: " });

                if (selection.Status != PromptStatus.OK)
                    return;

                List<string[]> rows = new List<string[]>();
                double total = 0.0;

                using (Transaction tr = doc.Database.TransactionManager.StartTransaction())
                {
                    foreach (SelectedObject item in selection.Value)
                    {
                        if (item == null)
                            continue;

                        Entity entity = tr.GetObject(item.ObjectId, OpenMode.ForRead) as Entity;
                        if (entity == null)
                            continue;

                        double area = GetArea(entity);
                        if (area <= 0.0)
                            continue;

                        total += area;
                        rows.Add(new[]
                        {
                            (rows.Count + 1).ToString(CultureInfo.InvariantCulture),
                            EntityName(tr, entity),
                            FormatArea(area)
                        });
                    }

                    tr.Commit();
                }

                if (rows.Count == 0)
                {
                    ed.WriteMessage("\nBimCAD: maydon hisoblanadigan yopiq kontur topilmadi.");
                    return;
                }

                rows.Add(new[] { string.Empty, "JAMI", FormatArea(total) });

                PromptPointResult point = ed.GetPoint("\nJadval joylashuvini ko'rsating: ");
                if (point.Status != PromptStatus.OK)
                    return;

                string[] headers = { "№", "Obyekt", "Maydon, m²" };
                InsertTable(doc.Database, point.Value, headers, rows);
                ed.WriteMessage("\nBimCAD: umumiy maydon {0} m².", FormatArea(total));
            }
            catch (Exception ex)
            {
                Report(doc, "BIMAREA", ex);
            }
        }

        [CommandMethod("BIMLAYERS", CommandFlags.Modal)]
        public static void CreateLayers()
        {
            var doc = AcadApp.DocumentManager.MdiActiveDocument;
            if (doc == null)
                return;

            try
            {
                Database db = doc.Database;
                string[,] definitions =
                {
                    { "BIMCAD-WALL", "7" },
                    { "BIMCAD-DOOR", "30" },
                    { "BIMCAD-WINDOW", "4" },
                    { "BIMCAD-TEXT", "2" },
                    { "BIMCAD-DIM", "3" },
                    { "BIMCAD-SPEC", "8" }
                };

                int created = 0;

                using (Transaction tr = db.TransactionManager.StartTransaction())
                {
                    LayerTable layers = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);

                    for (int i = 0; i < definitions.GetLength(0); i++)
                    {
                        string name = definitions[i, 0];
                        if (layers.Has(name))
                            continue;

                        short colorIndex = short.Parse(definitions[i, 1], CultureInfo.InvariantCulture);
                        LayerTableRecord layer = new LayerTableRecord
                        {
                            Name = name,
                            Color = Autodesk.AutoCAD.Colors.Color.FromColorIndex(ColorMethod.ByAci, colorIndex)
                        };

                        layers.UpgradeOpen();
                        layers.Add(layer);
                        tr.AddNewlyCreatedDBObject(layer, true);
                        created++;
                    }

                    tr.Commit();
                }

                doc.Editor.WriteMessage("\nBimCAD: {0} ta yangi qatlam yaratildi.", created);
            }
            catch (Exception ex)
            {
                Report(doc, "BIMLAYERS", ex);
            }
        }

        internal static void InsertTable(Database db, Point3d position, string[] headers, List<string[]> rows)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                BlockTableRecord space = (BlockTableRecord)tr.GetObject(db.CurrentSpaceId, OpenMode.ForWrite);
                ObjectId styleId = GetStandardTableStyle(tr, db);

                Table table = new Table();
                if (!styleId.IsNull)
                    table.TableStyle = styleId;
                table.SetSize(rows.Count + 1, headers.Length);
                table.SetRowHeight(7.0);

                for (int column = 0; column < headers.Length; column++)
                    table.SetColumnWidth(column, column == 1 ? 60.0 : 26.0);

                for (int column = 0; column < headers.Length; column++)
                    table.Cells[0, column].TextString = headers[column];

                for (int row = 0; row < rows.Count; row++)
                {
                    for (int column = 0; column < headers.Length; column++)
                        table.Cells[row + 1, column].TextString = rows[row][column];
                }

                table.Position = position;
                space.AppendEntity(table);
                tr.AddNewlyCreatedDBObject(table, true);
                table.GenerateLayout();
                tr.Commit();
            }
        }

        private static ObjectId GetStandardTableStyle(Transaction tr, Database db)
        {
            DBDictionary styles = (DBDictionary)tr.GetObject(db.TableStyleDictionaryId, OpenMode.ForRead);
            ObjectId fallback = ObjectId.Null;

            foreach (DBDictionaryEntry entry in styles)
            {
                if (fallback.IsNull)
                    fallback = entry.Value;

                if (string.Equals(entry.Key, "Standard", StringComparison.OrdinalIgnoreCase))
                    return entry.Value;
            }

            return fallback;
        }

        internal static double GetArea(Entity entity)
        {
            Polyline polyline = entity as Polyline;
            if (polyline != null)
                return Math.Abs(polyline.Area);

            Region region = entity as Region;
            if (region != null)
                return Math.Abs(region.Area);

            Hatch hatch = entity as Hatch;
            if (hatch != null)
                return Math.Abs(hatch.Area);

            Curve curve = entity as Curve;
            if (curve != null && curve.Closed)
            {
                try
                {
                    return Math.Abs(curve.Area);
                }
                catch
                {
                    return 0.0;
                }
            }

            return 0.0;
        }

        internal static string FormatArea(double areaInDrawingUnits)
        {
            double squareMeters = areaInDrawingUnits / 1000000.0;
            return squareMeters.ToString("0.000", CultureInfo.InvariantCulture);
        }

        private static string EntityName(Transaction tr, Entity entity)
        {
            BlockReference reference = entity as BlockReference;
            if (reference != null)
            {
                BlockTableRecord record = tr.GetObject(reference.BlockTableRecord, OpenMode.ForRead) as BlockTableRecord;
                string name = record != null ? record.Name : null;
                if (!string.IsNullOrEmpty(name) && !name.StartsWith("*", StringComparison.Ordinal))
                    return name;

                return "Blok";
            }

            if (entity is Polyline)
                return "Poliliniya";
            if (entity is Line)
                return "Chiziq";
            if (entity is Circle)
                return "Aylana";
            if (entity is Arc)
                return "Yoy";
            if (entity is Hatch)
                return "Shtrixovka";
            if (entity is MText || entity is DBText)
                return "Matn";
            if (entity is Dimension)
                return "O'lcham";
            if (entity is Region)
                return "Region";

            return entity.GetType().Name;
        }

        internal static void Report(Autodesk.AutoCAD.ApplicationServices.Document doc, string command, Exception ex)
        {
            Log.Error(command, ex);
            doc.Editor.WriteMessage("\nBimCAD xatoligi (" + command + "): " + ex.Message);
        }
    }
}
