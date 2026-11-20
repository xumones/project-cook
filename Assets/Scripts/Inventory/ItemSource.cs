using ProjectCook.Items;

namespace ProjectCook.Inventory
{
    public enum ItemSourceKind
    {
        Storage,
        Hand,
        WornBag
    }

    /// <summary>ของที่ผู้เล่นกำลังสั่งอยู่ที่ไหน: ในที่เก็บ ในมือข้างใด หรือกระเป๋าที่สวมอยู่</summary>
    // ของในมือกับกระเป๋าที่สวมไม่ได้อยู่ในตาราง Item จึงเป็นห่อที่สร้างใหม่ไว้บอกขนาดในตารางเท่านั้น
    public readonly struct ItemSource
    {
        public readonly ItemSourceKind Kind;

        /// <summary>ที่เก็บต้นทาง มีเฉพาะ Kind == Storage</summary>
        public readonly ItemStorage Storage;

        /// <summary>null ได้เฉพาะของในมือที่ยังไม่ได้ตั้ง Definition</summary>
        public readonly InventoryItem Item;

        /// <summary>มือต้นทาง ใช้เฉพาะ Kind == Hand</summary>
        public readonly HandSide Hand;

        private ItemSource(ItemSourceKind kind, ItemStorage storage, InventoryItem item, HandSide hand)
        {
            Kind = kind;
            Storage = storage;
            Item = item;
            Hand = hand;
        }

        public ItemDefinitionSO Definition => Item?.Definition;

        public static ItemSource InStorage(ItemStorage storage, InventoryItem item) =>
            new ItemSource(ItemSourceKind.Storage, storage, item, default);

        public static ItemSource InHand(HandSide side, InventoryItem held) =>
            new ItemSource(ItemSourceKind.Hand, null, held, side);

        public static ItemSource Worn(InventoryItem bag) =>
            new ItemSource(ItemSourceKind.WornBag, null, bag, default);
    }
}
