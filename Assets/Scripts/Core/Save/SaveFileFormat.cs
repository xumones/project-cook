using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectCook.Core
{
    /// <summary>รูปแบบไฟล์ save: รวมข้อมูลของทุกระบบเป็น JSON ก้อนเดียวและอ่านกลับ แยกจาก SaveService จึงเทสได้โดยไม่ต้องมีไฟล์จริง</summary>
    public static class SaveFileFormat
    {
        [Serializable]
        private class SaveFile
        {
            public int version;
            public List<Section> sections = new List<Section>();
        }

        [Serializable]
        private class Section
        {
            public string key;
            public string data;
        }

        public static string Write(int version, IReadOnlyDictionary<string, string> sections)
        {
            var file = new SaveFile { version = version };
            foreach (KeyValuePair<string, string> section in sections)
            {
                file.sections.Add(new Section { key = section.Key, data = section.Value });
            }
            return JsonUtility.ToJson(file);
        }

        /// <summary>อ่านข้อความจากไฟล์ save false = อ่านไม่ได้หรือเวอร์ชันไม่ตรง โดย problem บอกเหตุผล</summary>
        public static bool TryRead(string json, int version, out Dictionary<string, string> sections, out string problem)
        {
            sections = new Dictionary<string, string>();

            SaveFile file;
            try
            {
                file = JsonUtility.FromJson<SaveFile>(json);
            }
            catch (ArgumentException e)
            {
                problem = "JSON เสีย: " + e.Message;
                return false;
            }

            if (file == null)
            {
                problem = "ไฟล์ว่าง";
                return false;
            }

            if (file.version != version)
            {
                problem = $"เวอร์ชัน {file.version} ไม่ตรงกับ {version}";
                return false;
            }

            if (file.sections != null)
            {
                foreach (Section section in file.sections)
                {
                    if (!string.IsNullOrEmpty(section.key)) sections[section.key] = section.data;
                }
            }

            problem = null;
            return true;
        }
    }
}
