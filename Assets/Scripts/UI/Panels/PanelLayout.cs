using System.Collections.Generic;
using UnityEngine;

namespace ProjectCook.UI
{
    /// <summary>ตรรกะการจัด panel บนตาราง: วางได้ไหม หาที่ว่างใกล้สุด แทรกที่เส้นแทรก และเปิดช่องข้างกระเป๋า เป็นข้อมูลล้วน เทสได้และบันทึกได้</summary>
    // ตำแหน่งนับเป็นช่อง x ไปขวา y ลงล่าง มีแค่สองแบบที่ panel อื่นขยับ: แทรก กับเปิดช่อง ทั้งสองเลื่อนทุก panel ทางขวาไปพร้อมกันทีเดียว ไม่ดันต่อเป็นทอด
    public sealed class PanelLayout
    {
        private class Entry
        {
            public RectInt Rect;
            public bool Locked;
        }

        private readonly Dictionary<string, Entry> panels = new Dictionary<string, Entry>();

        public int Columns { get; }
        public int Rows { get; }

        public PanelLayout(int columns, int rows)
        {
            Columns = columns;
            Rows = rows;
        }

        public IEnumerable<string> Ids => panels.Keys;

        public bool Contains(string id) => panels.ContainsKey(id);

        public RectInt RectOf(string id) => panels[id].Rect;

        public bool IsLocked(string id) => panels.TryGetValue(id, out Entry entry) && entry.Locked;

        /// <summary>lock กันแค่ผู้เล่นลากหรือย่อขยาย panel ที่ lock ยังเลื่อนตามตอนแทรกและเปิดช่อง</summary>
        public void SetLocked(string id, bool locked)
        {
            if (panels.TryGetValue(id, out Entry entry)) entry.Locked = locked;
        }

        public bool TryAdd(string id, RectInt rect)
        {
            if (panels.ContainsKey(id) || !IsFree(rect)) return false;

            panels[id] = new Entry { Rect = rect };
            return true;
        }

        public void Remove(string id) => panels.Remove(id);

        /// <summary>อยู่ในตารางทั้งหมด และไม่ทับ panel อื่น (ignore = ตัวที่กำลังย้าย)</summary>
        public bool IsFree(RectInt rect, string ignore = null)
        {
            if (rect.xMin < 0 || rect.yMin < 0 || rect.xMax > Columns || rect.yMax > Rows) return false;

            foreach (KeyValuePair<string, Entry> panel in panels)
            {
                if (panel.Key != ignore && panel.Value.Rect.Overlaps(rect)) return false;
            }
            return true;
        }

        public bool TryMove(string id, Vector2Int position) =>
            panels.TryGetValue(id, out Entry entry) && TrySetRect(id, new RectInt(position, entry.Rect.size));

        /// <summary>เปลี่ยนขนาดโดยมุมซ้ายบนอยู่ที่เดิม (ย่อเหลือหัว ขยายกลับ)</summary>
        public bool TryResize(string id, Vector2Int size) =>
            panels.TryGetValue(id, out Entry entry) && TrySetRect(id, new RectInt(entry.Rect.position, size));

        /// <summary>ย้ายและเปลี่ยนขนาดพร้อมกัน (ลากมุมบนหรือมุมซ้าย) ได้เฉพาะเมื่อที่ว่างพอ</summary>
        public bool TrySetRect(string id, RectInt rect)
        {
            if (!panels.TryGetValue(id, out Entry entry) || !IsFree(rect, id)) return false;

            entry.Rect = rect;
            return true;
        }

        /// <summary>ที่ว่างใกล้จุดปล่อยที่สุด หาในช่วงที่เห็นบนจอก่อน ไม่มีค่อยเอาที่แรกทางขวาของจอ</summary>
        public bool TryFindNearestFree(Vector2Int size, Vector2Int from, RangeInt visibleColumns, string ignore, out Vector2Int found)
        {
            found = default;
            float best = float.MaxValue;
            int visibleEnd = visibleColumns.end;
            for (int y = 0; y + size.y <= Rows; y++)
            {
                for (int x = visibleColumns.start; x + size.x <= visibleEnd; x++)
                {
                    var position = new Vector2Int(x, y);
                    float distance = (position - from).sqrMagnitude;
                    if (distance >= best || !IsFree(new RectInt(position, size), ignore)) continue;

                    best = distance;
                    found = position;
                }
            }
            if (best < float.MaxValue) return true;

            for (int x = Mathf.Max(0, visibleEnd - size.x + 1); x + size.x <= Columns; x++)
            {
                for (int y = 0; y + size.y <= Rows; y++)
                {
                    found = new Vector2Int(x, y);
                    if (IsFree(new RectInt(found, size), ignore)) return true;
                }
            }
            return false;
        }

        /// <summary>ตำแหน่งแนวตั้งที่มีขอบ panel อยู่ (เส้นแทรกที่เป็นไปได้) ไม่นับ panel ที่กำลังย้าย</summary>
        public SortedSet<int> Seams(string ignore)
        {
            var seams = new SortedSet<int>();
            foreach (KeyValuePair<string, Entry> panel in panels)
            {
                if (panel.Key == ignore) continue;

                seams.Add(panel.Value.Rect.xMin);
                seams.Add(panel.Value.Rect.xMax);
            }
            return seams;
        }

        /// <summary>แทรก panel ที่เส้นแทรก: ทุก panel ที่เริ่มตั้งแต่เส้นนี้ไปทางขวา (ทุกแถว) เลื่อนขวาเท่าความกว้างของมัน ที่เดิมของ panel ที่ย้ายมาเว้นว่างไว้</summary>
        public bool TryInsertAt(string id, int column, int row)
        {
            if (!panels.TryGetValue(id, out Entry moving)) return false;

            int width = moving.Rect.width;
            List<string> shifted = ShiftRight(column, width, id);
            if (shifted == null) return false;

            var target = new RectInt(new Vector2Int(column, Mathf.Clamp(row, 0, Rows - moving.Rect.height)), moving.Rect.size);
            if (IsFree(target, id))
            {
                moving.Rect = target;
                return true;
            }

            ShiftBack(shifted, width);
            return false;
        }

        /// <summary>เปิดช่องว่างกว้าง width ที่ column ให้ panel ที่กำลังใช้งาน (ตู้ ร้าน สถานี) คืนรายชื่อที่ถูกเลื่อนไว้ปิดช่องทีหลัง null = ที่ไม่พอ</summary>
        public List<string> OpenGap(int column, int width) => ShiftRight(column, width, null);

        /// <summary>ปิดช่องที่ OpenGap เปิดไว้ panel ที่ถูกเลื่อนกลับที่เดิม ถ้าที่เดิมถูกใช้แล้ว ตัวนั้นอยู่ที่ใหม่ต่อ</summary>
        public void CloseGap(List<string> shifted, int width)
        {
            if (shifted != null) ShiftBack(shifted, width);
        }

        private List<string> ShiftRight(int column, int width, string ignore)
        {
            var shifted = new List<string>();
            foreach (KeyValuePair<string, Entry> panel in panels)
            {
                if (panel.Key == ignore || panel.Value.Rect.xMin < column) continue;
                if (panel.Value.Rect.xMax + width > Columns) return null;

                shifted.Add(panel.Key);
            }

            foreach (string id in shifted)
            {
                Entry entry = panels[id];
                entry.Rect = new RectInt(entry.Rect.x + width, entry.Rect.y, entry.Rect.width, entry.Rect.height);
            }
            return shifted;
        }

        // เลื่อนกลับจากซ้ายไปขวา ตัวที่ติดอยู่ทางซ้ายจะได้ว่างก่อนตัวถัดไปถอยเข้ามา
        private void ShiftBack(List<string> shifted, int width)
        {
            shifted.Sort((a, b) => panels.ContainsKey(a) && panels.ContainsKey(b) ? panels[a].Rect.x.CompareTo(panels[b].Rect.x) : 0);
            foreach (string id in shifted)
            {
                if (!panels.TryGetValue(id, out Entry entry)) continue;

                var back = new RectInt(entry.Rect.x - width, entry.Rect.y, entry.Rect.width, entry.Rect.height);
                if (IsFree(back, id)) entry.Rect = back;
            }
        }
    }
}
