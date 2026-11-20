using UnityEngine;
using ProjectCook.Core;

namespace ProjectCook.Items
{
    /// <summary>สลับ collider ตามที่อยู่ของไอเทม: วางบนจุดวางตายตัวที่รับมัน = ล็อกนิ่งใช้ collider ละเอียด (ผิวโมเดล), อยู่ที่อื่น = ตกได้ใช้ collider หยาบ</summary>
    // Unity ให้ MeshCollider แบบเว้าอยู่ได้แค่กับของที่ล็อกนิ่ง กระทะจึงทอดอาหารบนผิวโมเดลได้เฉพาะตอนวางบนหัวเตา
    // ระหว่างวางบนจุด นับเป็นส่วนของสถานีเจ้าของจุด: แตะปุ่มใช้งาน = ใช้สถานีนั้น กดค้าง = หยิบ
    [RequireComponent(typeof(Item), typeof(Rigidbody))]
    public class SeatedCollider : MonoBehaviour, IInteractionRedirect
    {
        [Tooltip("collider ละเอียดที่ใช้ตอนวางบนจุด (เช่น MeshCollider ของกระทะ) ปิดไว้ใน prefab")]
        [SerializeField] private Collider[] seatedColliders;

        [Tooltip("collider หยาบที่ใช้ตอนตกหรือวางที่อื่น")]
        [SerializeField] private Collider[] looseColliders;

        [Tooltip("ห่างจากท่าของจุดไม่เกินนี้ถึงจะดูดเข้าจุด (เมตร)")]
        [SerializeField] private float snapDistance = 0.03f;

        [Tooltip("ต้องช้ากว่านี้ถึงจะดูดเข้าจุด (เมตร/วินาที) ของที่แค่ตกผ่านจะไม่ถูกจับ")]
        [SerializeField] private float snapSpeed = 0.3f;

        private Item item;
        private Rigidbody body;

        // จุดที่วางอยู่ null = ไม่ได้วางบนจุด
        private PlacementPoint seat;

        public bool IsSeated => seat != null;

        public IInteractable RedirectTarget => seat != null ? seat.GetComponentInParent<IInteractable>() : null;

        private void Awake()
        {
            item = GetComponent<Item>();
            body = GetComponent<Rigidbody>();
            SetSeat(null);
        }

        private void FixedUpdate()
        {
            if (IsSeated)
            {
                if (item.Location != ItemLocation.World) SetSeat(null);
                return;
            }

            if (item.Location != ItemLocation.World || body.linearVelocity.magnitude > snapSpeed) return;

            PlacementPoint found = FindSeat();
            if (found == null) return;

            body.isKinematic = true;
            body.position = found.transform.position;
            body.rotation = found.transform.rotation;
            transform.SetPositionAndRotation(found.transform.position, found.transform.rotation);
            SetSeat(found);
        }

        private PlacementPoint FindSeat()
        {
            float limit = snapDistance * snapDistance;
            foreach (PlacementPoint point in PlacementPoint.Active)
            {
                if (point.Kind != PlacementKind.Exact || !point.Accepts(item.Definition)) continue;
                if ((point.transform.position - transform.position).sqrMagnitude <= limit) return point;
            }
            return null;
        }

        // ลำดับสำคัญ: ล็อกนิ่งก่อนเปิดผิวโมเดล และปิดผิวโมเดลก่อนปล่อยให้ตก ไม่งั้น Unity ฟ้องว่า MeshCollider เว้าอยู่บนของที่ตกได้
        private void SetSeat(PlacementPoint next)
        {
            seat = next;
            bool seated = next != null;
            if (seated) body.isKinematic = true;

            foreach (Collider collider in seatedColliders) collider.enabled = seated;
            foreach (Collider collider in looseColliders) collider.enabled = !seated;

            if (!seated) body.isKinematic = false;
        }
    }
}
