using System;
using System.Collections.Generic;
using ProjectCook.Inventory;

namespace ProjectCook.Music
{
    /// <summary>รายการแผ่นที่สะสมได้ ใส่แล้วอยู่ถาวร แผ่นซ้ำใส่ไม่ได้ ไม่จำกัดจำนวน</summary>
    public sealed class DiscCollection
    {
        private readonly List<DiscSO> discs = new List<DiscSO>();

        /// <summary>เรียงตามลำดับที่ใส่ ตัวเล่นเพลงอ่านรายการนี้ตรงๆ แผ่นใหม่จึงเล่นได้ทันที</summary>
        public IReadOnlyList<DiscSO> Discs => discs;

        public event Action Changed;

        public bool Contains(DiscSO disc) => discs.Contains(disc);

        public bool TryAdd(DiscSO disc)
        {
            if (disc == null || Contains(disc)) return false;

            discs.Add(disc);
            Changed?.Invoke();
            return true;
        }

        /// <summary>จำนวนแผ่นใหม่ในที่เก็บที่ใส่เข้ารายการได้ ใบที่ซ้ำกันเองนับเป็นหนึ่ง</summary>
        public int CountNewIn(ItemStorage storage) => FindNewIn(storage).Count;

        /// <summary>ย้ายแผ่นใหม่ทุกใบจากที่เก็บเข้ารายการ คืนจำนวนที่ใส่ได้ ใบซ้ำอยู่ที่เดิม</summary>
        public int TakeNewFrom(ItemStorage storage)
        {
            int taken = 0;
            foreach (InventoryItem item in FindNewIn(storage))
            {
                if (!storage.Remove(item)) continue;

                TryAdd((DiscSO)item.Definition);
                taken++;
            }
            return taken;
        }

        private List<InventoryItem> FindNewIn(ItemStorage storage)
        {
            var found = new List<InventoryItem>();
            var seen = new HashSet<DiscSO>(discs);
            foreach (ItemGrid grid in storage.Grids)
            {
                foreach (InventoryItem item in grid.Items)
                {
                    if (item.Definition is DiscSO disc && seen.Add(disc)) found.Add(item);
                }
            }
            return found;
        }
    }
}
