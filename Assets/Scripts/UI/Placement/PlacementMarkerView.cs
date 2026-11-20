using UnityEngine;
using UnityEngine.UI;
using ProjectCook.Inventory;
using ProjectCook.Items;

namespace ProjectCook.UI
{
    /// <summary>เครื่องหมายของจุดวางหนึ่งจุดบนจอ แปลงจุดในโลกให้เป็นปลายทางของการลาก จุดวางจึงไม่ต้องรู้จัก UI</summary>
    // ต้องมี Graphic ที่ Raycast Target
    public class PlacementMarkerView : MonoBehaviour, IItemDropTarget
    {
        [SerializeField] private Graphic graphic;

        [SerializeField] private Color acceptColor = new Color(0.3f, 0.9f, 0.4f, 0.9f);

        [Tooltip("สีตอนของที่ลากอยู่วางจุดนี้ไม่ได้")]
        [SerializeField] private Color refuseColor = new Color(1f, 1f, 1f, 0.35f);

        public PlacementPoint Point { get; private set; }

        public void Show(PlacementPoint point, Vector2 screenPosition, Camera eventCamera, ItemDrag drag)
        {
            Point = point;
            var area = (RectTransform)transform.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screenPosition, eventCamera, out Vector2 local);
            transform.localPosition = local;
            graphic.color = CanAccept(drag) ? acceptColor : refuseColor;
            gameObject.SetActive(true);
        }

        public bool CanAccept(ItemDrag drag) => Point != null && PlayerItemTransfer.Instance.Actions.CanPlace(drag.Source, Point);

        public void Accept(ItemDrag drag) => PlayerItemTransfer.Instance.Actions.Place(drag.Source, Point);

        public bool TrySnapGhost(ItemDrag drag, RectTransform ghost) => false;
    }
}
