using System.Collections.Generic;

namespace ProjectCook.AI
{
    public readonly struct HistoryEntry
    {
        public readonly float Time;
        public readonly string Text;

        public HistoryEntry(float time, string text)
        {
            Time = time;
            Text = text;
        }
    }

    /// <summary>เหตุการณ์ล่าสุดของตัวละคร (เลือกเป้าหมาย ทำพลาด ลืม คุยกับผู้เล่น) เก็บไว้ไม่กี่รายการสำหรับหน้า debug</summary>
    public class AgentHistory
    {
        private readonly HistoryEntry[] entries;
        private int next;
        private int count;

        public AgentHistory(int capacity)
        {
            entries = new HistoryEntry[capacity];
        }

        public void Record(float time, string text)
        {
            entries[next] = new HistoryEntry(time, text);
            next = (next + 1) % entries.Length;
            if (count < entries.Length) count++;
        }

        /// <summary>ใส่รายการใหม่สุดก่อน</summary>
        public void CopyTo(List<HistoryEntry> result)
        {
            result.Clear();
            for (int i = 1; i <= count; i++)
            {
                result.Add(entries[(next - i + entries.Length) % entries.Length]);
            }
        }
    }
}
