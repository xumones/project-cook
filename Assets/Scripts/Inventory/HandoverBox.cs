using System;
using System.Collections.Generic;
using UnityEngine;
using ProjectCook.Items;

namespace ProjectCook.Inventory
{
    /// <summary>กล่องให้ของ: ผู้เล่นใส่ของอะไรก็ได้ (รวมของในมือ) แล้วกดยืนยัน ปิดโดยไม่ยืนยัน = ของกลับไปหาผู้เล่น</summary>
    [DisallowMultipleComponent]
    public class HandoverBox : MonoBehaviour, IStorageRules
    {
        [Tooltip("ชื่อบนหัวหน้าต่าง")]
        [SerializeField] private string title = "GIVE";

        [Tooltip("prefab ของ panel กล่องให้ของ ต้องมี PanelConfirmButton ไว้กดให้ ว่าง = panel ตั้งต้นของหน้าจอกระเป๋า")]
        [SerializeField] private GameObject panelPrefab;

        [SerializeField] private CompartmentLayout[] compartments =
        {
            new CompartmentLayout { size = new Vector2Int(4, 4) }
        };

        private ItemStorage storage;
        private Action<List<ItemInstance>> confirmed;
        private Action closed;

        private void Awake()
        {
            storage = new ItemStorage(ItemGrid.FromLayouts(compartments), this);
        }

        /// <summary>เปิดกล่องคู่กับกระเป๋าผู้เล่น กดยืนยันแล้ว onConfirmed ได้ของทั้งหมดในกล่อง onClosed ถูกเรียกเสมอหลังหน้าต่างปิด</summary>
        public void Open(Action<List<ItemInstance>> onConfirmed, Action onClosed)
        {
            confirmed = onConfirmed;
            closed = onClosed;
            storage.RequestOpen(title, Confirm, Close, panelPrefab);
        }

        private void Confirm() => confirmed?.Invoke(TakeAll());

        // ยืนยันแล้วกล่องว่าง ที่เหลือคือของที่ผู้เล่นใส่แล้วเปลี่ยนใจ ต้องเรียก closed เสมอ ไม่งั้นเกมค้างอยู่ในโหมดกระเป๋า
        private void Close()
        {
            List<ItemInstance> items = TakeAll();
            PlayerItemTransfer transfer = PlayerItemTransfer.Instance;
            if (transfer != null)
            {
                foreach (ItemInstance item in items) transfer.GiveBack(item);
            }
            else if (items.Count > 0)
            {
                Debug.LogError($"[HandoverBox] ไม่พบ PlayerItemTransfer ของ {items.Count} ชิ้นคืนผู้เล่นไม่ได้และหายไป", this);
            }

            Action onClosed = closed;
            confirmed = null;
            closed = null;
            onClosed?.Invoke();
        }

        private List<ItemInstance> TakeAll()
        {
            var items = new List<ItemInstance>();
            foreach (ItemGrid grid in storage.Grids)
            {
                foreach (InventoryItem item in grid.Items) items.Add(item.Instance);
            }
            storage.Clear();
            return items;
        }

        public bool CanRelease(InventoryItem item) => true;

        public bool CanAccept(InventoryItem item) => true;

        public bool AcceptsHeldItems => true;

        public int PriceOf(InventoryItem item) => 0;

        public void OnReleased(InventoryItem item)
        {
        }
    }
}
