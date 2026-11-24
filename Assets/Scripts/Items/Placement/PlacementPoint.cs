using System.Collections.Generic;
using UnityEngine;
using ProjectCook.Core;

namespace ProjectCook.Items
{
    public enum PlacementKind
    {
        /// <summary>รับของชิ้นเดียว ของลงตรงตำแหน่งและมุมของจุดพอดี (ที่วางจาน หัวเตา)</summary>
        Exact,

        /// <summary>วงกลมรับได้หลายชิ้น ของเกิดเหนือจุดที่ว่างแล้วตกลงเอง (ในกระทะ บนจาน)</summary>
        Loose
    }

    /// <summary>จุดที่ผู้เล่นลากของมาวางได้ บอกแค่ว่ารับของชนิดนี้ไหม ว่างไหม และของจะลงตรงไหน คนสร้างของลงฉากคือ PlayerItemTransfer</summary>
    // วาง transform ที่ผิวที่ของจะลง แกน up ชี้ขึ้นจากผิว
    public class PlacementPoint : MonoBehaviour
    {
        [SerializeField] private PlacementKind kind;

        [Tooltip("ป้ายที่รับ ของต้องมีป้ายใดป้ายหนึ่ง ว่างไว้ = ไม่รับอะไรเลย")]
        [SerializeField] private ItemTagSO[] accepts;

        [Tooltip("Exact: รัศมีที่ถือว่ามีของวางอยู่แล้ว / Loose: รัศมีของวงที่สุ่มจุดลง (เมตร)")]
        [Min(0.01f)]
        [SerializeField] private float radius = 0.1f;

        [Tooltip("Loose: ความสูงเหนือผิวจริงที่ของเกิดแล้วตกลง (เมตร) ผิวหาจากการยิงเส้นลง ยิ่งสูงยิ่งเสี่ยงทะลุผิวบาง (ก้นกระทะ)")]
        [SerializeField] private float dropHeight = 0.03f;

        [Tooltip("Loose: ระยะห่างขั้นต่ำจากของที่อยู่ในวงแล้ว (เมตร) หาไม่ได้ก็ลงจุดที่สุ่มได้ล่าสุด")]
        [SerializeField] private float minSpacing = 0.06f;

        private const int SpotAttempts = 10;

        // ยิงเส้นหาผิวจากเหนือจุดเท่านี้ลงไปสองเท่า
        private const float SurfaceSearch = 0.25f;

        private static readonly List<PlacementPoint> active = new List<PlacementPoint>();
        private static readonly Collider[] overlapBuffer = new Collider[16];

        // ของที่จุดนี้ติดอยู่ (เช่น โซนบนจาน) ไม่นับว่าวางทับจุดตัวเอง
        private Item owner;

        /// <summary>จุดวางที่เปิดอยู่ทั้งหมด เครื่องหมายบนจอใช้หาจุดโดยไม่ต้องค้นทั้งฉาก</summary>
        public static IReadOnlyList<PlacementPoint> Active => active;

        public PlacementKind Kind => kind;

        /// <summary>จุดใช้งานได้ตอนนี้ไหม จุดบนของ (ในกระทะ บนจาน) ใช้ได้เฉพาะตอนของวางอยู่ในโลก ไม่ใช่ถืออยู่</summary>
        public bool IsInWorld => owner == null || owner.Location == ItemLocation.World;

        private void Awake()
        {
            owner = GetComponentInParent<Item>();
        }

        private void OnEnable() => active.Add(this);

        private void OnDisable() => active.Remove(this);

        public bool Accepts(ItemDefinitionSO definition)
        {
            if (definition == null || accepts == null) return false;

            foreach (ItemTagSO tag in accepts)
            {
                if (definition.HasTag(tag)) return true;
            }
            return false;
        }

        /// <summary>วางของชนิดนี้ลงตอนนี้ได้ไหม จุดต้องอยู่ในโลก โซนหลวมว่างเสมอ จุดตายตัวต้องไม่มีของที่จุดรับวางอยู่</summary>
        public bool CanPlace(ItemDefinitionSO definition) =>
            IsInWorld && Accepts(definition) && (kind == PlacementKind.Loose || FindItem() == null);

        /// <summary>ของที่จุดรับซึ่งวางอยู่ในรัศมีตอนนี้ (เช่น กระทะบนหัวเตา) ของอื่นที่หล่นอยู่แถวนั้นไม่นับ null = ว่าง</summary>
        public Item FindItem()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, radius, overlapBuffer, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Item item = overlapBuffer[i].GetComponentInParent<Item>();
                if (item != null && item != owner && item.Location == ItemLocation.World && Accepts(item.Definition)) return item;
            }
            return null;
        }

        /// <summary>ท่าที่ของจะเกิด จุดตายตัว = ท่าของจุด โซนหลวม = เหนือจุดว่างในวง หมุนสุ่มรอบแกนตั้ง</summary>
        public Pose GetPlacePose()
        {
            if (kind == PlacementKind.Exact) return new Pose(transform.position, transform.rotation);

            Vector3 up = transform.up;
            Quaternion rotation = Quaternion.AngleAxis(Random.Range(0f, 360f), up) * Quaternion.FromToRotation(Vector3.up, up);
            return new Pose(PickFreeSpot() + up * dropHeight, rotation);
        }

        // สุ่มในวงจนเจอจุดที่ผิวจริงข้างใต้ไม่มีของใกล้กว่า minSpacing หาไม่ได้ก็ใช้จุดสุดท้าย (ของจะกองทับกัน)
        private Vector3 PickFreeSpot()
        {
            Vector3 spot = transform.position;
            for (int attempt = 0; attempt < SpotAttempts; attempt++)
            {
                Vector2 offset = Random.insideUnitCircle * radius;
                spot = SurfaceBelow(transform.position + transform.rotation * new Vector3(offset.x, 0f, offset.y));
                if (!HasItemWithin(spot + transform.up * minSpacing * 0.5f, minSpacing)) return spot;
            }
            return spot;
        }

        // ผิวจริงตอนนี้ (กระทะขยับขึ้นลงได้ตอนเข้าสถานี) ไม่เจออะไร = ใช้ระดับของจุดเอง
        private Vector3 SurfaceBelow(Vector3 point)
        {
            Vector3 up = transform.up;
            int mask = ~GameLayers.PlayerAndHeldMask;
            return Physics.Raycast(point + up * SurfaceSearch, -up, out RaycastHit hit, SurfaceSearch * 2f, mask, QueryTriggerInteraction.Ignore)
                ? hit.point
                : point;
        }

        // เช็คจากฟิสิกส์ทุกครั้งแทนการจำไว้ ผู้เล่นหยิบของออกหรือวางคืนเองก็ยังได้ผลถูก
        private bool HasItemWithin(Vector3 center, float range)
        {
            int count = Physics.OverlapSphereNonAlloc(center, range, overlapBuffer, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Item item = overlapBuffer[i].GetComponentInParent<Item>();
                if (item != null && item != owner && item.Location == ItemLocation.World) return true;
            }
            return false;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(radius * 2f, 0.002f, radius * 2f));
            Gizmos.DrawLine(Vector3.zero, Vector3.up * (kind == PlacementKind.Loose ? dropHeight : radius));
        }
    }
}
