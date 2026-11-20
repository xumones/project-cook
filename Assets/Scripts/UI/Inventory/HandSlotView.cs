using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using ProjectCook.Inventory;
using ProjectCook.Items;

namespace ProjectCook.UI
{
    /// <summary>ช่องมือหนึ่งข้าง: แสดงของที่ถือ ลากของในมือออกได้ และรับของที่ถือได้จากที่เก็บหรือจากอีกมือ</summary>
    // ต้องมี Graphic ที่ Raycast Target ไม่งั้นเริ่มลากหรือปล่อยของลงช่องนี้ไม่ได้
    public class HandSlotView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler, IItemDropTarget
    {
        [SerializeField] private HandSide side;

        [Tooltip("ข้อความแสดงชื่อของในมือ")]
        [SerializeField] private TMP_Text itemLabel;

        private ItemDragController dragController;
        private InventoryScreen screen;

        private void Awake()
        {
            dragController = GetComponentInParent<ItemDragController>();
            screen = GetComponentInParent<InventoryScreen>();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Right && TryGetSource(out ItemSource source))
            {
                screen.ContextMenu.Open(source, eventData.position, eventData.pressEventCamera);
            }
        }

        public void Refresh()
        {
            EquippableItem held = Held;
            itemLabel.text = held != null ? NameOf(held) : string.Empty;
        }

        /// <summary>ของในมือข้างนี้ในรูปที่คำสั่งใช้ false = มือว่าง</summary>
        public bool TryGetSource(out ItemSource source)
        {
            EquippableItem held = Held;
            source = default;
            if (held == null) return false;

            // ของที่ยังไม่ได้ตั้ง Definition ไม่มีขนาดในตาราง ทิ้งหรือสลับมือได้อย่างเดียว
            Item item = held.GetComponent<Item>();
            source = ItemSource.InHand(side, item.Definition != null ? new InventoryItem(item.Instance) : null);
            return true;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || !TryGetSource(out ItemSource source)) return;

            dragController.Begin(source, NameOf(Held), ((RectTransform)transform).rect.size, null, eventData);
        }

        public void OnDrag(PointerEventData eventData) => dragController.Drag(eventData);

        public void OnEndDrag(PointerEventData eventData) => dragController.EndDrag(eventData);

        public bool CanAccept(ItemDrag drag) => PlayerItemTransfer.Instance.Actions.CanHold(drag.Source, side);

        public void Accept(ItemDrag drag) => PlayerItemTransfer.Instance.Actions.Hold(drag.Source, side);

        public bool TrySnapGhost(ItemDrag drag, RectTransform ghost) => false;

        private EquippableItem Held => EquipmentManager.Instance != null ? EquipmentManager.Instance.GetHeld(side) : null;

        // ของที่ยังไม่ได้ตั้ง Definition แสดงชื่อ GameObject แทน จะได้ยังเห็นว่าถืออะไรอยู่
        private static string NameOf(EquippableItem held)
        {
            ItemDefinitionSO definition = held.GetComponent<Item>().Definition;
            return definition != null ? definition.GetDisplayName() : held.name;
        }
    }
}
