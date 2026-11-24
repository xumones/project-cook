using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using ProjectCook.Inventory;
using ProjectCook.Items;

namespace ProjectCook.UI
{
    /// <summary>แสดงเครื่องหมายของจุดวางที่มือผู้เล่นเอื้อมถึง (PlayerReach) ในหน้าต่างมุมมอง ตอนลากของ ทุกโหมด</summary>
    // วางบน RectTransform เต็มจอที่ไม่มี Graphic เอง อยู่ใต้เงาของที่ลากเสมอ
    public class PlacementMarkerLayer : MonoBehaviour
    {
        [SerializeField] private ItemDragController dragController;

        [Tooltip("ระยะมือของผู้เล่น ตัดสินว่าจุดไหนเอื้อมถึง")]
        [SerializeField] private PlayerReach playerReach;

        [Tooltip("พื้นที่ข้างในของหน้าต่างมุมมอง ปิดอยู่ (ไม่มีจุดใกล้ หรือย่อ panel) = ไม่แสดงเครื่องหมาย จุดนอกหน้าต่างไม่แสดง กันเครื่องหมายบน panel อื่นแย่งการปล่อยของจากตาราง")]
        [FormerlySerializedAs("stationArea")]
        [SerializeField] private RectTransform viewArea;

        [Tooltip("เครื่องหมายต้นแบบ (ปิดไว้) เป็นลูกของ layer นี้")]
        [SerializeField] private PlacementMarkerView markerTemplate;

        private readonly List<PlacementMarkerView> markers = new List<PlacementMarkerView>();

        private void LateUpdate()
        {
            ItemDrag drag = dragController.Current;
            Camera view = Camera.main;
            int shown = 0;

            if (drag != null && playerReach != null && viewArea != null && viewArea.gameObject.activeInHierarchy)
            {
                foreach (PlacementPoint point in PlacementPoint.Active)
                {
                    if (!playerReach.CanReach(point, view, out Vector2 screen) || !RectTransformUtility.RectangleContainsScreenPoint(viewArea, screen, null)) continue;

                    GetMarker(shown).Show(point, screen, null, drag);
                    shown++;
                }
            }

            for (int i = shown; i < markers.Count; i++)
            {
                markers[i].gameObject.SetActive(false);
            }
        }

        private PlacementMarkerView GetMarker(int index)
        {
            if (index < markers.Count) return markers[index];

            PlacementMarkerView marker = Instantiate(markerTemplate, transform);
            markers.Add(marker);
            return marker;
        }
    }
}
