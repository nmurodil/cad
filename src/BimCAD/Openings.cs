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
    /// <summary>Eshik va deraza (prayom) buyruqlari: devorga bog'lanish, sljit.</summary>
    internal static class Openings
    {
        internal const string DoorLayer = "BIMCAD-DOOR";
        internal const string WindowLayer = "BIMCAD-WINDOW";
        internal const string RecordKey = "BIMCAD_OPENING";

        private const double DefaultDoorWidth = 900.0;
        private const double DefaultWindowWidth = 1200.0;

        internal static double DoorWidth
        {
            get { return Walls.ReadInt("DoorWidth", DefaultDoorWidth); }
        }

        internal static double WindowWidth
        {
            get { return Walls.ReadInt("WindowWidth", DefaultWindowWidth); }
        }

        [CommandMethod("BIMDOOR", CommandFlags.Modal)]
        public static void Door()
        {
            Place(OpeningKind.Door);
        }

        [CommandMethod("BIMWINDOW", CommandFlags.Modal)]
        public static void Window()
        {
            Place(OpeningKind.Window);
        }

        /// <summary>Eshik yoki derazani devor bo'ylab suradi.</summary>
        [CommandMethod("BIMSLIDE", CommandFlags.Modal)]
        public static void Slide()
        {
            var doc = AcadApp.DocumentManager.MdiActiveDocument;
            if (doc == null)
                return;

            try
            {
                Editor ed = doc.Editor;
                Database db = doc.Database;

                PromptEntityOptions options = new PromptEntityOptions("\nEshik yoki derazani tanlang: ");
                options.SetRejectMessage("\nFaqat BimCAD eshigi yoki derazasi tanlanadi.");
                options.AddAllowedClass(typeof(Line), true);
                options.AddAllowedClass(typeof(Arc), true);

                PromptEntityResult pick = ed.GetEntity(options);
                if (pick.Status != PromptStatus.OK)
                    return;

                string wallId;
                string openingId;
                using (Transaction tr = db.TransactionManager.StartTransaction())
                {
                    if (!TryReadOpening(tr, tr.GetObject(pick.ObjectId, OpenMode.ForRead), out wallId, out openingId))
                    {
                        ed.WriteMessage("\nBimCAD: bu obyekt eshik yoki deraza emas.");
                        return;
                    }
                }

                WallData wall;
                Opening opening;
                using (Transaction tr = db.TransactionManager.StartTransaction())
                {
                    wall = FindWall(tr, db, wallId);
                    if (wall == null)
                    {
                        ed.WriteMessage("\nBimCAD: bu eshik/deraza devorga bog'lanmagan.");
                        return;
                    }

                    opening = wall.FindOpening(openingId);
                    if (opening == null)
                    {
                        ed.WriteMessage("\nBimCAD: ochilish devor ma'lumotida topilmadi.");
                        return;
                    }
                }

                PromptPointResult point = ed.GetPoint("\nYangi joyni devor bo'ylab ko'rsating: ");
                if (point.Status != PromptStatus.OK)
                    return;

                double offset = Clamp(Project(wall, point.Value), opening.Width, wall.Length);

                using (Transaction tr = db.TransactionManager.StartTransaction())
                {
                    opening.Offset = offset;
                    WallGeometry.Rebuild(tr, db, wall);
                    tr.Commit();
                }

                ed.WriteMessage(
                    "\nBimCAD: ochilish surildi — o'qdan {0} mm.",
                    offset.ToString("0", CultureInfo.InvariantCulture));
            }
            catch (Exception ex)
            {
                Commands.Report(doc, "BIMSLIDE", ex);
            }
        }

        private static void Place(OpeningKind kind)
        {
            var doc = AcadApp.DocumentManager.MdiActiveDocument;
            if (doc == null)
                return;

            string name = kind == OpeningKind.Door ? "Eshik" : "Deraza";
            string command = kind == OpeningKind.Door ? "BIMDOOR" : "BIMWINDOW";

            try
            {
                Editor ed = doc.Editor;
                Database db = doc.Database;

                PromptEntityOptions options = new PromptEntityOptions("\nDevor tanlang (devor, uning eshigi yoki derazasi): ");
                options.SetRejectMessage("\nBIMWALL bilan chizilgan devor tanlanishi kerak.");
                options.AddAllowedClass(typeof(Polyline), true);
                options.AddAllowedClass(typeof(Line), true);
                options.AddAllowedClass(typeof(Arc), true);

                PromptEntityResult pick = ed.GetEntity(options);
                if (pick.Status != PromptStatus.OK)
                    return;

                WallData wall;
                using (Transaction tr = db.TransactionManager.StartTransaction())
                {
                    wall = ResolveWall(tr, db, tr.GetObject(pick.ObjectId, OpenMode.ForRead));
                }

                if (wall == null)
                {
                    ed.WriteMessage("\nBimCAD: bu devorda BimCAD ma'lumoti yo'q (BIMWALL bilan chizilgan bo'lishi kerak).");
                    return;
                }

                double width = kind == OpeningKind.Door ? DoorWidth : WindowWidth;
                if (wall.Length <= width + 2.0)
                {
                    ed.WriteMessage(
                        "\nBimCAD: devor juda qisqa ({0} mm), ochilish kengligi {1} mm.",
                        wall.Length.ToString("0", CultureInfo.InvariantCulture),
                        width.ToString("0", CultureInfo.InvariantCulture));
                    return;
                }

                PromptPointResult point = ed.GetPoint("\n" + name + " joyini devor bo'ylab ko'rsating: ");
                if (point.Status != PromptStatus.OK)
                    return;

                double offset = Clamp(Project(wall, point.Value), width, wall.Length);
                Opening opening = new Opening
                {
                    Kind = kind,
                    Id = Guid.NewGuid().ToString("N"),
                    Offset = offset,
                    Width = width,
                    Height = WallData.DefaultOpeningHeight(kind)
                };

                wall.Openings.Add(opening);

                using (Transaction tr = db.TransactionManager.StartTransaction())
                {
                    WallGeometry.Rebuild(tr, db, wall);
                    tr.Commit();
                }

                ed.WriteMessage(
                    "\nBimCAD: {0} qo'yildi — o'qdan {1} mm, kenglik {2} mm.",
                    name.ToLowerInvariant(),
                    offset.ToString("0", CultureInfo.InvariantCulture),
                    width.ToString("0", CultureInfo.InvariantCulture));
            }
            catch (Exception ex)
            {
                Commands.Report(doc, command, ex);
            }
        }

        /// <summary>Tanlangan obyektdan devorni topadi (devor bo'lagi yoki uning eshigi/derazasi).</summary>
        internal static WallData ResolveWall(Transaction tr, Database db, DBObject picked)
        {
            WallData wall = WallData.ReadFrom(tr, picked);
            if (wall != null)
                return wall;

            string wallId;
            string openingId;
            if (!TryReadOpening(tr, picked, out wallId, out openingId))
                return null;

            return FindWall(tr, db, wallId);
        }

        /// <summary>Nuqtani devor o'qiga proyeksiya qilib, o'q bo'ylab masofani qaytaradi.</summary>
        internal static double Project(WallData wall, Point3d point)
        {
            Vector3d delta = point - wall.Start;
            return delta.DotProduct(wall.Direction);
        }

        /// <summary>Ochilishni devor ichida ushlab turadi (chetlarda 1 mm qoldiq).</summary>
        internal static double Clamp(double offset, double width, double length)
        {
            double min = width / 2.0 + 1.0;
            double max = length - width / 2.0 - 1.0;

            if (min > max)
                return length / 2.0;
            if (offset < min)
                return min;
            if (offset > max)
                return max;

            return offset;
        }

        /// <summary>Devor id bo'yicha devorni topadi (joriy fazoda).</summary>
        internal static WallData FindWall(Transaction tr, Database db, string wallId)
        {
            BlockTableRecord space = (BlockTableRecord)tr.GetObject(db.CurrentSpaceId, OpenMode.ForRead);

            foreach (ObjectId id in space)
            {
                Entity entity = tr.GetObject(id, OpenMode.ForRead, false) as Entity;
                if (entity == null)
                    continue;

                WallData wall = WallData.ReadFrom(tr, entity);
                if (wall != null && string.Equals(wall.Id, wallId, StringComparison.OrdinalIgnoreCase))
                    return wall;
            }

            return null;
        }

        internal static bool TryReadOpening(Transaction tr, DBObject entity, out string wallId, out string openingId)
        {
            wallId = null;
            openingId = null;

            ResultBuffer data = WallData.ReadRaw(tr, entity, RecordKey);
            if (data == null)
                return false;

            TypedValue[] values = data.AsArray();
            if (values.Length < 3)
                return false;

            wallId = values[1].Value as string;
            openingId = values[2].Value as string;

            return !string.IsNullOrEmpty(wallId) && !string.IsNullOrEmpty(openingId);
        }

        internal static void WriteOpeningRecord(Transaction tr, DBObject target, string wallId, string openingId)
        {
            if (!target.ExtensionDictionary.IsValid)
                target.CreateExtensionDictionary();

            DBDictionary dictionary = (DBDictionary)tr.GetObject(target.ExtensionDictionary, OpenMode.ForWrite);
            ResultBuffer data = new ResultBuffer(
                new TypedValue((int)DxfCode.Text, RecordKey),
                new TypedValue((int)DxfCode.Text, wallId),
                new TypedValue((int)DxfCode.Text, openingId));

            Xrecord record = new Xrecord { Data = data };
            if (dictionary.Contains(RecordKey))
                dictionary.Remove(RecordKey);

            dictionary.SetAt(RecordKey, record);
            tr.AddNewlyCreatedDBObject(record, true);
        }
    }
}
