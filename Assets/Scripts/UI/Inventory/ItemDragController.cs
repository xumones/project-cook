using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using ProjectCook.Core;
using ProjectCook.Inventory;

namespace ProjectCook.UI
{
    /// <summary>คุมการย้ายของด้วยเมาส์ในหน้าต่างกระเป๋า: เงาตามเมาส์ หมุน ถามปลายทางว่ารับได้ไหม แล้วให้ปลายทางวาง และกดค้างคลิกเพื่อย้ายด่วน</summary>
    // ปล่อยตรงที่ไม่มีปลายทาง (ส่วนของ panel ที่ไม่รับของ ช่องสถานีนอกจุดวาง) = ไม่เกิดอะไร
    public class ItemDragController : MonoBehaviour
    {
        [Header("Input")]
        [Tooltip("Action หมุนของระหว่างลาก (R)")]
        [SerializeField] private InputActionReference rotateAction;

        [Tooltip("Action ที่กดค้างแล้วคลิกของ เพื่อย้ายไประหว่างกระเป๋ากับที่เก็บที่เปิดอยู่ทันที (Shift)")]
        [SerializeField] private InputActionReference quickMoveAction;

        [Header("Views")]
        [Tooltip("เงาของที่ลากอยู่ (ปิดไว้) pivot มุมซ้ายบน ต้องปิด Raycast Target ไม่งั้นบังปลายทางที่อยู่ข้างใต้")]
        [SerializeField] private UnityEngine.UI.Image ghost;

        [SerializeField] private TMP_Text ghostLabel;

        [Header("Colors")]
        [SerializeField] private Color placeableColor = new Color(0.3f, 0.9f, 0.4f, 0.6f);
        [SerializeField] private Color blockedColor = new Color(0.95f, 0.3f, 0.3f, 0.6f);

        [Tooltip("สีตอนไม่ได้ชี้ปลายทางไหน ปล่อยแล้วไม่เกิดอะไร")]
        [SerializeField] private Color idleColor = new Color(1f, 1f, 1f, 0.5f);

        // ที่เก็บที่เปิดคู่กับกระเป๋าอยู่ null = เปิดแค่กระเป๋า
        private ItemStorage openContainer;

        // null = ไม่ได้ลากอยู่
        private ItemDrag drag;

        // ขนาดเงาตอนไม่ได้อยู่บนตาราง (ขนาดของต้นทาง)
        private Vector2 freeSize;

        private IItemDropTarget target;

        // ชื่อของที่ลาก ปลายทางที่มีคำของตัวเอง (ทิ้ง) ต่อคำนั้นไว้ข้างหน้า
        private string itemLabel;

        /// <summary>ของที่กำลังลากอยู่ null = ไม่ได้ลาก</summary>
        public ItemDrag Current => drag;

        private void OnDisable()
        {
            Cancel();
        }

        public void SetOpenContainer(ItemStorage container)
        {
            openContainer = container;
        }

        /// <summary>ถ้ากดปุ่มย้ายด่วนค้างอยู่ ย้ายของไปที่ว่างแรกของอีกที่ (กระเป๋า ↔ ที่เก็บที่เปิดอยู่)</summary>
        public bool TryQuickMove(ItemStorage from, InventoryItem clicked)
        {
            if (openContainer == null || !quickMoveAction.IsPressed()) return false;

            ItemStorage player = PlayerInventory.Instance.Storage;
            ItemStorage.TryTransfer(clicked, from, from == player ? openContainer : player);
            return true;
        }

        /// <summary>เริ่มลาก size = ขนาดเงาตอนอยู่นอกตาราง grab = จุดที่จับจากมุมซ้ายบน null = จับกลาง</summary>
        public void Begin(ItemSource source, string label, Vector2 size, Vector2? grab, PointerEventData eventData)
        {
            drag = new ItemDrag
            {
                Source = source,
                Rotated = source.Item != null && source.Item.IsRotated && source.Kind == ItemSourceKind.Storage,
                GrabOffset = grab ?? size * 0.5f,
                GrabCentered = !grab.HasValue,
            };
            freeSize = size;
            ghost.rectTransform.sizeDelta = size;
            itemLabel = label;
            ghost.gameObject.SetActive(true);
            Drag(eventData);
        }

        public void Drag(PointerEventData eventData)
        {
            if (drag == null) return;

            drag.Pointer = eventData.position;
            drag.EventCamera = eventData.pressEventCamera;
            GameObject hovered = eventData.pointerCurrentRaycast.gameObject;
            target = hovered != null ? hovered.GetComponentInParent<IItemDropTarget>() : null;
            UpdateGhost();
        }

        public void EndDrag(PointerEventData eventData)
        {
            if (drag == null) return;

            Drag(eventData);
            if (target != null && target.CanAccept(drag)) target.Accept(drag);
            Cancel();
        }

        public void Cancel()
        {
            drag = null;
            target = null;
            if (ghost != null) ghost.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (drag != null && rotateAction.WasPressedThisFrame()) Rotate();
        }

        private void Rotate()
        {
            drag.Rotated = !drag.Rotated;
            drag.GrabOffset = new Vector2(drag.GrabOffset.y, drag.GrabOffset.x);
            freeSize = new Vector2(freeSize.y, freeSize.x);
            UpdateGhost();
        }

        private void UpdateGhost()
        {
            RectTransform ghostRect = ghost.rectTransform;
            bool snapped = target != null && target.TrySnapGhost(drag, ghostRect);
            if (!snapped)
            {
                ghostRect.sizeDelta = freeSize;
                Vector2 grab = drag.GrabCentered ? freeSize * 0.5f : drag.GrabOffset;
                RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)ghostRect.parent, drag.Pointer, drag.EventCamera, out Vector2 local);
                ghostRect.localPosition = local + new Vector2(-grab.x, grab.y);
            }

            bool accepts = target != null && target.CanAccept(drag);
            ghost.color = target == null ? idleColor : accepts ? placeableColor : blockedColor;
            ghostLabel.text = accepts && target is IItemDropLabel labelled ? $"{labelled.LabelFor(drag)}\n{itemLabel}" : itemLabel;
        }
    }
}
