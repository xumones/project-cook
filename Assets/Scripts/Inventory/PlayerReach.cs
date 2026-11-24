using UnityEngine;
using ProjectCook.Items;

namespace ProjectCook.Inventory
{
    /// <summary>ระยะมือของผู้เล่น: จุดวางไหนเอื้อมถึงจากที่ยืนและมองอยู่ (ใกล้อก ไม่มีอะไรบัง อยู่ในภาพ) ระบบไหนต้องการรู้ว่า "มือถึงไหม" ถามที่นี่</summary>
    // ใส่บนตัวผู้เล่น ระยะวัดจากอก ไม่ใช่กล้อง ในสถานีกล้องอยู่ใกล้จุดมากแต่ตัวผู้เล่นยืนที่เดิม
    public class PlayerReach : MonoBehaviour
    {
        [Tooltip("จุดที่ห่างจากอกเกินนี้เอื้อมไม่ถึง (เมตร)")]
        [SerializeField] private float reach = 1f;

        [Tooltip("ความสูงอกจากเท้า (เมตร) ของบนเคาน์เตอร์จึงไม่ถูกนับไกลเพราะความสูง")]
        [SerializeField] private float chestHeight = 1f;

        [Tooltip("layer ที่บังสายตา (พื้น ผนัง ตู้ เตา) ไม่ใส่ layer ของชิ้นเล็กที่ขยับได้ ของในมือ และตัวผู้เล่น")]
        [SerializeField] private LayerMask occluders = 1;

        [Tooltip("ของที่บังอยู่ห่างจากจุดไม่เกินนี้ไม่นับว่าบัง เช่น ขอบภาชนะรอบจุด (เมตร)")]
        [SerializeField] private float occlusionSlack = 0.25f;

        /// <summary>มีจุดวางที่เอื้อมถึงและอยู่ในภาพไหม (ไม่สนว่าถืออะไร)</summary>
        public bool AnyReachable(Camera view)
        {
            foreach (PlacementPoint point in PlacementPoint.Active)
            {
                if (CanReach(point, view, out _)) return true;
            }
            return false;
        }

        /// <summary>จุดนี้อยู่ในโลก ใกล้อก ไม่มีอะไรบังระหว่างกล้องกับจุด และอยู่ในภาพของกล้องไหม screen = ตำแหน่งบนจอ</summary>
        public bool CanReach(PlacementPoint point, Camera view, out Vector2 screen)
        {
            screen = default;
            if (view == null || !point.IsInWorld) return false;

            Vector3 world = point.transform.position;
            Vector3 chest = transform.position + Vector3.up * chestHeight;
            if ((world - chest).sqrMagnitude > reach * reach) return false;

            Vector3 viewport = view.WorldToViewportPoint(world);
            if (viewport.z <= 0f || viewport.x < 0f || viewport.x > 1f || viewport.y < 0f || viewport.y > 1f) return false;
            screen = view.ViewportToScreenPoint(viewport);

            Vector3 eye = view.transform.position;
            Vector3 toPoint = world - eye;
            float distance = toPoint.magnitude;
            if (distance <= occlusionSlack) return true;

            bool blocked = Physics.Raycast(eye, toPoint / distance, out RaycastHit hit, distance, occluders, QueryTriggerInteraction.Ignore);
            return !blocked || hit.distance >= distance - occlusionSlack;
        }
    }
}
