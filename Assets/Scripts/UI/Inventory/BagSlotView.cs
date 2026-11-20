using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using ProjectCook.Inventory;
using ProjectCook.Items;

namespace ProjectCook.UI
{
    /// <summary>ช่องกระเป๋าที่สวม: แสดงกระเป๋าที่สวมอยู่ ลากออกไปทิ้งได้ และรับกระเป๋าที่ลากมาจากที่เก็บเพื่อสวม</summary>
    // ต้องมี Graphic ที่ Raycast Target ไม่งั้นเริ่มลากหรือปล่อยของลงช่องนี้ไม่ได้
    public class BagSlotView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler, IItemDropTarget
    {
        [Tooltip("ข้อความแสดงชื่อกระเป๋าที่สวม")]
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
            ItemInstance bag = WornBag;
            itemLabel.text = bag != null ? bag.Definition.GetDisplayName() : string.Empty;
        }

        /// <summary>กระเป๋าที่สวมในรูปที่คำสั่งใช้ false = ไม่ได้สวม</summary>
        public bool TryGetSource(out ItemSource source)
        {
            ItemInstance bag = WornBag;
            source = bag != null ? ItemSource.Worn(new InventoryItem(bag)) : default;
            return bag != null;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || !TryGetSource(out ItemSource source)) return;

            dragController.Begin(source, source.Definition.GetDisplayName(), ((RectTransform)transform).rect.size, null, eventData);
        }

        public void OnDrag(PointerEventData eventData) => dragController.Drag(eventData);

        public void OnEndDrag(PointerEventData eventData) => dragController.EndDrag(eventData);

        public bool CanAccept(ItemDrag drag) => PlayerItemTransfer.Instance.Actions.CanWearBag(drag.Source);

        public void Accept(ItemDrag drag) => PlayerItemTransfer.Instance.Actions.WearBag(drag.Source);

        public bool TrySnapGhost(ItemDrag drag, RectTransform ghost) => false;

        private static ItemInstance WornBag => PlayerInventory.Instance != null ? PlayerInventory.Instance.WornBag : null;
    }
}
