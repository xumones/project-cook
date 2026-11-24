using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace ProjectCook.UI
{
    /// <summary>ตัวกลางของหน้าจอ panel (Mediator): panel ไม่รู้จักกัน การลาก การปรับขนาด การเลื่อนพื้นที่ panel ที่เปิดต่อขวากระเป๋า (ตู้ หน้าต่างมุมมอง) และเมนูหัว panel ผ่านตัวนี้ทั้งหมด</summary>
    // ตัดสินเรื่องการวางผ่าน PanelLayout ที่เดียว ตัวนี้แค่แปลงช่องเป็นพิกเซล รับเมาส์ และทำภาพเคลื่อนไหว
    // วางบน viewport เต็มจอ ลูกล้อเมาส์บน panel ที่ไม่มีที่เลื่อนของตัวเองจะไหลมาถึงตัวนี้ = เลื่อนพื้นที่
    [RequireComponent(typeof(RectTransform))]
    public class PanelWorkspace : MonoBehaviour, IScrollHandler
    {
        private const string ContextId = "context";

        // panel ที่เปิดต่อทางขวาของกระเป๋า กับรายชื่อ panel ที่ถูกเลื่อนหลบ ไว้คืนที่ตอนปิด
        private sealed class Beside
        {
            public PanelView View;
            public List<string> Shifted;
            public int Width;
        }

        [Header("Grid")]
        [Tooltip("พื้นที่ที่เลื่อนได้ ลูกของมันคือ panel ทุกตัว pivot มุมซ้ายบน")]
        [SerializeField] private RectTransform content;

        [Tooltip("ความกว้างทั้งหมดเป็นจำนวนช่อง")]
        [SerializeField] private int columns = 32;

        [Tooltip("จำนวนแถวที่เห็นบนจอ ขนาดช่อง = ความสูงจอ / จำนวนนี้")]
        [SerializeField] private int rows = 9;

        [SerializeField] private PanelView[] startPanels;

        [Tooltip("panel ที่ panel ที่กำลังใช้งาน (ตู้ หน้าต่างมุมมอง) เปิดต่อทางขวา")]
        [SerializeField] private string anchorPanelId = "bag";

        [Header("Feedback")]
        [Tooltip("เงาจุดที่ panel จะลงจริง")]
        [SerializeField] private Image ghost;

        [Tooltip("เส้นแทรกแนวตั้ง")]
        [SerializeField] private RectTransform insertLine;

        [SerializeField] private Color placeColor = new Color(0.3f, 0.9f, 0.4f, 0.25f);

        [Tooltip("สีตอนปล่อยแล้ว panel จะเด้งไปที่ว่างอื่น")]
        [SerializeField] private Color bounceColor = new Color(1f, 0.8f, 0.2f, 0.25f);

        [Tooltip("สีตอนปรับขนาดแล้วทับ panel อื่น ปล่อยแล้วกลับขนาดเดิม")]
        [SerializeField] private Color blockedColor = new Color(0.95f, 0.3f, 0.3f, 0.25f);

        [SerializeField] private ContextMenuView menu;

        [Tooltip("หน้าต่างมุมมอง (ปิดไว้) panel ใส ข้างในว่าง มองทะลุเห็นภาพจากกล้องที่ใช้อยู่ เปิดต่อขวากระเป๋าเมื่อมีจุดวางอยู่ใกล้")]
        [FormerlySerializedAs("stationPanel")]
        [SerializeField] private PanelView viewPanel;

        [Tooltip("ของที่ลากอยู่ เลื่อนพื้นที่เองตอนลากของไปชิดขอบด้วย")]
        [SerializeField] private ItemDragController itemDrag;

        [Header("Motion")]
        [Tooltip("ช่องไฟระหว่าง panel (px) แต่ละ panel หดเข้าจากขอบช่องข้างละครึ่งหนึ่ง ตารางไม่เปลี่ยน")]
        [SerializeField] private float panelGap = 14f;

        [Tooltip("ระยะติดเส้นแทรก (สัดส่วนของหนึ่งช่อง)")]
        [SerializeField] private float seamSnap = 0.5f;

        [Tooltip("ความกว้างแถบขอบจอที่ลากไปชิดแล้วเลื่อนเอง (px)")]
        [SerializeField] private float edgeZone = 60f;

        [Tooltip("ความเร็วเลื่อนเองที่ขอบ (ช่อง/วินาที)")]
        [SerializeField] private float edgeSpeed = 8f;

        [Tooltip("หมุนลูกล้อหนึ่งครั้งเลื่อนกี่ช่อง")]
        [SerializeField] private float wheelCells = 1.5f;

        [Tooltip("เวลาที่ panel และพื้นที่เลื่อนเข้าที่ (วินาที)")]
        [SerializeField] private float settleTime = 0.15f;

        [Tooltip("เวลาที่พื้นที่ไหลไปถึงจุดที่เลื่อน (วินาที) ยิ่งมากยิ่งนุ่ม หมุนลูกล้อต่อเนื่องจะไหลยาวไม่สะดุด")]
        [SerializeField] private float scrollSmoothTime = 0.2f;

        private PanelLayout layout;
        private readonly Dictionary<string, PanelView> views = new Dictionary<string, PanelView>();

        private float scroll;
        private float shownScroll;
        private float scrollVelocity;

        private PanelView dragged;
        private Vector2 grabOffset;
        private bool inserting;
        private int insertColumn;
        private Vector2Int landing;
        private bool canLand;

        private PanelView resized;
        private Vector2Int resizeCorner;
        private RectInt resizeTarget;
        private bool canResize;

        private Beside context;
        private Beside view;

        /// <summary>ผู้เล่นเลือกปิด panel จากเมนู เจ้าของ panel (เช่น หน้าต่างตู้) เป็นคนปิดจริง</summary>
        public event Action<PanelView> CloseRequested;

        public PanelView ContextPanel => context?.View;

        private RectTransform Viewport => (RectTransform)transform;
        private float CellSize => Viewport.rect.height / rows;
        private float MaxScroll => Mathf.Max(0f, columns * CellSize - Viewport.rect.width);

        private void Awake()
        {
            layout = new PanelLayout(columns, rows);
            foreach (PanelView view in startPanels)
            {
                if (!layout.TryAdd(view.Id, new RectInt(view.DefaultCell, view.Size)) && !AddAnywhere(view.Id, view.Size))
                {
                    Debug.LogWarning($"[PanelWorkspace] ไม่มีที่วาง {view.Id}", view);
                    continue;
                }
                Register(view);
            }
            HideFeedback();
        }

        private void OnEnable()
        {
            SnapAll();
        }

        private void Update()
        {
            content.sizeDelta = new Vector2(columns * CellSize, content.sizeDelta.y);
            EdgeScroll();

            float blend = 1f - Mathf.Exp(-Time.unscaledDeltaTime / Mathf.Max(settleTime / 3f, 0.0001f));

            // ไหลแบบเร่งแล้วค่อยๆ หยุด เป้าที่เปลี่ยนกลางทาง (หมุนซ้ำ) ไหลต่อจากความเร็วเดิม ไม่กระตุก
            shownScroll = Mathf.SmoothDamp(shownScroll, scroll, ref scrollVelocity, scrollSmoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
            content.anchoredPosition = new Vector2(-shownScroll, content.anchoredPosition.y);

            foreach (KeyValuePair<string, PanelView> entry in views)
            {
                if (entry.Value == dragged || entry.Value == resized) continue;

                RectTransform rect = entry.Value.Rect;
                RectInt cells = layout.RectOf(entry.Key);
                rect.anchoredPosition = Vector2.Lerp(rect.anchoredPosition, PositionOf(cells.position), blend);
                rect.sizeDelta = Vector2.Lerp(rect.sizeDelta, SizeOf(cells.size), blend);
            }
        }

        // ---------- panel ที่กำลังใช้งาน ----------

        /// <summary>สร้าง panel ของที่เก็บที่เปิด (ตู้) จาก prefab ที่ของในโลกส่งมา วางต่อขวากระเป๋า</summary>
        public PanelView OpenContext(GameObject prefab, string title)
        {
            CloseContext();

            PanelView view = Instantiate(prefab, content).GetComponent<PanelView>();
            view.Setup(ContextId, title);
            context = OpenBeside(view, view.Size);
            return view;
        }

        public void CloseContext()
        {
            if (context == null) return;

            CloseBeside(context);
            Destroy(context.View.gameObject);
            context = null;
        }

        /// <summary>เปิดหน้าต่างมุมมองต่อขวากระเป๋า ขนาดเท่าที่ผู้เล่นลากมุมไว้ครั้งล่าสุด</summary>
        public void OpenView()
        {
            CloseView();
            if (viewPanel == null) return;

            viewPanel.gameObject.SetActive(true);
            viewPanel.SetMinimized(false);
            view = OpenBeside(viewPanel, viewPanel.Size);
        }

        public void CloseView()
        {
            if (view == null) return;

            CloseBeside(view);
            view.View.gameObject.SetActive(false);
            view = null;
        }

        // เปิดช่องทางขวาของกระเป๋าให้ panel อื่นเลื่อนหลบ ไม่มีที่ = หาที่ว่างที่อื่น
        private Beside OpenBeside(PanelView view, Vector2Int size)
        {
            string id = view.Id;
            int column = layout.Contains(anchorPanelId) ? layout.RectOf(anchorPanelId).xMax : 0;
            var opened = new Beside { View = view, Width = size.x, Shifted = layout.OpenGap(column, size.x) };
            if (!layout.TryAdd(id, new RectInt(column, 0, size.x, size.y)) && !AddAnywhere(id, size))
            {
                Debug.LogWarning($"[PanelWorkspace] ไม่มีที่วาง {id}", view);
                return opened;
            }

            Register(view);
            Place(view, layout.RectOf(id));
            ScrollToShow(layout.RectOf(id));
            return opened;
        }

        private void CloseBeside(Beside opened)
        {
            if (resized == opened.View) resized = null;
            if (dragged == opened.View) dragged = null;
            HideFeedback();
            Unregister(opened.View.Id);
            layout.CloseGap(opened.Shifted, opened.Width);
        }

        // ---------- ลาก panel ----------

        public bool BeginPanelDrag(PanelView view, PointerEventData eventData)
        {
            if (dragged != null || resized != null || layout.IsLocked(view.Id)) return false;

            dragged = view;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(view.Rect, eventData.position, eventData.pressEventCamera, out Vector2 local);
            grabOffset = new Vector2(local.x, local.y);
            view.Rect.SetAsLastSibling();
            DragPanel(eventData);
            return true;
        }

        public void DragPanel(PointerEventData eventData)
        {
            if (dragged == null) return;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(content, eventData.position, eventData.pressEventCamera, out Vector2 local);
            Vector2 topLeft = local - grabOffset;
            dragged.Rect.anchoredPosition = topLeft;

            float cell = CellSize;
            RectInt current = layout.RectOf(dragged.Id);
            Vector2 cellPosition = new Vector2((topLeft.x - panelGap * 0.5f) / cell, (-topLeft.y - panelGap * 0.5f) / cell);
            var target = new Vector2Int(Mathf.RoundToInt(cellPosition.x), Mathf.Clamp(Mathf.RoundToInt(cellPosition.y), 0, rows - current.height));

            inserting = TryFindSeam(cellPosition.x, target.y, current.size, out insertColumn);
            if (inserting)
            {
                landing = new Vector2Int(insertColumn, target.y);
                canLand = true;
                ShowFeedback(dragged, new RectInt(landing, current.size), placeColor, insertColumn);
                return;
            }

            if (layout.IsFree(new RectInt(target, current.size), dragged.Id))
            {
                landing = target;
                canLand = true;
                ShowFeedback(dragged, new RectInt(landing, current.size), placeColor, null);
                return;
            }

            // ทับ panel อื่น = ปล่อยแล้วเด้งไปที่ว่างใกล้จุดปล่อยที่สุด เงาบอกที่ลงจริง
            canLand = layout.TryFindNearestFree(current.size, target, VisibleColumns(), dragged.Id, out landing);
            if (canLand) ShowFeedback(dragged, new RectInt(landing, current.size), bounceColor, null);
            else HideFeedback();
        }

        public void EndPanelDrag(PointerEventData eventData)
        {
            if (dragged == null) return;

            DragPanel(eventData);
            string id = dragged.Id;
            if (inserting) layout.TryInsertAt(id, insertColumn, landing.y);
            else if (canLand) layout.TryMove(id, landing);

            dragged = null;
            HideFeedback();
            ScrollToShow(layout.RectOf(id));
        }

        // ---------- ลากมุมปรับขนาด ----------

        /// <summary>corner (0,0) = ซ้ายล่าง (1,1) = ขวาบน มุมตรงข้ามอยู่กับที่</summary>
        public bool BeginPanelResize(PanelView view, Vector2Int corner, PointerEventData eventData)
        {
            if (dragged != null || resized != null || view.IsMinimized || layout.IsLocked(view.Id) || !layout.Contains(view.Id)) return false;

            resized = view;
            resizeCorner = corner;
            view.Rect.SetAsLastSibling();
            ResizePanel(eventData);
            return true;
        }

        // ขอบที่ลากเกาะเส้นช่องที่ใกล้เมาส์ที่สุด ไม่เล็กกว่าขนาดเล็กสุด ไม่ออกนอกตาราง
        public void ResizePanel(PointerEventData eventData)
        {
            if (resized == null) return;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(content, eventData.position, eventData.pressEventCamera, out Vector2 local);
            float cell = CellSize;
            int pointerX = Mathf.RoundToInt(local.x / cell);
            int pointerY = Mathf.RoundToInt(-local.y / cell);

            RectInt current = layout.RectOf(resized.Id);
            Vector2Int min = resized.MinSize;
            int xMin = current.xMin, xMax = current.xMax, yMin = current.yMin, yMax = current.yMax;
            if (resizeCorner.x == 0) xMin = Mathf.Clamp(pointerX, 0, xMax - min.x);
            else xMax = Mathf.Clamp(pointerX, xMin + min.x, columns);

            // y ของตารางนับลงล่าง มุมบน = ขอบ yMin
            if (resizeCorner.y == 1) yMin = Mathf.Clamp(pointerY, 0, yMax - min.y);
            else yMax = Mathf.Clamp(pointerY, yMin + min.y, rows);

            resizeTarget = new RectInt(xMin, yMin, xMax - xMin, yMax - yMin);
            canResize = layout.IsFree(resizeTarget, resized.Id);
            resized.Rect.anchoredPosition = PositionOf(resizeTarget.position);
            resized.Rect.sizeDelta = SizeOf(resizeTarget.size);
            ShowFeedback(resized, resizeTarget, canResize ? placeColor : blockedColor, null);
        }

        // ทับ panel อื่น = กลับขนาดเดิม
        public void EndPanelResize(PointerEventData eventData)
        {
            if (resized == null) return;

            ResizePanel(eventData);
            if (canResize && layout.TrySetRect(resized.Id, resizeTarget)) resized.SetSize(resizeTarget.size);

            resized = null;
            HideFeedback();
        }

        // เส้นแทรกคือขอบแนวตั้งของ panel อื่น ใกล้ขอบซ้ายของ panel ที่ลากไม่เกิน seamSnap ช่อง
        // ถ้าวางที่เส้นนั้นได้อยู่แล้วโดยไม่ต้องเลื่อนใคร ไม่นับเป็นการแทรก
        private bool TryFindSeam(float left, int row, Vector2Int size, out int column)
        {
            column = 0;
            float best = seamSnap;
            bool found = false;
            foreach (int seam in layout.Seams(dragged.Id))
            {
                float distance = Mathf.Abs(seam - left);
                if (distance > best) continue;
                if (layout.IsFree(new RectInt(seam, row, size.x, size.y), dragged.Id)) continue;

                best = distance;
                column = seam;
                found = true;
            }
            return found;
        }

        // ---------- เมนูหัว panel ----------

        public void ShowMenu(PanelView view, Vector2 screenPosition, Camera eventCamera)
        {
            if (menu == null) return;

            string id = view.Id;
            bool locked = layout.IsLocked(id);
            var options = new List<MenuOption>
            {
                new MenuOption(view.IsMinimized ? "Restore" : "Minimize", () => SetMinimized(view, !view.IsMinimized)),
                new MenuOption(locked ? "Unlock" : "Lock", () => SetLocked(view, !locked)),
            };
            if (view.Closable) options.Add(new MenuOption("Close", () => CloseRequested?.Invoke(view)));
            menu.Open(options, screenPosition, eventCamera);
        }

        private void SetLocked(PanelView view, bool locked)
        {
            layout.SetLocked(view.Id, locked);
            view.SetLocked(locked);
        }

        // ย่อเหลือหัวหนึ่งช่อง ขยายกลับเมื่อที่ว่างพอ ไม่พอ = ย้ายไปที่ว่างใกล้สุด หาไม่ได้ก็ยังย่ออยู่
        private void SetMinimized(PanelView view, bool minimized)
        {
            string id = view.Id;
            RectInt rect = layout.RectOf(id);
            if (minimized)
            {
                layout.TryResize(id, new Vector2Int(rect.width, 1));
                view.SetMinimized(true);
                return;
            }

            if (!layout.TryResize(id, view.Size))
            {
                if (!layout.TryFindNearestFree(view.Size, rect.position, VisibleColumns(), id, out Vector2Int spot)) return;

                layout.TryMove(id, spot);
                layout.TryResize(id, view.Size);
            }
            view.SetMinimized(false);
        }

        // ---------- เลื่อนพื้นที่ ----------

        public void OnScroll(PointerEventData eventData)
        {
            float delta = eventData.scrollDelta.y != 0f ? eventData.scrollDelta.y : -eventData.scrollDelta.x;
            ScrollBy(-Mathf.Sign(delta) * wheelCells * CellSize);
        }

        private void ScrollBy(float pixels)
        {
            scroll = Mathf.Clamp(scroll + pixels, 0f, MaxScroll);
        }

        private void ScrollToShow(RectInt cells)
        {
            float cell = CellSize;
            float left = cells.xMin * cell;
            float right = cells.xMax * cell;
            float width = Viewport.rect.width;
            if (left < scroll) scroll = left;
            else if (right > scroll + width) scroll = right - width;
            scroll = Mathf.Clamp(scroll, 0f, MaxScroll);
        }

        // ลาก panel หรือของไปชิดขอบจอแล้วพื้นที่เลื่อนเอง ช้าตอนเริ่มเข้าแถบ เร็วขึ้นเมื่อชิดขอบ
        private void EdgeScroll()
        {
            bool draggingSomething = dragged != null || resized != null || (itemDrag != null && itemDrag.Current != null);
            if (!draggingSomething || Pointer.current == null) return;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(Viewport, Pointer.current.position.ReadValue(), null, out Vector2 local);
            Rect area = Viewport.rect;
            float push = 0f;
            if (local.x < area.xMin + edgeZone) push = -(1f - (local.x - area.xMin) / edgeZone);
            else if (local.x > area.xMax - edgeZone) push = 1f - (area.xMax - local.x) / edgeZone;
            if (push == 0f) return;

            ScrollBy(Mathf.Clamp(push, -1f, 1f) * edgeSpeed * CellSize * Time.unscaledDeltaTime);
            shownScroll = scroll;
            scrollVelocity = 0f;
        }

        private RangeInt VisibleColumns()
        {
            float cell = CellSize;
            int start = Mathf.FloorToInt(scroll / cell);
            int end = Mathf.Min(columns, Mathf.FloorToInt((scroll + Viewport.rect.width) / cell));
            return new RangeInt(start, Mathf.Max(0, end - start));
        }

        // ---------- ตัวช่วย ----------

        private bool AddAnywhere(string id, Vector2Int size) =>
            layout.TryFindNearestFree(size, Vector2Int.zero, new RangeInt(0, columns), null, out Vector2Int spot) && layout.TryAdd(id, new RectInt(spot, size));

        private void Register(PanelView view)
        {
            views[view.Id] = view;
            RectTransform rect = view.Rect;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        }

        private void Unregister(string id)
        {
            views.Remove(id);
            layout.Remove(id);
        }

        private void SnapAll()
        {
            if (layout == null) return;

            foreach (KeyValuePair<string, PanelView> entry in views) Place(entry.Value, layout.RectOf(entry.Key));
            shownScroll = scroll;
            scrollVelocity = 0f;
        }

        private void Place(PanelView view, RectInt cells)
        {
            view.Rect.anchoredPosition = PositionOf(cells.position);
            view.Rect.sizeDelta = SizeOf(cells.size);
        }

        // panel หดเข้าจากขอบช่องข้างละครึ่งช่องไฟ ระหว่าง panel ที่ติดกันจึงเว้นเท่ากับช่องไฟพอดี
        private Vector2 PositionOf(Vector2Int cell) => new Vector2(cell.x * CellSize + panelGap * 0.5f, -cell.y * CellSize - panelGap * 0.5f);

        private Vector2 SizeOf(Vector2Int cells) => new Vector2(cells.x * CellSize - panelGap, cells.y * CellSize - panelGap);

        // เงาอยู่ใต้ panel ที่กำลังลากหรือปรับขนาด
        private void ShowFeedback(PanelView moving, RectInt cells, Color color, int? line)
        {
            if (ghost != null)
            {
                ghost.gameObject.SetActive(true);
                ghost.color = color;
                ghost.rectTransform.anchoredPosition = PositionOf(cells.position);
                ghost.rectTransform.sizeDelta = SizeOf(cells.size);
                ghost.rectTransform.SetSiblingIndex(Mathf.Max(0, moving.Rect.GetSiblingIndex() - 1));
            }

            if (insertLine == null) return;

            insertLine.gameObject.SetActive(line.HasValue);
            if (line.HasValue) insertLine.anchoredPosition = new Vector2(line.Value * CellSize, 0f);
        }

        private void HideFeedback()
        {
            if (ghost != null) ghost.gameObject.SetActive(false);
            if (insertLine != null) insertLine.gameObject.SetActive(false);
        }
    }
}
