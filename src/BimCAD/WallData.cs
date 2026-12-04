using System;
using System.Collections.Generic;
using System.Globalization;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using Exception = System.Exception;

namespace BimCAD
{
    internal enum OpeningKind
    {
        Door,
        Window
    }

    /// <summary>Devor ichidagi ochilish (eshik yoki deraza).</summary>
    internal sealed class Opening
    {
        public OpeningKind Kind;
        public string Id;
        public double Offset;
        public double Width;
        public double Height;
    }

    /// <summary>Devor ma'lumoti: o'q, qalinlik va ochilishlar ro'yxati (Xrecord ichida).</summary>
    internal sealed class WallData
    {
        public const string RecordKey = "BIMCAD_WALL";
        public const double DefaultHeight = 3000.0;
        public const double DefaultDoorHeight = 2100.0;
        public const double DefaultWindowHeight = 1200.0;

        public string Id;
        public double Thickness;
        public double Height = DefaultHeight;
        public Point3d Start;
        public Point3d End;
        public readonly List<Opening> Openings = new List<Opening>();

        public WallData(string id, double thickness, Point3d start, Point3d end)
        {
            Id = id;
            Thickness = thickness;
            Start = start;
            End = end;
        }

        public double Length
        {
            get { return Start.DistanceTo(End); }
        }

        public Vector3d Direction
        {
            get
            {
                Vector3d direction = End - Start;
                if (direction.Length < 1e-9)
                    return Vector3d.XAxis;
                return direction.GetNormal();
            }
        }

        public Vector3d Normal
        {
            get
            {
                Vector3d direction = Direction;
                return new Vector3d(-direction.Y, direction.X, 0.0);
            }
        }

        /// <summary>O'q bo'ylab masofa bo'yicha nuqta.</summary>
        public Point3d PointAt(double offset)
        {
            return Start + Direction * offset;
        }

        public Opening FindOpening(string id)
        {
            foreach (Opening opening in Openings)
            {
                if (string.Equals(opening.Id, id, StringComparison.OrdinalIgnoreCase))
                    return opening;
            }

            return null;
        }

        public ResultBuffer ToResultBuffer()
        {
            List<TypedValue> values = new List<TypedValue>
            {
                new TypedValue((int)DxfCode.Text, RecordKey),
                new TypedValue((int)DxfCode.Text, Id),
                new TypedValue((int)DxfCode.Real, Thickness),
                new TypedValue((int)DxfCode.Real, Start.X),
                new TypedValue((int)DxfCode.Real, Start.Y),
                new TypedValue((int)DxfCode.Real, End.X),
                new TypedValue((int)DxfCode.Real, End.Y),
                new TypedValue((int)DxfCode.Real, Height)
            };

            foreach (Opening opening in Openings)
            {
                values.Add(new TypedValue((int)DxfCode.Text, OpeningCode(opening.Kind)));
                values.Add(new TypedValue((int)DxfCode.Text, opening.Id));
                values.Add(new TypedValue((int)DxfCode.Real, opening.Offset));
                values.Add(new TypedValue((int)DxfCode.Real, opening.Width));
                values.Add(new TypedValue((int)DxfCode.Real, OpeningHeight(opening)));
            }

            return new ResultBuffer(values.ToArray());
        }

        public static WallData FromResultBuffer(ResultBuffer data)
        {
            if (data == null)
                return null;

            TypedValue[] values = data.AsArray();
            if (values.Length < 7)
                return null;

            if (!string.Equals(values[0].Value as string, RecordKey, StringComparison.Ordinal))
                return null;

            double thickness = ToDouble(values[2].Value);
            WallData wall = new WallData(
                values[1].Value as string,
                thickness,
                new Point3d(ToDouble(values[3].Value), ToDouble(values[4].Value), 0.0),
                new Point3d(ToDouble(values[5].Value), ToDouble(values[6].Value), 0.0));

            // 0.4.0 formatida balandlik maydoni yo'q edi: u bo'lsa, ochilishlar
            // 5 talik (kod, id, offset, kenglik, balandlik), aks holda 4 talik.
            int index = 7;
            if (values.Length > 7 && values[7].Value is double)
            {
                double height = ToDouble(values[7].Value);
                wall.Height = height > 0.0 ? height : DefaultHeight;
                index = 8;
            }

            int stride = values.Length > index + 4 && values[index + 4].Value is double ? 5 : 4;

            for (int i = index; i + stride - 1 < values.Length; i += stride)
            {
                Opening opening = new Opening
                {
                    Kind = string.Equals(values[i].Value as string, "W", StringComparison.Ordinal)
                        ? OpeningKind.Window
                        : OpeningKind.Door,
                    Id = values[i + 1].Value as string,
                    Offset = ToDouble(values[i + 2].Value),
                    Width = ToDouble(values[i + 3].Value),
                    Height = stride == 5 ? ToDouble(values[i + 4].Value) : 0.0
                };

                if (opening.Height <= 0.0)
                    opening.Height = DefaultOpeningHeight(opening.Kind);

                wall.Openings.Add(opening);
            }

            return wall;
        }

        public static string OpeningCode(OpeningKind kind)
        {
            return kind == OpeningKind.Window ? "W" : "D";
        }

        public static double DefaultOpeningHeight(OpeningKind kind)
        {
            return kind == OpeningKind.Window ? DefaultWindowHeight : DefaultDoorHeight;
        }

        private static double OpeningHeight(Opening opening)
        {
            return opening.Height > 0.0 ? opening.Height : DefaultOpeningHeight(opening.Kind);
        }

        public void WriteTo(Transaction tr, DBObject target)
        {
            if (!target.ExtensionDictionary.IsValid)
                target.CreateExtensionDictionary();

            DBDictionary dictionary = (DBDictionary)tr.GetObject(target.ExtensionDictionary, OpenMode.ForWrite);

            Xrecord record = new Xrecord { Data = ToResultBuffer() };
            if (dictionary.Contains(RecordKey))
                dictionary.Remove(RecordKey);

            dictionary.SetAt(RecordKey, record);
            tr.AddNewlyCreatedDBObject(record, true);
        }

        public static WallData ReadFrom(Transaction tr, DBObject source)
        {
            return FromResultBuffer(ReadRaw(tr, source, RecordKey));
        }

        /// <summary>Obyektdagi Xrecord ma'lumotini o'qiydi (bo'lmasa null).</summary>
        internal static ResultBuffer ReadRaw(Transaction tr, DBObject source, string key)
        {
            try
            {
                if (source == null || !source.ExtensionDictionary.IsValid)
                    return null;

                DBDictionary dictionary = (DBDictionary)tr.GetObject(source.ExtensionDictionary, OpenMode.ForRead);
                if (!dictionary.Contains(key))
                    return null;

                Xrecord record = (Xrecord)tr.GetObject(dictionary.GetAt(key), OpenMode.ForRead);
                return record.Data;
            }
            catch (Exception ex)
            {
                Log.Error("WallData.ReadRaw", ex);
                return null;
            }
        }

        internal static double ToDouble(object value)
        {
            if (value == null)
                return 0.0;
            if (value is double)
                return (double)value;
            if (value is int)
                return (double)(int)value;

            double parsed;
            if (double.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
                return parsed;

            return 0.0;
        }
    }
}
