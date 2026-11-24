using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ProjectCook.Inventory;

namespace ProjectCook.UI
{
    /// <summary>วาดตารางกระเป๋าหนึ่งตาราง แปลงตำแหน่งเมาส์เป็นช่อง และเป็นปลายทางของการลาก การลากและคลิกของส่งต่อให้ ItemDragController</summary>
    // ช่องในตารางเดียวกันชิดกัน แบ่งด้วยเส้นบาง ตารางแยกกันมีกรอบของตัวเอง ผู้เล่นจะเห็นว่าช่องไหนต่อกันใส่ของใหญ่ได้
    // ต้องมี Graphic ที่ Raycast Target เต็มพื้นที่ตาราง
    [RequireComponent(typeof(RectTransform))]
    public class ItemGridView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler, IItemDropTarget
    {
        [Header("Templates")]
        [Tooltip("เส้นแบ่งช่อง: Image แบบ Tiled เต็มตาราง ภาพหนึ่งแผ่น = หนึ่งช่อง")]
        [SerializeField] private Image cellLines;

        [Tooltip("กล่องของหนึ่งชิ้น (ปิดไว้) ต้องมีข้อความ TMP เป็นลูกไว้แสดงชื่อไอเทม")]
        [SerializeField] private RectTransform itemTemplate;

        [Tooltip("ชั้นที่วางกล่องของ เต็มตาราง อยู่ใต้กรอบ กรอบจะทับขอบของที่ชิดขอบตารางเสมอ")]
        [SerializeField] private RectTransform itemLayer;

        [Header("Layout")]
        [SerializeField] private float cellSize = 64f;

        private ItemGrid grid;
        private readonly List<RectTransform> itemViews = new List<RectTransform>();
        private ItemDragController dragController;
        private InventoryScreen screen;

        public ItemGrid Grid => grid;

        /// <summary>ที่เก็บที่ตารางนี้เป็นส่วนหนึ่ง</summary>
        public ItemStorage Storage { get; private set; }

        /// <summary>ระยะจากช่องหนึ่งถึงช่องถัดไป</summary>
        public float Step => cellSize;

        private void Awake()
        {
            dragController = GetComponentInParent<ItemDragController>();
            screen = GetComponentInParent<InventoryScreen>();
        }

        // ตารางที่สร้างตอนหน้าจอปิดอยู่ยังหา Canvas ไม่เจอ จึงคำนวณซ้ำตอนเปิด
        private void OnEnable() => FitLinesToCells();

        public void Bind(ItemStorage owner, ItemGrid target)
        {
            Storage = owner;
            grid = target;
            ((RectTransform)transform).sizeDelta = SpanOf(grid.Size);
            Refresh();
        }

        public void Refresh()
        {
            if (grid == null) return;

            IReadOnlyList<InventoryItem> items = grid.Items;
            for (int i = 0; i < items.Count; i++)
            {
                RectTransform view = GetItemView(i);
                view.gameObject.SetActive(true);
                Place(view, items[i].Position, items[i].Size);
                view.GetComponentInChildren<TMP_Text>().text = LabelOf(items[i]);
            }

            for (int i = items.Count; i < itemViews.Count; i++)
            {
                itemViews[i].gameObject.SetActive(false);
            }
        }

        // ภาพเส้นหนึ่งแผ่นต้องยาวเท่าหนึ่งช่องพอดี ไม่ว่าภาพจะกี่พิกเซล
        private void FitLinesToCells()
        {
            if (cellLines == null || cellLines.sprite == null || cellLines.canvas == null) return;

            Sprite tile = cellLines.sprite;
            cellLines.pixelsPerUnitMultiplier = tile.rect.width * cellLines.canvas.referencePixelsPerUnit / (tile.pixelsPerUnit * cellSize);
        }

        // ของที่ต้องจ่ายเงินถึงจะเอาออกได้ (ของในร้าน) แสดงราคาใต้ชื่อ
        private string LabelOf(InventoryItem item)
        {
            string name = item.Definition.GetDisplayName();
            int price = Storage.PriceOf(item);
            return price > 0 ? $"{name}\n${price}" : name;
        }

        private RectTransform GetItemView(int index)
        {
            if (index < itemViews.Count) return itemViews[index];

            RectTransform view = Instantiate(itemTemplate, itemLayer);
            itemViews.Add(view);
            return view;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            if (!TryGetGridPoint(eventData.position, eventData.pressEventCamera, out Vector2 point)) return;

            InventoryItem item = grid.GetItemAt(Vector2Int.FloorToInt(point / Step));
            if (item == null) return;

            var source = ItemSource.InStorage(Storage, item);
            dragController.Begin(source, item.Definition.GetDisplayName(), SpanOf(item.Size), point - (Vector2)item.Position * Step, eventData);
        }

        public void OnDrag(PointerEventData eventData) => dragController.Drag(eventData);

        public void OnEndDrag(PointerEventData eventData) => dragController.EndDrag(eventData);

        // ซ้าย = ย้ายด่วน (ถ้ากด Shift ค้าง) ขวา = เมนูของ
        public void OnPointerClick(PointerEventData eventData)
        {
            if (!TryGetCell(eventData.position, eventData.pressEventCamera, out Vector2Int cell)) return;

            InventoryItem item = grid.GetItemAt(cell);
            if (item == null) return;

            if (eventData.button == PointerEventData.InputButton.Left) dragController.TryQuickMove(Storage, item);
            else if (eventData.button == PointerEventData.InputButton.Right) screen.ContextMenu.Open(ItemSource.InStorage(Storage, item), eventData.position, eventData.pressEventCamera);
        }

        public bool CanAccept(ItemDrag drag) =>
            TryGetDropCell(drag, out Vector2Int cell) && PlayerItemTransfer.Instance.Actions.CanStoreAt(drag.Source, Storage, grid, cell, drag.Rotated);

        public void Accept(ItemDrag drag)
        {
            if (TryGetDropCell(drag, out Vector2Int cell)) PlayerItemTransfer.Instance.Actions.StoreAt(drag.Source, Storage, grid, cell, drag.Rotated);
        }

        public bool TrySnapGhost(ItemDrag drag, RectTransform ghost)
        {
            if (!TryGetDropCell(drag, out Vector2Int cell)) return false;

            ghost.sizeDelta = SpanOf(drag.Source.Item.SizeWhen(drag.Rotated));
            ghost.position = CellToWorld(cell);
            return true;
        }

        // ช่องมุมซ้ายบนที่ของจะลง ของที่จับกลาง (จากมือ) วัดจากกลางขนาดของในตารางนี้
        private bool TryGetDropCell(ItemDrag drag, out Vector2Int cell)
        {
            cell = default;
            if (drag.Source.Item == null || !TryGetCell(drag.Pointer, drag.EventCamera, out Vector2Int pointerCell)) return false;

            Vector2 grab = drag.GrabCentered ? SpanOf(drag.Source.Item.SizeWhen(drag.Rotated)) * 0.5f : drag.GrabOffset;
            cell = pointerCell - Vector2Int.FloorToInt(grab / Step);
            return true;
        }

        public bool TryGetCell(Vector2 screenPosition, Camera eventCamera, out Vector2Int cell)
        {
            bool inside = TryGetGridPoint(screenPosition, eventCamera, out Vector2 point);
            cell = Vector2Int.FloorToInt(point / Step);
            return inside;
        }

        /// <summary>ตำแหน่งมุมซ้ายบนของช่องในพิกัดโลก ใช้วางของที่ไม่ได้เป็นลูกของตารางนี้ให้ตรงช่อง</summary>
        public Vector3 CellToWorld(Vector2Int cell)
        {
            Rect rect = ((RectTransform)transform).rect;
            return transform.TransformPoint(new Vector3(rect.xMin + cell.x * Step, rect.yMax - cell.y * Step, 0f));
        }

        public Vector2 SpanOf(Vector2Int cells) => (Vector2)cells * cellSize;

        // จุดบนตารางวัดจากมุมซ้ายบน x ไปทางขวา y ลงล่าง ให้ตรงกับพิกัดช่องของ ItemGrid
        private bool TryGetGridPoint(Vector2 screenPosition, Camera eventCamera, out Vector2 point)
        {
            var rectTransform = (RectTransform)transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPosition, eventCamera, out Vector2 local);

            Rect rect = rectTransform.rect;
            point = new Vector2(local.x - rect.xMin, rect.yMax - local.y);
            return point.x >= 0f && point.y >= 0f && point.x < rect.width && point.y < rect.height;
        }

        private void Place(RectTransform target, Vector2Int cell, Vector2Int size)
        {
            target.anchorMin = target.anchorMax = target.pivot = new Vector2(0f, 1f);
            target.anchoredPosition = new Vector2(cell.x * Step, -cell.y * Step);
            target.sizeDelta = SpanOf(size);
        }
    }
}
