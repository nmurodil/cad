using System;
using System.Collections.Generic;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using Exception = System.Exception;

namespace BimCAD
{
    /// <summary>Devor korpusi va ochilish (prayom) chizmalarini qayta quradi.</summary>
    internal static class WallGeometry
    {
        internal static void Rebuild(Transaction tr, Database db, WallData wall)
        {
            EraseWallEntities(tr, db, wall.Id);

            Walls.EnsureLayer(tr, db, Walls.LayerName, 7);
            Walls.EnsureLayer(tr, db, Openings.DoorLayer, 1);
            Walls.EnsureLayer(tr, db, Openings.WindowLayer, 5);

            BlockTableRecord space = (BlockTableRecord)tr.GetObject(db.CurrentSpaceId, OpenMode.ForWrite);

            // Uzunlik va ochilish masofalari har qayta qurishda yangilanadi.
            Dimensions.AddAll(tr, db, space, wall);

            foreach (double[] segment in Segments(wall))
                AddPiece(tr, space, wall, segment[0], segment[1]);

            foreach (Opening opening in wall.Openings)
            {
                if (opening.Kind == OpeningKind.Window)
                    AddWindow(tr, space, wall, opening);
                else
                    AddDoor(tr, space, wall, opening);
            }
        }

        /// <summary>Ochilishlar orasidagi devor bo'laklari (o'q bo'ylab).</summary>
        private static List<double[]> Segments(WallData wall)
        {
            List<Opening> sorted = new List<Opening>(wall.Openings);
            sorted.Sort(delegate (Opening a, Opening b) { return a.Offset.CompareTo(b.Offset); });

            List<double[]> segments = new List<double[]>();
            double cursor = 0.0;

            foreach (Opening opening in sorted)
            {
                double from = opening.Offset - opening.Width / 2.0;
                double to = opening.Offset + opening.Width / 2.0;

                if (from - cursor > 1e-6)
                    segments.Add(new[] { cursor, from });

                if (to > cursor)
                    cursor = to;
            }

            if (wall.Length - cursor > 1e-6)
                segments.Add(new[] { cursor, wall.Length });

            return segments;
        }

        private static void AddPiece(Transaction tr, BlockTableRecord space, WallData wall, double from, double to)
        {
            Vector3d offset = wall.Normal * (wall.Thickness / 2.0);

            Point3d a = wall.PointAt(from) + offset;
            Point3d b = wall.PointAt(to) + offset;
            Point3d c = wall.PointAt(to) - offset;
            Point3d d = wall.PointAt(from) - offset;

            Polyline contour = new Polyline(4);
            contour.AddVertexAt(0, new Point2d(a.X, a.Y), 0.0, 0.0, 0.0);
            contour.AddVertexAt(1, new Point2d(b.X, b.Y), 0.0, 0.0, 0.0);
            contour.AddVertexAt(2, new Point2d(c.X, c.Y), 0.0, 0.0, 0.0);
            contour.AddVertexAt(3, new Point2d(d.X, d.Y), 0.0, 0.0, 0.0);
            contour.Closed = true;
            contour.Layer = Walls.LayerName;

            space.AppendEntity(contour);
            tr.AddNewlyCreatedDBObject(contour, true);

            wall.WriteTo(tr, contour);
        }

        /// <summary>Deraza: ochilish bo'ylab ikki devor yuzasi va o'rtada oyna chizig'i.</summary>
        private static void AddWindow(Transaction tr, BlockTableRecord space, WallData wall, Opening opening)
        {
            double[] offsets = { wall.Thickness / 2.0, 0.0, -wall.Thickness / 2.0 };

            foreach (double side in offsets)
            {
                Vector3d shift = wall.Normal * side;
                Line line = new Line(
                    wall.PointAt(opening.Offset - opening.Width / 2.0) + shift,
                    wall.PointAt(opening.Offset + opening.Width / 2.0) + shift);
                line.Layer = Openings.WindowLayer;

                space.AppendEntity(line);
                tr.AddNewlyCreatedDBObject(line, true);

                Openings.WriteOpeningRecord(tr, line, wall.Id, opening.Id);
            }
        }

        /// <summary>Eshik: o'rin (tutqich) + 90° ochilish yoyi.</summary>
        private static void AddDoor(Transaction tr, BlockTableRecord space, WallData wall, Opening opening)
        {
            Vector3d normal = wall.Normal;
            double half = wall.Thickness / 2.0;

            Point3d hinge = wall.PointAt(opening.Offset - opening.Width / 2.0) + normal * half;
            Point3d tip = hinge + normal * opening.Width;

            Line leaf = new Line(hinge, tip);
            leaf.Layer = Openings.DoorLayer;
            space.AppendEntity(leaf);
            tr.AddNewlyCreatedDBObject(leaf, true);
            Openings.WriteOpeningRecord(tr, leaf, wall.Id, opening.Id);

            Vector3d direction = wall.Direction;
            double startAngle = Math.Atan2(direction.Y, direction.X);

            Arc swing = new Arc(hinge, opening.Width, startAngle, startAngle + Math.PI / 2.0);
            swing.Layer = Openings.DoorLayer;
            space.AppendEntity(swing);
            tr.AddNewlyCreatedDBObject(swing, true);
            Openings.WriteOpeningRecord(tr, swing, wall.Id, opening.Id);
        }

        /// <summary>Shu devorga tegishli barcha chizmalarni o'chiradi.</summary>
        private static void EraseWallEntities(Transaction tr, Database db, string wallId)
        {
            BlockTableRecord space = (BlockTableRecord)tr.GetObject(db.CurrentSpaceId, OpenMode.ForRead);
            List<ObjectId> targets = new List<ObjectId>();

            foreach (ObjectId id in space)
            {
                Entity entity = tr.GetObject(id, OpenMode.ForRead, false) as Entity;
                if (entity == null)
                    continue;

                if (!entity.Layer.StartsWith(Walls.LayerName, StringComparison.OrdinalIgnoreCase) &&
                    !entity.Layer.StartsWith(Openings.DoorLayer, StringComparison.OrdinalIgnoreCase) &&
                    !entity.Layer.StartsWith(Openings.WindowLayer, StringComparison.OrdinalIgnoreCase) &&
                    !entity.Layer.StartsWith(Dimensions.LayerName, StringComparison.OrdinalIgnoreCase))
                    continue;

                string owner = OwnerWallId(tr, entity);
                if (owner != null && string.Equals(owner, wallId, StringComparison.OrdinalIgnoreCase))
                    targets.Add(id);
            }

            foreach (ObjectId id in targets)
            {
                DBObject target = tr.GetObject(id, OpenMode.ForWrite);
                target.Erase();
            }
        }

        /// <summary>Chizma qaysi devorga tegishli ekanini aniqlaydi.</summary>
        private static string OwnerWallId(Transaction tr, DBObject entity)
        {
            WallData wall = WallData.ReadFrom(tr, entity);
            if (wall != null)
                return wall.Id;

            string dimensionOwner = Dimensions.OwnerWallId(tr, entity);
            if (dimensionOwner != null)
                return dimensionOwner;

            ResultBuffer opening = WallData.ReadRaw(tr, entity, Openings.RecordKey);
            if (opening == null)
                return null;

            TypedValue[] values = opening.AsArray();
            return values.Length > 1 ? values[1].Value as string : null;
        }
    }
}
