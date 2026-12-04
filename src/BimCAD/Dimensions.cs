using System;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using Exception = System.Exception;

namespace BimCAD
{
    /// <summary>Devor va ochilishlar uchun avtomatik o'lchamlar (BIMCAD-DIM qatlami).</summary>
    internal static class Dimensions
    {
        internal const string LayerName = "BIMCAD-DIM";
        internal const string RecordKey = "BIMCAD_DIM";

        /// <summary>Devor yuzasidan o'lcham chizig'igacha bo'lgan masofa (mm).</summary>
        private const double Gap = 300.0;

        /// <summary>O'lchamlar orasidagi qadam (mm).</summary>
        private const double Step = 200.0;

        /// <summary>Devor uchun uzunlik va ochilish masofalari o'lchamlarini qo'yadi.</summary>
        internal static void AddAll(Transaction tr, Database db, BlockTableRecord space, WallData wall)
        {
            Walls.EnsureLayer(tr, db, LayerName, 3);

            ObjectId style = db.Dimstyle;
            double baseOffset = wall.Thickness / 2.0 + Gap;

            // Devor uzunligi — o'q bo'ylab, devorning bir tomonida.
            Point3d lengthLine = wall.Start + wall.Normal * baseOffset;
            AlignedDimension length = new AlignedDimension(wall.Start, wall.End, lengthLine, "", style);
            Add(tr, space, wall, length, "LEN", null);

            // Har bir ochilish — devor boshidan ochilish o'rtasigacha, qarama-qarshi tomonda.
            int index = 0;
            foreach (Opening opening in wall.Openings)
            {
                Point3d center = wall.PointAt(opening.Offset);
                Point3d linePoint = wall.Start - wall.Normal * (baseOffset + index * Step);
                AlignedDimension offset = new AlignedDimension(wall.Start, center, linePoint, "", style);
                Add(tr, space, wall, offset, "OFF", opening.Id);
                index++;
            }
        }

        private static void Add(
            Transaction tr,
            BlockTableRecord space,
            WallData wall,
            AlignedDimension dimension,
            string kind,
            string openingId)
        {
            dimension.Layer = LayerName;
            dimension.Dimscale = 50.0;

            space.AppendEntity(dimension);
            tr.AddNewlyCreatedDBObject(dimension, true);

            WriteRecord(tr, dimension, wall.Id, kind, openingId);
        }

        /// <summary>O'lcham qaysi devorga tegishli ekanini aniqlaydi (bo'lmasa null).</summary>
        internal static string OwnerWallId(Transaction tr, DBObject entity)
        {
            ResultBuffer data = WallData.ReadRaw(tr, entity, RecordKey);
            if (data == null)
                return null;

            TypedValue[] values = data.AsArray();
            return values.Length > 1 ? values[1].Value as string : null;
        }

        private static void WriteRecord(
            Transaction tr,
            DBObject target,
            string wallId,
            string kind,
            string openingId)
        {
            try
            {
                if (!target.ExtensionDictionary.IsValid)
                    target.CreateExtensionDictionary();

                DBDictionary dictionary = (DBDictionary)tr.GetObject(target.ExtensionDictionary, OpenMode.ForWrite);
                ResultBuffer data = new ResultBuffer(
                    new TypedValue((int)DxfCode.Text, RecordKey),
                    new TypedValue((int)DxfCode.Text, wallId),
                    new TypedValue((int)DxfCode.Text, kind),
                    new TypedValue((int)DxfCode.Text, openingId ?? string.Empty));

                Xrecord record = new Xrecord { Data = data };
                if (dictionary.Contains(RecordKey))
                    dictionary.Remove(RecordKey);

                dictionary.SetAt(RecordKey, record);
                tr.AddNewlyCreatedDBObject(record, true);
            }
            catch (Exception ex)
            {
                Log.Error("Dimensions.WriteRecord", ex);
            }
        }
    }
}
