using UnityEngine;
using UnityEngine.EventSystems;

namespace ProjectCook.UI
{
    /// <summary>จุดจับที่มุม panel ลากแล้วขยายหรือย่อ panel โดยมุมตรงข้ามอยู่กับที่ การตัดสินขนาดส่งให้ PanelWorkspace</summary>
    // ต้องมี Graphic ที่ Raycast Target และเป็นลูกของ PanelView
    [RequireComponent(typeof(RectTransform))]
    public class PanelResizeHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Tooltip("มุมที่จุดนี้อยู่ (0,0) = ซ้ายล่าง (1,1) = ขวาบน")]
        [SerializeField] private Vector2Int corner = new Vector2Int(1, 0);

        private PanelView panel;
        private PanelWorkspace workspace;
        private bool resizing;

        private void Awake()
        {
            panel = GetComponentInParent<PanelView>(true);
            workspace = GetComponentInParent<PanelWorkspace>(true);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            resizing = eventData.button == PointerEventData.InputButton.Left && workspace.BeginPanelResize(panel, corner, eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (resizing) workspace.ResizePanel(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!resizing) return;

            resizing = false;
            workspace.EndPanelResize(eventData);
        }
    }
}
