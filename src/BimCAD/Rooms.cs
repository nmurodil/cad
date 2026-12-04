using System;
using System.Collections.Generic;
using System.Globalization;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using AcadApp = Autodesk.AutoCAD.ApplicationServices.Application;
using Exception = System.Exception;

namespace BimCAD
{
    /// <summary>Xonalar eksplikatsiyasi: xona nomi, maydoni va perimetri.</summary>
    internal static class Rooms
    {
        [CommandMethod("BIMROOMS", CommandFlags.Modal)]
        public static void Schedule()
        {
            var doc = AcadApp.DocumentManager.MdiActiveDocument;
            if (doc == null)
                return;

            try
            {
                Editor ed = doc.Editor;
                PromptSelectionResult selection = ed.GetSelection(
                    new PromptSelectionOptions { MessageForAdding = "\nXona konturlarini tanlang: " });

                if (selection.Status != PromptStatus.OK)
                    return;

                List<RoomItem> rooms = new List<RoomItem>();

                using (Transaction tr = doc.Database.TransactionManager.StartTransaction())
                {
                    List<RoomLabel> labels = CollectLabels(tr, doc.Database.CurrentSpaceId);

                    foreach (SelectedObject item in selection.Value)
                    {
                        if (item == null)
                            continue;

                        Entity entity = tr.GetObject(item.ObjectId, OpenMode.ForRead) as Entity;
                        if (entity == null)
                            continue;

                        double area = Commands.GetArea(entity);
                        if (area <= 0.0)
                            continue;

                        RoomItem room = new RoomItem
                        {
                            Area = area,
                            Perimeter = GetPerimeter(entity),
                            Name = FindRoomName(labels, entity)
                        };

                        if (string.IsNullOrEmpty(room.Name))
                            room.Name = "Xona " + (rooms.Count + 1).ToString(CultureInfo.InvariantCulture);

                        rooms.Add(room);
                    }

                    tr.Commit();
                }

                if (rooms.Count == 0)
                {
                    ed.WriteMessage("\nBimCAD: maydoni bo'lgan yopiq kontur topilmadi.");
                    return;
                }

                double totalArea = 0.0;
                double totalPerimeter = 0.0;
                List<string[]> rows = new List<string[]>();

                foreach (RoomItem room in rooms)
                {
                    totalArea += room.Area;
                    totalPerimeter += room.Perimeter;

                    rows.Add(new[]
                    {
                        (rows.Count + 1).ToString(CultureInfo.InvariantCulture),
                        room.Name,
                        Commands.FormatArea(room.Area),
                        room.Perimeter > 0.0 ? FormatLength(room.Perimeter) : "—"
                    });
                }

                rows.Add(new[]
                {
                    string.Empty,
                    "JAMI",
                    Commands.FormatArea(totalArea),
                    totalPerimeter > 0.0 ? FormatLength(totalPerimeter) : "—"
                });

                PromptPointResult point = ed.GetPoint("\nJadval joylashuvini ko'rsating: ");
                if (point.Status != PromptStatus.OK)
                    return;

                Commands.InsertTable(
                    doc.Database,
                    point.Value,
                    new[] { "№", "Xona nomi", "Maydon, m²", "Perimetr, m" },
                    rows);

                ed.WriteMessage(
                    "\nBimCAD: xonalar eksplikatsiyasi qo'shildi ({0} xona, umumiy maydon {1} m²).",
                    rooms.Count,
                    Commands.FormatArea(totalArea));
            }
            catch (Exception ex)
            {
                Commands.Report(doc, "BIMROOMS", ex);
            }
        }

        private sealed class RoomItem
        {
            public string Name;
            public double Area;
            public double Perimeter;
        }

        private sealed class RoomLabel
        {
            public Point3d Position;
            public string Text;
        }

        /// <summary>Joriy fazodagi barcha matn yorliqlarini yig'adi.</summary>
        private static List<RoomLabel> CollectLabels(Transaction tr, ObjectId spaceId)
        {
            List<RoomLabel> labels = new List<RoomLabel>();
            BlockTableRecord space = (BlockTableRecord)tr.GetObject(spaceId, OpenMode.ForRead);

            foreach (ObjectId id in space)
            {
                Entity entity = tr.GetObject(id, OpenMode.ForRead) as Entity;
                if (entity == null)
                    continue;

                DBText text = entity as DBText;
                if (text != null)
                {
                    labels.Add(new RoomLabel { Position = text.Position, Text = Clean(text.TextString) });
                    continue;
                }

                MText mtext = entity as MText;
                if (mtext != null)
                {
                    string value;
                    try
                    {
                        value = mtext.Text;
                    }
                    catch
                    {
                        value = mtext.Contents;
                    }

                    labels.Add(new RoomLabel { Position = mtext.Location, Text = Clean(value) });
                }
            }

            return labels;
        }

        /// <summary>Kontur ichidagi eng yaqin matnni xona nomi sifatida oladi.</summary>
        private static string FindRoomName(List<RoomLabel> labels, Entity contour)
        {
            if (labels.Count == 0)
                return null;

            Extents3d extents;
            try
            {
                extents = contour.GeometricExtents;
            }
            catch
            {
                return null;
            }

            double centerX = (extents.MinPoint.X + extents.MaxPoint.X) / 2.0;
            double centerY = (extents.MinPoint.Y + extents.MaxPoint.Y) / 2.0;

            double best = double.MaxValue;
            string bestName = null;

            foreach (RoomLabel label in labels)
            {
                if (string.IsNullOrEmpty(label.Text))
                    continue;

                if (label.Position.X < extents.MinPoint.X || label.Position.X > extents.MaxPoint.X)
                    continue;

                if (label.Position.Y < extents.MinPoint.Y || label.Position.Y > extents.MaxPoint.Y)
                    continue;

                double dx = label.Position.X - centerX;
                double dy = label.Position.Y - centerY;
                double distance = dx * dx + dy * dy;

                if (distance < best)
                {
                    best = distance;
                    bestName = label.Text;
                }
            }

            return bestName;
        }

        private static string Clean(string value)
        {
            if (string.IsNullOrEmpty(value))
                return null;

            string text = value.Replace("\\P", " ").Trim();
            if (text.Length > 40)
                text = text.Substring(0, 40);

            return text;
        }

        private static double GetPerimeter(Entity entity)
        {
            Curve curve = entity as Curve;
            if (curve == null)
                return 0.0;

            try
            {
                return Math.Abs(curve.GetDistanceAtParameter(curve.EndParam));
            }
            catch
            {
                return 0.0;
            }
        }

        private static string FormatLength(double lengthInDrawingUnits)
        {
            return (lengthInDrawingUnits / 1000.0).ToString("0.00", CultureInfo.InvariantCulture);
        }
    }
}
