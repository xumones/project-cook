using UnityEngine;
using ProjectCook.Inventory;

namespace ProjectCook.UI
{
    /// <summary>พื้นที่ว่างระหว่าง panel: ปล่อยของที่ลากมาตรงนี้ = ทิ้งลงฉากหน้าตัวผู้เล่น</summary>
    // ต้องมี Graphic ที่ Raycast Target เต็มพื้นที่ และอยู่ข้างหลัง panel ทุกตัวโดยไม่เป็นแม่ของ panel
    // ไม่งั้นปล่อยตรงส่วนของ panel ที่ไม่ใช่ปลายทางจะกลายเป็นทิ้ง
    public class DropZoneView : MonoBehaviour, IItemDropTarget, IItemDropLabel
    {
        [SerializeField] private string label = "Drop";

        public bool CanAccept(ItemDrag drag) => PlayerItemTransfer.Instance.Actions.CanDrop(drag.Source);

        public void Accept(ItemDrag drag) => PlayerItemTransfer.Instance.Actions.Drop(drag.Source);

        public bool TrySnapGhost(ItemDrag drag, RectTransform ghost) => false;

        public string LabelFor(ItemDrag drag) => label;
    }
}
