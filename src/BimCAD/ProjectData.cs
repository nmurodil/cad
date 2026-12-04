using System;
using Autodesk.AutoCAD.DatabaseServices;

namespace BimCAD
{
    /// <summary>Chizma bilan birga saqlanadigan loyiha sarlavha ma'lumotlari.</summary>
    internal sealed class ProjectData
    {
        private const string DictName = "BIMCAD_PROJECT";

        public string ProjectName = string.Empty;
        public string ProjectCode = string.Empty;
        public string Client = string.Empty;
        public string Designer = string.Empty;
        public string Date = string.Empty;
        public string Scale = "1:100";

        public static ProjectData Load(Database db)
        {
            ProjectData data = new ProjectData();

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                DBDictionary nod = (DBDictionary)tr.GetObject(db.NamedObjectsDictionaryId, OpenMode.ForRead);
                if (nod.Contains(DictName))
                {
                    DBDictionary dict = (DBDictionary)tr.GetObject(nod.GetAt(DictName), OpenMode.ForRead);
                    data.ProjectName = ReadValue(tr, dict, "NAME", data.ProjectName);
                    data.ProjectCode = ReadValue(tr, dict, "CODE", data.ProjectCode);
                    data.Client = ReadValue(tr, dict, "CLIENT", data.Client);
                    data.Designer = ReadValue(tr, dict, "DESIGNER", data.Designer);
                    data.Date = ReadValue(tr, dict, "DATE", data.Date);
                    data.Scale = ReadValue(tr, dict, "SCALE", data.Scale);
                }

                tr.Commit();
            }

            return data;
        }

        public static void Save(Database db, ProjectData data)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                DBDictionary nod = (DBDictionary)tr.GetObject(db.NamedObjectsDictionaryId, OpenMode.ForRead);
                DBDictionary dict;

                if (nod.Contains(DictName))
                {
                    dict = (DBDictionary)tr.GetObject(nod.GetAt(DictName), OpenMode.ForWrite);
                }
                else
                {
                    nod.UpgradeOpen();
                    dict = new DBDictionary();
                    nod.SetAt(DictName, dict);
                    tr.AddNewlyCreatedDBObject(dict, true);
                }

                WriteValue(tr, dict, "NAME", data.ProjectName);
                WriteValue(tr, dict, "CODE", data.ProjectCode);
                WriteValue(tr, dict, "CLIENT", data.Client);
                WriteValue(tr, dict, "DESIGNER", data.Designer);
                WriteValue(tr, dict, "DATE", data.Date);
                WriteValue(tr, dict, "SCALE", data.Scale);

                tr.Commit();
            }

            try
            {
                DatabaseSummaryInfoBuilder info = new DatabaseSummaryInfoBuilder(db.SummaryInfo);
                info.Title = data.ProjectName;
                info.Subject = data.ProjectCode;
                info.Author = data.Designer;
                info.Keywords = "BimCAD";
                db.SummaryInfo = info.ToDatabaseSummaryInfo();
            }
            catch (Exception ex)
            {
                Log.Error("SummaryInfo", ex);
            }
        }

        private static string ReadValue(Transaction tr, DBDictionary dict, string key, string fallback)
        {
            if (!dict.Contains(key))
                return fallback;

            Xrecord record = tr.GetObject(dict.GetAt(key), OpenMode.ForRead) as Xrecord;
            if (record == null || record.Data == null)
                return fallback;

            foreach (TypedValue value in record.Data)
            {
                if (value.Value != null)
                    return value.Value.ToString();
            }

            return fallback;
        }

        private static void WriteValue(Transaction tr, DBDictionary dict, string key, string value)
        {
            Xrecord record;
            if (dict.Contains(key))
            {
                record = (Xrecord)tr.GetObject(dict.GetAt(key), OpenMode.ForWrite);
            }
            else
            {
                record = new Xrecord();
                dict.SetAt(key, record);
                tr.AddNewlyCreatedDBObject(record, true);
            }

            record.Data = new ResultBuffer(new TypedValue((int)DxfCode.Text, value ?? string.Empty));
        }
    }
}
