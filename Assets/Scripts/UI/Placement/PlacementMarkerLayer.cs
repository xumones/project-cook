using System.Collections.Generic;
using UnityEngine;
using ProjectCook.Core;
using ProjectCook.Items;

namespace ProjectCook.UI
{
    /// <summary>แสดงเครื่องหมายของจุดวางที่อยู่ในภาพ เฉพาะตอนลากของอยู่และอยู่ในสถานี จุดนอกสถานีต้องกด F เข้าก่อน</summary>
    // วางบน RectTransform เต็มจอที่ไม่มี Graphic เอง อยู่ใต้เงาของที่ลากเสมอ
    public class PlacementMarkerLayer : MonoBehaviour
    {
        [SerializeField] private ItemDragController dragController;

        [Tooltip("เครื่องหมายต้นแบบ (ปิดไว้) เป็นลูกของ layer นี้")]
        [SerializeField] private PlacementMarkerView markerTemplate;

        [Tooltip("จุดที่ห่างจากกล้องเกินนี้ไม่แสดง (เมตร) กันจุดของสถานีข้างๆ โผล่มา")]
        [SerializeField] private float maxDistance = 3f;

        private readonly List<PlacementMarkerView> markers = new List<PlacementMarkerView>();

        private void LateUpdate()
        {
            ItemDrag drag = dragController.Current;
            Camera view = Camera.main;
            int shown = 0;

            if (drag != null && view != null && GameModeManager.Instance != null && GameModeManager.Instance.Contains(GameMode.Station))
            {
                foreach (PlacementPoint point in PlacementPoint.Active)
                {
                    if (!TryGetScreenPoint(view, point.transform.position, out Vector2 screen)) continue;

                    GetMarker(shown).Show(point, screen, null, drag);
                    shown++;
                }
            }

            for (int i = shown; i < markers.Count; i++)
            {
                markers[i].gameObject.SetActive(false);
            }
        }

        private bool TryGetScreenPoint(Camera view, Vector3 world, out Vector2 screen)
        {
            Vector3 projected = view.WorldToScreenPoint(world);
            screen = projected;
            return projected.z > 0f && projected.z <= maxDistance
                && projected.x >= 0f && projected.x <= Screen.width
                && projected.y >= 0f && projected.y <= Screen.height;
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
