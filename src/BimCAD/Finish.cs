using System;
using System.Collections.Generic;
using System.Globalization;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;
using AcadApp = Autodesk.AutoCAD.ApplicationServices.Application;
using Exception = System.Exception;

namespace BimCAD
{
    /// <summary>Pardozlash ishlari hisobi: devor maydoni minus eshik/deraza prayomlari.</summary>
    internal static class Finish
    {
        [CommandMethod("BIMFINISH", CommandFlags.Modal)]
        public static void Schedule()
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
                    MessageForAdding = "\nPardoz hisobi uchun devorlarni tanlang: "
                });

                if (selection.Status != PromptStatus.OK)
                    return;

                List<WallData> walls = new List<WallData>();
                List<string> seen = new List<string>();

                using (Transaction tr = db.TransactionManager.StartTransaction())
                {
                    foreach (SelectedObject item in selection.Value)
                    {
                        if (item == null)
                            continue;

                        WallData wall = WallData.ReadFrom(tr, tr.GetObject(item.ObjectId, OpenMode.ForRead));
                        if (wall == null || string.IsNullOrEmpty(wall.Id))
                            continue;

                        if (seen.Contains(wall.Id))
                            continue;

                        seen.Add(wall.Id);
                        walls.Add(wall);
                    }

                    tr.Commit();
                }

                if (walls.Count == 0)
                {
                    ed.WriteMessage("\nBimCAD: tanlangan obyektlar orasida devor topilmadi.");
                    return;
                }

                List<string[]> rows = new List<string[]>();
                double totalGross = 0.0;
                double totalOpenings = 0.0;

                for (int i = 0; i < walls.Count; i++)
                {
                    WallData wall = walls[i];
                    double gross = wall.Length * wall.Height;
                    double openings = 0.0;

                    foreach (Opening opening in wall.Openings)
                    {
                        double height = opening.Height > 0.0
                            ? opening.Height
                            : WallData.DefaultOpeningHeight(opening.Kind);
                        openings += opening.Width * height;
                    }

                    totalGross += gross;
                    totalOpenings += openings;

                    rows.Add(new[]
                    {
                        (i + 1).ToString(CultureInfo.InvariantCulture),
                        "Devor " + (i + 1).ToString(CultureInfo.InvariantCulture),
                        Meters(wall.Length),
                        Meters(wall.Height),
                        SquareMeters(openings),
                        SquareMeters(gross - openings)
                    });
                }

                rows.Add(new[]
                {
                    string.Empty,
                    "JAMI",
                    string.Empty,
                    string.Empty,
                    SquareMeters(totalOpenings),
                    SquareMeters(totalGross - totalOpenings)
                });

                PromptPointResult point = ed.GetPoint("\nJadval joylashuvini ko'rsating: ");
                if (point.Status != PromptStatus.OK)
                    return;

                Commands.InsertTable(
                    db,
                    point.Value,
                    new[] { "№", "Devor", "Uzunlik, m", "Balandlik, m", "Prayom, m²", "Pardoz, m²" },
                    rows);

                ed.WriteMessage(
                    "\nBimCAD: pardoz maydoni {0} m² ({1} ta devor, prayomlar {2} m²).",
                    SquareMeters(totalGross - totalOpenings),
                    walls.Count,
                    SquareMeters(totalOpenings));
            }
            catch (Exception ex)
            {
                Commands.Report(doc, "BIMFINISH", ex);
            }
        }

        private static string Meters(double millimeters)
        {
            return (millimeters / 1000.0).ToString("0.00", CultureInfo.InvariantCulture);
        }

        private static string SquareMeters(double squareMillimeters)
        {
            return (squareMillimeters / 1000000.0).ToString("0.00", CultureInfo.InvariantCulture);
        }
    }
}
