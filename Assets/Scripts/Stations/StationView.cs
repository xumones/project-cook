using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine;
using ProjectCook.Items;

namespace ProjectCook.Stations
{
    /// <summary>คำนวณว่าจุดในโลกตกตรงไหนบนจอของกล้องสถานี และอยู่ในช่องโปร่งของหน้าจอกระเป๋าไหม ใช้ทั้งเส้นใน Scene view และตัวตรวจข้อมูล</summary>
    // คิดจากเลนส์ของ CinemachineCamera เอง ไม่ต้องให้กล้องจริงย้ายมาก่อน จึงใช้ใน Editor ได้
    public static class StationView
    {
        /// <summary>สัดส่วนจอที่ใช้คิด เกมออกแบบสำหรับ PC 16:9 ก่อน</summary>
        public const float ReferenceAspect = 16f / 9f;

        // ระยะที่วาดกรอบช่องโปร่งใน Scene view (เมตร)
        private const float GizmoDistance = 1.5f;

        /// <summary>ตำแหน่งบนจอ (0–1 นับจากซ้ายล่าง) false = อยู่หลังกล้อง</summary>
        public static bool TryGetViewportPoint(CinemachineCamera camera, Vector3 world, out Vector2 viewport)
        {
            Transform view = camera.transform;
            Vector3 local = Quaternion.Inverse(view.rotation) * (world - view.position);
            viewport = default;
            if (local.z <= 0.001f) return false;

            float halfHeight = Mathf.Tan(camera.Lens.FieldOfView * 0.5f * Mathf.Deg2Rad);
            viewport = new Vector2(
                0.5f + local.x / (local.z * halfHeight * ReferenceAspect) * 0.5f,
                0.5f + local.y / (local.z * halfHeight) * 0.5f);
            return true;
        }

        public static bool IsInsideHole(CinemachineCamera camera, Rect hole, Vector3 world) =>
            TryGetViewportPoint(camera, world, out Vector2 viewport) && hole.Contains(viewport);

        /// <summary>เส้นจากกล้องผ่านขอบช่องโปร่ง และจุดวางแต่ละจุด เขียว = อยู่ในช่อง แดง = หลุดช่อง</summary>
        public static void DrawGizmos(CinemachineCamera camera, Rect hole, IEnumerable<PlacementPoint> points)
        {
            if (camera == null) return;

            Transform view = camera.transform;
            float halfHeight = Mathf.Tan(camera.Lens.FieldOfView * 0.5f * Mathf.Deg2Rad) * GizmoDistance;
            float halfWidth = halfHeight * ReferenceAspect;
            Vector3 Corner(float x, float y) => view.TransformPoint(new Vector3((x * 2f - 1f) * halfWidth, (y * 2f - 1f) * halfHeight, GizmoDistance));

            Vector3 a = Corner(hole.xMin, hole.yMin), b = Corner(hole.xMax, hole.yMin), c = Corner(hole.xMax, hole.yMax), d = Corner(hole.xMin, hole.yMax);
            Gizmos.color = new Color(1f, 0.8f, 0.2f);
            Gizmos.DrawLine(a, b); Gizmos.DrawLine(b, c); Gizmos.DrawLine(c, d); Gizmos.DrawLine(d, a);
            Gizmos.DrawLine(view.position, a); Gizmos.DrawLine(view.position, b); Gizmos.DrawLine(view.position, c); Gizmos.DrawLine(view.position, d);

            foreach (PlacementPoint point in points)
            {
                if (point == null) continue;

                Gizmos.color = IsInsideHole(camera, hole, point.transform.position) ? Color.green : Color.red;
                Gizmos.DrawSphere(point.transform.position, 0.02f);
            }
        }
    }
}
