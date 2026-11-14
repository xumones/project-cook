namespace ProjectCook.Cooking
{
    /// <summary>ด้านของวัตถุดิบที่แตะกระทะ</summary>
    public enum CookingSide
    {
        /// <summary>สุกรอบตัวพร้อมกัน ของชิ้นเล็ก เช่น นักเก็ต</summary>
        Omni,

        /// <summary>ด้านล่างของโมเดลแตะกระทะ (วางตามท่าปกติ)</summary>
        SideA,

        /// <summary>ด้านบนของโมเดลแตะกระทะ (ถูกพลิกแล้ว)</summary>
        SideB
    }
}
