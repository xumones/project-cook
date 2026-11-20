using System.Collections.Generic;
using UnityEngine;
using ProjectCook.Core;
using ProjectCook.Items;

namespace ProjectCook.Inventory
{
    /// <summary>จุดเดียวที่ย้ายของระหว่างฉากกับตัวผู้เล่น: หยิบ (เก็บ สวมกระเป๋า ถือ) ทิ้งลงฉาก และย้ายระหว่างมือกับที่เก็บ</summary>
    // ตัวตนของไอเทม (ItemInstance) เป็นตัวเดิมตลอดทาง ข้ามระหว่างวัตถุในฉากกับข้อมูลในที่เก็บผ่าน Item.Capture กับ Spawn ในไฟล์นี้เท่านั้น
    // UI ไม่เรียกไฟล์นี้ตรง ให้เรียกผ่าน Actions ซึ่งตัดสินว่าของจากที่ไหนต้องใช้กลไกตัวไหน
    public class PlayerItemTransfer : SceneSingleton<PlayerItemTransfer>, IPickUpHandler
    {
        [Header("References")]
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private EquipmentManager equipment;

        [Tooltip("ตัวผู้เล่น (ที่มี CharacterController) จุดเกิดของที่ทิ้งวัดจากตรงนี้")]
        [SerializeField] private Transform body;

        [Tooltip("กล้องมุมมองของผู้เล่น ของที่ทิ้งพุ่งไปทางที่กล้องหันแค่แนวนอน ตัวผู้เล่นไม่ได้หมุนตามมุมมอง จึงใช้ทิศของตัวไม่ได้")]
        [SerializeField] private Transform view;

        [Header("Dropping")]
        [Tooltip("ความสูงจากเท้าที่ของที่ทิ้งเกิด (เมตร) ราวระดับอก")]
        [SerializeField] private float dropHeight = 1.1f;

        [Tooltip("ระยะยื่นไปข้างหน้าจากกลางตัวที่ของเกิด (เมตร) ถ้ามีผนังใกล้กว่านี้จะเกิดชิดตัวแทน")]
        [SerializeField] private float dropReach = 0.4f;

        [Tooltip("ความเร็วไปข้างหน้าตอนโยน (เมตร/วินาที)")]
        [SerializeField] private float dropPush = 2.5f;

        [Tooltip("ความเร็วขึ้นข้างบนตอนโยน (เมตร/วินาที) ให้ของลอยเป็นโค้งพอให้เห็นว่าถูกโยนออกไป")]
        [SerializeField] private float dropLift = 1f;

        [Tooltip("ความเร็วสูงสุด (เมตร/วินาที) ที่ฟิสิกส์ใช้ดันของที่ทับสิ่งอื่นให้แยกออก ยิ่งต่ำยิ่งค่อยๆ ไหลออกแทนการดีดกระเด็น")]
        [SerializeField] private float maxDepenetrationVelocity = 2f;

        public ItemActions Actions { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            if (Instance != this) return;

            if (inventory == null || equipment == null || body == null || view == null)
            {
                Debug.LogError("[PlayerItemTransfer] ยังไม่ได้ตั้ง Inventory, Equipment, Body หรือ View หยิบและทิ้งของจะไม่ทำงาน", this);
            }
            Actions = new ItemActions(inventory, equipment, this);
        }

        public bool TryPickUp(Collider target)
        {
            Item item = target.GetComponentInParent<Item>();
            if (item == null || !TryTake(target)) return false;

            MessageBus<ItemCollected>.Publish(new ItemCollected(item.Instance));
            return true;
        }

        // เข้ากระเป๋าก่อน เต็มแล้วจึงถือ ของที่เป็นได้ทั้งสองแบบจะไม่ถูกบังคับให้ถือตั้งแต่กระเป๋ายังว่าง
        private bool TryTake(Collider target)
        {
            StorableItem storable = target.GetComponentInParent<StorableItem>();
            bool bagFull = false;
            if (storable != null && TryStore(storable, out bagFull)) return true;

            BagItem bag = target.GetComponentInParent<BagItem>();
            if (bag != null) return TryWearBag(bag);

            EquippableItem equippable = target.GetComponentInParent<EquippableItem>();
            if (equippable != null) return equipment.TryEquip(equippable);

            if (bagFull) DevLog.Refused(this, $"เก็บ {storable.name}", "กระเป๋าเต็ม");
            return false;
        }

        /// <summary>เอาของออกจากที่เก็บใดก็ได้ (ตัวผู้เล่น ตู้เย็น) ทิ้งลงฉากตรงตัวผู้เล่น</summary>
        public bool DropFromStorage(ItemStorage storage, InventoryItem item)
        {
            if (!HasPrefab(item.Definition) || !storage.Remove(item)) return false;

            Throw(Spawn(item.Instance, DropPose()));
            return true;
        }

        /// <summary>ถอดกระเป๋าที่สวมอยู่ทิ้งลงฉาก ของข้างในติดไปกับกระเป๋า</summary>
        public bool DropBag()
        {
            ItemInstance bag = inventory.WornBag;
            if (bag == null || !HasPrefab(bag.Definition)) return false;

            List<ItemGrid> contents = inventory.TakeOffBag();
            GameObject spawned = Spawn(bag, DropPose());
            spawned.GetComponent<BagItem>().PutGrids(contents);
            Throw(spawned);
            return true;
        }

        public bool DropFromHand(HandSide side)
        {
            EquippableItem held = equipment.GetHeld(side);
            Pose pose = DropPose();
            if (held == null || !equipment.Release(held, pose.position, pose.rotation)) return false;

            Throw(held.gameObject);
            return true;
        }

        /// <summary>เอาของออกจากที่เก็บวางลงจุดวาง ของจริงเกิดตรงที่จุดบอก</summary>
        public bool PlaceFromStorage(ItemStorage storage, InventoryItem item, PlacementPoint point)
        {
            if (!point.CanPlace(item.Definition) || !HasPrefab(item.Definition) || !storage.Remove(item)) return false;

            Settle(Spawn(item.Instance, point.GetPlacePose()));
            return true;
        }

        public bool PlaceFromHand(HandSide side, PlacementPoint point)
        {
            EquippableItem held = equipment.GetHeld(side);
            if (held == null || !point.CanPlace(held.GetComponent<Item>().Definition)) return false;

            Pose pose = point.GetPlacePose();
            if (!equipment.Release(held, pose.position, pose.rotation)) return false;

            Settle(held.gameObject);
            return true;
        }

        /// <summary>กระเป๋าในที่เก็บชิ้นนี้สวมได้ไหม (ยังไม่ได้สวมใบไหน และที่เก็บยอมให้เอาออก เช่น ร้านต้องมีเงินพอ)</summary>
        public bool CanWearFromStorage(ItemStorage storage, InventoryItem item) =>
            item.Definition is BagDefinitionSO && inventory.WornBag == null && storage.CanRelease(item);

        /// <summary>สวมกระเป๋าที่อยู่ในที่เก็บ กระเป๋าในที่เก็บข้างในว่างเสมอ จึงสร้างช่องใหม่ตามแบบ</summary>
        public bool TryWearFromStorage(ItemStorage storage, InventoryItem item)
        {
            if (!CanWearFromStorage(storage, item) || !storage.Remove(item)) return false;

            var bag = (BagDefinitionSO)item.Definition;
            inventory.WearBag(item.Instance, ItemGrid.FromLayouts(bag.Compartments));
            return true;
        }

        /// <summary>เอาของจากที่เก็บขึ้นมือ ถ้ามือนั้นถือของอยู่ ของในมือเข้าไปแทนที่ในที่เก็บนั้น (ใช้ช่องที่ของชิ้นใหม่เพิ่งออกมา) ไม่มีที่ = ไม่ทำอะไร</summary>
        public bool TakeIntoHand(ItemStorage storage, InventoryItem item, HandSide side)
        {
            if (!item.Definition.IsHoldable || !storage.CanRelease(item)) return false;

            EquippableItem held = equipment.GetHeld(side);
            if (held == null)
            {
                if (!equipment.CanSpawnInHand(item.Definition, side) || !storage.Remove(item)) return false;
                return equipment.TrySpawnInHand(item.Instance, side);
            }

            Item heldItem = held.GetComponent<Item>();
            if (heldItem.Definition == null) return false;

            var stored = new InventoryItem(heldItem.Instance);
            if (!storage.CanAcceptFromHand(stored)) return false;

            // จดตอนยังถืออยู่ ของข้างในยังถูกยึดกับภาชนะ
            heldItem.Capture();
            if (!storage.TryReplace(item, stored)) return false;

            equipment.RemoveHeld(held);
            heldItem.Despawn();
            if (!equipment.TrySpawnInHand(item.Instance, side)) GiveBack(item.Instance);
            return true;
        }

        /// <summary>ย้ายของในมือเข้าที่เก็บตรงช่องที่ระบุ</summary>
        public bool StoreFromHand(HandSide side, ItemStorage storage, ItemGrid grid, Vector2Int position, bool rotated) =>
            StoreFromHand(side, storage, stored => grid.CanPlace(stored, position, rotated), stored => storage.TryPlace(stored, grid, position, rotated));

        /// <summary>ย้ายของในมือเข้าที่ว่างแรกของที่เก็บ</summary>
        public bool StoreFromHand(HandSide side, ItemStorage storage) =>
            StoreFromHand(side, storage, null, storage.TryAdd);

        // ของกลายเป็นข้อมูลพร้อมของข้างใน แล้ววัตถุถูกเก็บออกจากฉาก
        private bool StoreFromHand(HandSide side, ItemStorage storage, System.Predicate<InventoryItem> fits, System.Predicate<InventoryItem> place)
        {
            EquippableItem held = equipment.GetHeld(side);
            if (held == null) return false;

            Item item = held.GetComponent<Item>();
            if (item.Definition == null) return false;

            var stored = new InventoryItem(item.Instance);
            if (!storage.CanAcceptFromHand(stored) || (fits != null && !fits(stored))) return false;

            // จดตอนยังถืออยู่ ของข้างในยังถูกยึดกับภาชนะ ถ้าวางลงก่อน ฟิสิกส์อาจพาของหลุดออกจากรายการ
            item.Capture();
            if (!place(stored)) return false;

            equipment.RemoveHeld(held);
            item.Despawn();
            return true;
        }

        /// <summary>คืนไอเทมที่เป็นข้อมูลให้ผู้เล่น: เข้ากระเป๋าถ้าเก็บได้ ไม่งั้นเข้ามือที่ว่าง ไม่งั้นตกลงตรงตัวผู้เล่น</summary>
        public void GiveBack(ItemInstance instance)
        {
            if (instance.Definition.IsStorable && inventory.Storage.TryAdd(new InventoryItem(instance))) return;
            if (equipment.TryGetFreeHand(out HandSide side) && equipment.TrySpawnInHand(instance, side)) return;
            if (HasPrefab(instance.Definition)) Throw(Spawn(instance, DropPose()));
        }

        // bagFull = ล้มเพราะกระเป๋าเต็มเท่านั้น เหตุอื่น log ในนี้แล้ว
        private bool TryStore(StorableItem storable, out bool bagFull)
        {
            bagFull = false;
            Item item = storable.GetComponent<Item>();
            if (item.Definition == null)
            {
                Debug.LogWarning($"[PlayerItemTransfer] {storable.name} ยังไม่ได้ตั้ง Definition ของ Item เก็บไม่ได้", storable);
                return false;
            }

            // ของข้างในที่ภาชนะไม่ได้จดเอง (อาหารในกระทะ) จะหายไปกับภาชนะตอนกลายเป็นข้อมูล
            IItemContents contents = storable.GetComponentInChildren<IItemContents>();
            if (contents != null && contents.HasContents)
            {
                DevLog.Refused(this, $"เก็บ {item.Definition.ItemId}", "มีของอยู่ข้างใน ต้องเทออกก่อน");
                return false;
            }

            if (!inventory.Storage.TryAdd(new InventoryItem(item.Capture())))
            {
                bagFull = true;
                return false;
            }

            item.Despawn();
            return true;
        }

        private bool TryWearBag(BagItem bag)
        {
            // เช็คก่อนรับตาราง ไม่งั้นของในกระเป๋าใบนี้จะหลุดมือไปโดยไม่ได้สวม
            if (inventory.WornBag != null)
            {
                DevLog.Refused(this, $"สวม {bag.name}", "สวมกระเป๋าใบอื่นอยู่ ต้องถอดก่อน");
                return false;
            }

            if (bag.Definition == null)
            {
                Debug.LogWarning($"[PlayerItemTransfer] {bag.name} ต้องตั้ง Definition ของ Item เป็น BagDefinitionSO", bag);
                return false;
            }

            // เอาตารางออกก่อนจดสถานะ ตัวตนของกระเป๋าที่สวมจะได้ไม่พกสำเนาของข้างในที่ PlayerInventory ดูแลอยู่แล้ว
            List<ItemGrid> contents = bag.TakeGrids();
            Item item = bag.GetComponent<Item>();
            inventory.WearBag(item.Capture(), contents);
            item.Despawn();
            return true;
        }

        private static GameObject Spawn(ItemInstance instance, Pose pose) =>
            Item.Spawn(instance, pose.position, pose.rotation).gameObject;

        // ทิศหน้าของมุมมองแค่แนวนอน ก้มมองพื้นสุดจน forward ชี้ลงตรงๆ ให้ใช้ up ของกล้องซึ่งตอนนั้นชี้ไปข้างหน้าแทน
        private Vector3 DropForward()
        {
            Vector3 forward = Vector3.ProjectOnPlane(view.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.ProjectOnPlane(view.up, Vector3.up);
            return forward.normalized;
        }

        // เกิดหน้าตัวผู้เล่นเล็กน้อยให้เห็นตอนโยน ถ้ามีผนังขวางให้ถอยเข้าหาตัว ของที่เกิดซ้อนในผนังฟิสิกส์ดันออกไม่ได้แน่นอน
        // ตัวผู้เล่นไม่ชนของที่วางอยู่แล้ว (ดู GameLayers) เกิดซ้อนตัวผู้เล่นจึงไม่เป็นไร
        private Pose DropPose()
        {
            Vector3 forward = DropForward();
            Vector3 centre = body.position + Vector3.up * dropHeight;
            float reach = Physics.Raycast(centre, forward, out RaycastHit hit, dropReach + 0.15f, ~GameLayers.PlayerAndHeldMask, QueryTriggerInteraction.Ignore)
                ? Mathf.Max(hit.distance - 0.15f, 0f)
                : dropReach;
            return new Pose(centre + forward * reach, Quaternion.LookRotation(forward, Vector3.up));
        }

        // ปล่อยให้ฟิสิกส์พาไปเองเหมือนโยนเบาๆ ไม่คำนวณจุดตก
        private void Throw(GameObject dropped) => SetVelocity(dropped, DropForward() * dropPush + Vector3.up * dropLift);

        // ของที่วางลงจุดเริ่มนิ่ง ให้ตกลงตรงที่จุดบอก
        private void Settle(GameObject placed) => SetVelocity(placed, Vector3.zero);

        // กันพลาดชั้นสอง: ถ้าเกิดทับอะไรอยู่นิดหน่อย ให้ค่อยๆ ไหลออกแทนการดีดกระเด็น
        private void SetVelocity(GameObject placed, Vector3 velocity)
        {
            foreach (Rigidbody rigidbody in placed.GetComponentsInChildren<Rigidbody>())
            {
                rigidbody.maxDepenetrationVelocity = maxDepenetrationVelocity;
                if (!rigidbody.isKinematic) rigidbody.linearVelocity = velocity;
            }
        }

        private static bool HasPrefab(ItemDefinitionSO definition)
        {
            if (definition.Prefab != null) return true;

            Debug.LogWarning($"[PlayerItemTransfer] {definition.ItemId} ยังไม่ได้ตั้ง Prefab ทิ้งลงฉากไม่ได้", definition);
            return false;
        }
    }
}
