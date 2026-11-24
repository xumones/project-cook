using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectCook.UI
{
    /// <summary>กรอบ panel หนึ่งอัน: หัว (ชื่อ ปุ่ม ⋯ ลากย้าย คลิกขวาเปิดเมนู) กับเนื้อหา เนื้อหาคือ component ที่มีอยู่แล้วใส่ไว้ใน body</summary>
    // ไม่มีคลาสต่อชนิด panel ทุกชนิด = PanelView + component เนื้อหา การวางและเมนูส่งให้ PanelWorkspace ตัดสิน
    [RequireComponent(typeof(RectTransform))]
    public class PanelView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        [Tooltip("รหัส panel ไม่ซ้ำกันในหน้าจอ ใช้จำตำแหน่ง")]
        [SerializeField] private string panelId;

        [SerializeField] private string title;

        [SerializeField] private TMP_Text titleLabel;

        [Tooltip("แถบหัว ลากจากตรงนี้เท่านั้นถึงจะย้าย panel")]
        [SerializeField] private RectTransform header;

        [Tooltip("เนื้อหา ซ่อนตอนย่อ")]
        [SerializeField] private GameObject body;

        [SerializeField] private Button moreButton;

        [Tooltip("เครื่องหมาย lock แสดงตอนล็อก")]
        [SerializeField] private GameObject lockedMark;

        [Header("Layout")]
        [Tooltip("ช่องตั้งต้นบนตาราง (x ขวา y ลง)")]
        [SerializeField] private Vector2Int defaultCell;

        [Tooltip("ขนาดเป็นจำนวนช่อง")]
        [SerializeField] private Vector2Int size = new Vector2Int(3, 3);

        [Tooltip("ขนาดเล็กสุดตอนผู้เล่นลากมุมย่อ ใช้กับ panel ที่มีจุดจับมุม (PanelResizeHandle) เท่านั้น")]
        [SerializeField] private Vector2Int minSize = new Vector2Int(3, 3);

        [Tooltip("ปิดได้ไหม panel ที่ไม่มีไอเทมเป็นเจ้าของ (มือ กระเป๋า ค่าสถานะ) ปิดไม่ได้ ย่อได้อย่างเดียว")]
        [SerializeField] private bool closable;

        private PanelWorkspace workspace;
        private bool dragging;

        public string Id => panelId;
        public Vector2Int DefaultCell => defaultCell;
        public Vector2Int Size => size;
        public Vector2Int MinSize => minSize;
        public bool Closable => closable;
        public bool IsMinimized { get; private set; }
        public RectTransform Rect => (RectTransform)transform;

        private void Awake()
        {
            workspace = GetComponentInParent<PanelWorkspace>(true);
            if (titleLabel != null) titleLabel.text = title;
            if (moreButton != null) moreButton.onClick.AddListener(() => workspace.ShowMenu(this, RectTransformUtility.WorldToScreenPoint(null, moreButton.transform.position), null));
            SetLocked(false);
        }

        /// <summary>ใช้กับ panel ที่สร้างจาก prefab ตอนเปิดตู้ ต้องเรียกก่อน workspace จัดวาง</summary>
        public void Setup(string id, string newTitle)
        {
            panelId = id;
            title = newTitle;
            if (titleLabel != null) titleLabel.text = newTitle;
        }

        /// <summary>ขนาดเต็มใหม่ที่ผู้เล่นลากมุมไว้ (ไม่ใช่ตอนย่อ) เปิดครั้งหน้าใช้ขนาดนี้</summary>
        public void SetSize(Vector2Int cells) => size = cells;

        public void SetMinimized(bool minimized)
        {
            IsMinimized = minimized;
            if (body != null) body.SetActive(!minimized);
        }

        public void SetLocked(bool locked)
        {
            if (lockedMark != null) lockedMark.SetActive(locked);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            dragging = eventData.button == PointerEventData.InputButton.Left && OnHeader(eventData) && workspace.BeginPanelDrag(this, eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (dragging) workspace.DragPanel(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!dragging) return;

            dragging = false;
            workspace.EndPanelDrag(eventData);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Right && OnHeader(eventData)) workspace.ShowMenu(this, eventData.position, eventData.pressEventCamera);
        }

        private bool OnHeader(PointerEventData eventData) =>
            header != null && RectTransformUtility.RectangleContainsScreenPoint(header, eventData.pressPosition, eventData.pressEventCamera);
    }
}
