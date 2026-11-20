using System;
using System.Collections.Generic;
using UnityEngine;
using ProjectCook.Items;

namespace ProjectCook.Inventory
{
    public enum ItemVerb
    {
        Hold,
        Store,
        WearBag,
        Drop
    }

    /// <summary>ตัวเลือกหนึ่งข้อในเมนูของไอเทม: ชนิดคำสั่ง (เมนูแปลงเป็นข้อความเอง) กับสิ่งที่ทำเมื่อเลือก</summary>
    public readonly struct ItemOption
    {
        public readonly ItemVerb Verb;
        public readonly Action Run;

        public ItemOption(ItemVerb verb, Action run)
        {
            Verb = verb;
            Run = run;
        }
    }

    /// <summary>คำสั่งทุกอย่างที่ผู้เล่นสั่งกับของได้ แต่ละคำสั่งมีคู่ "ทำได้ไหม" กับ "ลงมือ" การลาก เมนูคลิกขวา และปุ่มลัดในอนาคตเรียกชุดเดียวกันนี้</summary>
    // ตัดสินแค่ว่าของจากที่ไหนต้องใช้กลไกตัวไหน กลไกจริงอยู่ใน PlayerItemTransfer
    // "ทำได้ไหม" เช็คกฎ ไม่ได้เช็คที่ว่างทุกกรณี "ลงมือ" จึงยังล้มได้และคืน false โดยไม่มีอะไรเปลี่ยน
    public class ItemActions
    {
        private readonly PlayerInventory inventory;
        private readonly EquipmentManager equipment;
        private readonly PlayerItemTransfer transfer;

        public ItemActions(PlayerInventory inventory, EquipmentManager equipment, PlayerItemTransfer transfer)
        {
            this.inventory = inventory;
            this.equipment = equipment;
            this.transfer = transfer;
        }

        /// <summary>ถือ: จากที่เก็บขึ้นมือที่ระบุ (มือไม่ว่าง = สลับกับของในมือ) หรือย้ายจากอีกมือ</summary>
        public bool CanHold(ItemSource source, HandSide side)
        {
            switch (source.Kind)
            {
                case ItemSourceKind.Hand:
                    return source.Hand != side;
                case ItemSourceKind.Storage:
                    return source.Definition.IsHoldable && source.Storage.CanRelease(source.Item) && CanMakeRoomIn(source, side);
                default:
                    return false;
            }
        }

        public bool Hold(ItemSource source, HandSide side)
        {
            if (!CanHold(source, side)) return false;

            if (source.Kind == ItemSourceKind.Hand)
            {
                equipment.SwapHands();
                return true;
            }
            return transfer.TakeIntoHand(source.Storage, source.Item, side);
        }

        /// <summary>เก็บเข้าที่เก็บตรงช่องที่ระบุ (ปลายทางของการลาก)</summary>
        public bool CanStoreAt(ItemSource source, ItemStorage to, ItemGrid grid, Vector2Int position, bool rotated)
        {
            if (source.Item == null || !to.Owns(grid) || !grid.CanPlace(source.Item, position, rotated)) return false;

            switch (source.Kind)
            {
                case ItemSourceKind.Storage:
                    return ItemStorage.CanMove(source.Item, source.Storage, to);
                case ItemSourceKind.Hand:
                    return to.CanAcceptFromHand(source.Item);
                default:
                    return false;
            }
        }

        public bool StoreAt(ItemSource source, ItemStorage to, ItemGrid grid, Vector2Int position, bool rotated)
        {
            if (!CanStoreAt(source, to, grid, position, rotated)) return false;

            return source.Kind == ItemSourceKind.Hand
                ? transfer.StoreFromHand(source.Hand, to, grid, position, rotated)
                : ItemStorage.TryMove(source.Item, source.Storage, to, grid, position, rotated);
        }

        /// <summary>เก็บเข้ากระเป๋าผู้เล่นที่ว่างแรก (ของในมือ หรือของในที่เก็บอื่นเช่นตู้เย็น)</summary>
        public bool CanStore(ItemSource source)
        {
            if (source.Item == null) return false;

            switch (source.Kind)
            {
                case ItemSourceKind.Storage:
                    return source.Storage != inventory.Storage && ItemStorage.CanMove(source.Item, source.Storage, inventory.Storage);
                case ItemSourceKind.Hand:
                    return inventory.Storage.CanAcceptFromHand(source.Item);
                default:
                    return false;
            }
        }

        public bool Store(ItemSource source)
        {
            if (!CanStore(source)) return false;

            return source.Kind == ItemSourceKind.Hand
                ? transfer.StoreFromHand(source.Hand, inventory.Storage)
                : ItemStorage.TryTransfer(source.Item, source.Storage, inventory.Storage);
        }

        public bool CanWearBag(ItemSource source) =>
            source.Kind == ItemSourceKind.Storage && transfer.CanWearFromStorage(source.Storage, source.Item);

        public bool WearBag(ItemSource source) =>
            CanWearBag(source) && transfer.TryWearFromStorage(source.Storage, source.Item);

        public bool CanDrop(ItemSource source)
        {
            switch (source.Kind)
            {
                case ItemSourceKind.Storage:
                    return source.Definition.Prefab != null && source.Storage.CanRelease(source.Item);
                case ItemSourceKind.Hand:
                    return equipment.GetHeld(source.Hand) != null;
                default:
                    return inventory.WornBag != null;
            }
        }

        public bool Drop(ItemSource source)
        {
            if (!CanDrop(source)) return false;

            switch (source.Kind)
            {
                case ItemSourceKind.Storage:
                    return transfer.DropFromStorage(source.Storage, source.Item);
                case ItemSourceKind.Hand:
                    return transfer.DropFromHand(source.Hand);
                default:
                    return transfer.DropBag();
            }
        }

        /// <summary>วางลงจุดวาง (ปลายทางของการลากบนเครื่องหมาย) ของจริงลงฉากตรงที่จุดบอก</summary>
        public bool CanPlace(ItemSource source, PlacementPoint point)
        {
            if (point == null || source.Definition == null) return false;

            switch (source.Kind)
            {
                case ItemSourceKind.Storage:
                    return source.Definition.Prefab != null && source.Storage.CanRelease(source.Item) && point.CanPlace(source.Definition);
                case ItemSourceKind.Hand:
                    return equipment.GetHeld(source.Hand) != null && point.CanPlace(source.Definition);
                default:
                    return false;
            }
        }

        public bool Place(ItemSource source, PlacementPoint point)
        {
            if (!CanPlace(source, point)) return false;

            return source.Kind == ItemSourceKind.Hand
                ? transfer.PlaceFromHand(source.Hand, point)
                : transfer.PlaceFromStorage(source.Storage, source.Item, point);
        }

        /// <summary>ตัวเลือกที่ทำได้ตอนนี้เท่านั้น ของที่ยังทำไม่ได้ซ่อนไปเลย ไม่แสดงเป็นสีจาง</summary>
        public void CollectOptions(ItemSource source, List<ItemOption> into)
        {
            into.Clear();

            // เมนูถือเข้ามือที่ว่างเท่านั้น การสลับกับของในมือทำด้วยการลาก
            if (source.Kind == ItemSourceKind.Storage && equipment.TryGetFreeHand(out HandSide free) && CanHold(source, free))
            {
                into.Add(new ItemOption(ItemVerb.Hold, () => Hold(source, free)));
            }
            if (CanStore(source)) into.Add(new ItemOption(ItemVerb.Store, () => Store(source)));
            if (CanWearBag(source)) into.Add(new ItemOption(ItemVerb.WearBag, () => WearBag(source)));
            if (CanDrop(source)) into.Add(new ItemOption(ItemVerb.Drop, () => Drop(source)));
        }

        // มือว่างและถือได้ หรือของในมือเข้าไปแทนที่ในที่เก็บต้นทางได้
        private bool CanMakeRoomIn(ItemSource source, HandSide side)
        {
            EquippableItem held = equipment.GetHeld(side);
            if (held == null) return equipment.CanSpawnInHand(source.Definition, side);

            Item heldItem = held.GetComponent<Item>();
            return heldItem.Definition != null && source.Storage.CanAcceptFromHand(new InventoryItem(heldItem.Instance));
        }
    }
}
