using UnityEngine;
using ProjectCook.Inventory;

namespace ProjectCook.UI
{
    /// <summary>ช่องทิ้งของ: ปล่อยของที่ลากมาที่นี่ = ทิ้งลงฉากตรงตัวผู้เล่น ทางเดียวที่ทิ้งของด้วยการลาก</summary>
    // ต้องมี Graphic ที่ Raycast Target เต็มพื้นที่ช่อง
    public class DropZoneView : MonoBehaviour, IItemDropTarget
    {
        public bool CanAccept(ItemDrag drag) => PlayerItemTransfer.Instance.Actions.CanDrop(drag.Source);

        public void Accept(ItemDrag drag) => PlayerItemTransfer.Instance.Actions.Drop(drag.Source);

        public bool TrySnapGhost(ItemDrag drag, RectTransform ghost) => false;
    }
}
