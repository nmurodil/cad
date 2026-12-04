using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.PlottingServices;
using Autodesk.AutoCAD.Runtime;
using AcadApp = Autodesk.AutoCAD.ApplicationServices.Application;
using Exception = System.Exception;
using PlotType = Autodesk.AutoCAD.DatabaseServices.PlotType;

namespace BimCAD
{
    /// <summary>Chizmadagi jadvallarni (spetsifikatsiya, eksplikatsiya) PDF ga chiqaradi.</summary>
    internal static class PdfExport
    {
        private const string Device = "DWG To PDF.pc3";
        private const string Media = "ISO_A4_(210.00_x_297.00_MM)";
        private const string TempLayer = "BIMCAD-PDF";
        private const double Gap = 10.0;

        [CommandMethod("BIMPDF", CommandFlags.Modal)]
        public static void Export()
        {
            Document doc = AcadApp.DocumentManager.MdiActiveDocument;
            if (doc == null)
                return;

            try
            {
                Editor ed = doc.Editor;
                Database db = doc.Database;

                List<ObjectId> tables = new List<ObjectId>();
                List<Extents2d> windows = new List<Extents2d>();

                using (Transaction tr = db.TransactionManager.StartTransaction())
                {
                    BlockTableRecord space = (BlockTableRecord)tr.GetObject(db.CurrentSpaceId, OpenMode.ForRead);

                    foreach (ObjectId id in space)
                    {
                        Table table = tr.GetObject(id, OpenMode.ForRead) as Table;
                        if (table == null)
                            continue;

                        Extents2d window;
                        if (!TryGetWindow(table, out window))
                            continue;

                        tables.Add(id);
                        windows.Add(window);
                    }

                    tr.Commit();
                }

                if (tables.Count == 0)
                {
                    ed.WriteMessage("\nBimCAD: chizmada jadval topilmadi. Avval BIMSPEC yoki BIMROOMS bilan jadval yarating.");
                    return;
                }

                PromptKeywordOptions modeOptions = new PromptKeywordOptions("\nPDF turi: ");
                modeOptions.Keywords.Add("Birlashgan");
                modeOptions.Keywords.Add("Alohida");
                modeOptions.Keywords.Default = "Birlashgan";
                modeOptions.AllowNone = true;

                PromptResult modeResult = ed.GetKeywords(modeOptions);
                if (modeResult.Status != PromptStatus.OK)
                    return;

                bool separate = string.Equals(modeResult.StringResult, "Alohida", StringComparison.OrdinalIgnoreCase);

                string folder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    "BimCAD");

                string drawing = Path.GetFileNameWithoutExtension(doc.Name);
                if (string.IsNullOrEmpty(drawing))
                    drawing = "chizma";

                string defaultPath = separate
                    ? folder
                    : Path.Combine(folder, drawing + "_BimCAD.pdf");

                PromptStringOptions pathOptions = new PromptStringOptions(
                    separate
                        ? "\nPDF papkasi <" + defaultPath + ">: "
                        : "\nPDF fayl yo'li <" + defaultPath + ">: ")
                {
                    AllowSpaces = true,
                    DefaultValue = defaultPath,
                    UseDefaultValue = true
                };

                PromptResult pathResult = ed.GetString(pathOptions);
                if (pathResult.Status != PromptStatus.OK)
                    return;

                string target = pathResult.StringResult.Trim().Trim('"');
                if (string.IsNullOrEmpty(target))
                    target = defaultPath;

                ObjectId layoutId = GetCurrentLayoutId(db);

                using (doc.LockDocument())
                {
                    if (separate)
                    {
                        Directory.CreateDirectory(target);
                        for (int i = 0; i < windows.Count; i++)
                        {
                            string file = Path.Combine(
                                target,
                                drawing + "_jadval_" + (i + 1).ToString(CultureInfo.InvariantCulture) + ".pdf");

                            PlotPages(doc, layoutId, new List<Extents2d> { windows[i] }, file);
                            ed.WriteMessage("\nBimCAD: " + file);
                        }

                        ed.WriteMessage("\nBimCAD: {0} ta alohida PDF tayyor.", windows.Count);
                    }
                    else
                    {
                        string directory = Path.GetDirectoryName(target);
                        if (!string.IsNullOrEmpty(directory))
                            Directory.CreateDirectory(directory);

                        PlotCombined(doc, layoutId, tables, windows, target);
                        ed.WriteMessage("\nBimCAD: PDF tayyor — " + target);
                    }
                }
            }
            catch (Exception ex)
            {
                Commands.Report(doc, "BIMPDF", ex);
            }
        }

        private static ObjectId GetCurrentLayoutId(Database db)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                DBDictionary layouts = (DBDictionary)tr.GetObject(db.LayoutDictionaryId, OpenMode.ForRead);
                ObjectId id = layouts.GetAt(LayoutManager.Current.CurrentLayout);
                tr.Commit();
                return id;
            }
        }

        private static bool TryGetWindow(Table table, out Extents2d window)
        {
            window = new Extents2d();

            Extents3d extents;
            try
            {
                extents = table.GeometricExtents;
            }
            catch
            {
                return false;
            }

            if (extents.MaxPoint.X - extents.MinPoint.X <= 0.0 || extents.MaxPoint.Y - extents.MinPoint.Y <= 0.0)
                return false;

            window = Pad(extents);
            return true;
        }

        private static Extents2d Pad(Extents3d extents)
        {
            double width = extents.MaxPoint.X - extents.MinPoint.X;
            double height = extents.MaxPoint.Y - extents.MinPoint.Y;
            double margin = Math.Max(width, height) * 0.02;

            return new Extents2d(
                extents.MinPoint.X - margin,
                extents.MinPoint.Y - margin,
                extents.MaxPoint.X + margin,
                extents.MaxPoint.Y + margin);
        }

        /// <summary>Bitta jadval — o'z oynasi bilan.</summary>
        private static void PlotCombined(Document doc, ObjectId layoutId, List<ObjectId> tables, List<Extents2d> windows, string file)
        {
            if (tables.Count == 1)
            {
                PlotPages(doc, layoutId, new List<Extents2d> { windows[0] }, file);
                return;
            }

            // Bir nechta jadval: vaqtincha nusxalarini bir-birining ostiga terib,
            // bitta varaqqa chiqaramiz. Asl jadvallar joyida qoladi.
            Database db = doc.Database;
            List<ObjectId> clones = new List<ObjectId>();
            List<LayerState> layerStates = new List<LayerState>();
            ObjectId originalClayer = db.Clayer;
            Extents2d window;

            try
            {
             using (Transaction tr = db.TransactionManager.StartTransaction())
             {
                ObjectId tempLayerId = EnsureTempLayer(tr, db);
                LayerTable layers = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);

                db.Clayer = tempLayerId;

                foreach (ObjectId layerId in layers)
                {
                    if (layerId == tempLayerId)
                        continue;

                    LayerTableRecord layer = (LayerTableRecord)tr.GetObject(layerId, OpenMode.ForRead);
                    layerStates.Add(new LayerState { Id = layerId, Off = layer.IsOff, Frozen = layer.IsFrozen });

                    layer.UpgradeOpen();
                    layer.IsOff = true;
                    layer.IsFrozen = true;
                }

                BlockTableRecord space = (BlockTableRecord)tr.GetObject(db.CurrentSpaceId, OpenMode.ForWrite);

                double bottom = 0.0;
                double right = 0.0;

                for (int i = 0; i < tables.Count; i++)
                {
                    Table source = (Table)tr.GetObject(tables[i], OpenMode.ForRead);
                    Extents2d sourceWindow = windows[i];

                    Table copy = (Table)source.Clone();
                    copy.Layer = TempLayer;

                    double dx = 0.0 - sourceWindow.MinPoint.X;
                    double dy = bottom - sourceWindow.MinPoint.Y;

                    copy.Position = new Point3d(
                        source.Position.X + dx,
                        source.Position.Y + dy,
                        source.Position.Z);

                    space.AppendEntity(copy);
                    tr.AddNewlyCreatedDBObject(copy, true);
                    clones.Add(copy.ObjectId);

                    right = Math.Max(right, sourceWindow.MaxPoint.X + dx);
                    bottom -= (sourceWindow.MaxPoint.Y - sourceWindow.MinPoint.Y) + Gap;
                }

                window = new Extents2d(-Gap, bottom - Gap, right + Gap, Gap);
                tr.Commit();
             }

                PlotPages(doc, layoutId, new List<Extents2d> { window }, file);
            }
            finally
            {
                RestoreAfterPlot(db, originalClayer, layerStates, clones);
            }
        }

        private static ObjectId EnsureTempLayer(Transaction tr, Database db)
        {
            LayerTable layers = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
            if (layers.Has(TempLayer))
                return layers[TempLayer];

            layers.UpgradeOpen();
            LayerTableRecord record = new LayerTableRecord
            {
                Name = TempLayer,
                Color = Color.FromColorIndex(ColorMethod.ByAci, 7)
            };

            ObjectId id = layers.Add(record);
            tr.AddNewlyCreatedDBObject(record, true);
            return id;
        }

        /// <summary>Vaqtinchalik nusxalarni o'chiradi va qatlam holatini tikhaydi.</summary>
        private static void RestoreAfterPlot(Database db, ObjectId originalClayer, List<LayerState> states, List<ObjectId> clones)
        {
            try
            {
                using (Transaction tr = db.TransactionManager.StartTransaction())
                {
                    foreach (ObjectId id in clones)
                    {
                        try
                        {
                            Entity entity = tr.GetObject(id, OpenMode.ForWrite, false) as Entity;
                            if (entity != null && !entity.IsErased)
                                entity.Erase();
                        }
                        catch (Exception ex)
                        {
                            Log.Error("BIMPDF.Erase", ex);
                        }
                    }

                    // Muzlatilgan qatlamni joriy qilib bo'lmaydi — avval qatlamlarni tiklaymiz.
                    foreach (LayerState state in states)
                    {
                        try
                        {
                            LayerTableRecord layer = tr.GetObject(state.Id, OpenMode.ForWrite) as LayerTableRecord;
                            if (layer == null)
                                continue;

                            layer.IsFrozen = state.Frozen;
                            layer.IsOff = state.Off;
                        }
                        catch (Exception ex)
                        {
                            Log.Error("BIMPDF.LayerRestore", ex);
                        }
                    }

                    tr.Commit();
                }

                if (!originalClayer.IsNull)
                    db.Clayer = originalClayer;
            }
            catch (Exception ex)
            {
                Log.Error("BIMPDF.Restore", ex);
            }
        }

        private sealed class LayerState
        {
            public ObjectId Id;
            public bool Off;
            public bool Frozen;
        }

        private static void PlotPages(Document doc, ObjectId layoutId, List<Extents2d> windows, string file)
        {
            PlotInfo info = CreateInfo(doc, layoutId, windows[0]);
            PlotEngine engine = PlotFactory.CreatePublishEngine();
            bool started = false;

            try
            {
                engine.BeginPlot(null, null);
                started = true;
                engine.BeginDocument(info, doc.Name, null, 1, true, file);
                engine.BeginPage(new PlotPageInfo(), info, true, null);
                engine.BeginGenerateGraphics(null);
                engine.EndGenerateGraphics(null);
                engine.EndPage(null);
                engine.EndDocument(null);

                Log.Info("BIMPDF: tayyor -> " + file);
            }
            finally
            {
                if (started)
                {
                    try
                    {
                        engine.EndPlot(null);
                    }
                    catch (Exception ex)
                    {
                        Log.Error("BIMPDF.EndPlot", ex);
                    }
                }

                engine.Destroy();
            }
        }

        private static PlotInfo CreateInfo(Document doc, ObjectId layoutId, Extents2d window)
        {
            Database db = doc.Database;
            PlotInfo info = new PlotInfo { Layout = layoutId };

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                Layout layout = (Layout)tr.GetObject(layoutId, OpenMode.ForRead);
                PlotSettings settings = new PlotSettings(layout.ModelType);
                settings.CopyFrom(layout);

                PlotSettingsValidator validator = PlotSettingsValidator.Current;

                try
                {
                    validator.SetPlotConfigurationName(settings, Device, Media);
                }
                catch (Exception)
                {
                    validator.SetPlotConfigurationName(settings, Device, null);
                }

                // Avval oyna, keyin plot turi — aks holda eInvalidInput beradi.
                validator.SetPlotWindowArea(settings, window);
                validator.SetPlotType(settings, PlotType.Window);
                validator.SetUseStandardScale(settings, true);
                validator.SetStdScaleType(settings, StdScaleType.ScaleToFit);
                validator.SetPlotCentered(settings, true);
                validator.SetPlotRotation(
                    settings,
                    window.MaxPoint.X - window.MinPoint.X >= window.MaxPoint.Y - window.MinPoint.Y
                        ? PlotRotation.Degrees090
                        : PlotRotation.Degrees000);

                info.OverrideSettings = settings;
                tr.Commit();
            }

            new PlotInfoValidator().Validate(info);
            return info;
        }
    }
}
