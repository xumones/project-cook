using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine;
using ProjectCook.Items;
using ProjectCook.Player;

namespace ProjectCook.Stations
{
    /// <summary>สถานีย่อยภายใน MainStation (หัวเตา แผ่นทอด ฯลฯ) มีมุมกล้องของตัวเอง โมดูลลูกที่ทำงานเฉพาะตอนผู้เล่นเลือกเข้ามา และโมดูลของของที่วางอยู่บนจุดของมัน</summary>
    public class SubStation : MonoBehaviour, IStationModuleOwner
    {
        [Tooltip("มุมกล้องตอนใช้งานสถานีย่อยนี้ ห้ามเป็นลูกของชิ้นที่ขยับได้ ไม่งั้นกล้องสั่นตาม")]
        [SerializeField] private CinemachineCamera viewCamera;

        [Tooltip("จุดวางของสถานีย่อยนี้ (เช่น จุดวางกระทะบนหัวเตา) โมดูลของของที่วางอยู่ทำงานพร้อมสถานีย่อย ว่างได้")]
        [SerializeField] private PlacementPoint seat;

        [Tooltip("ช่องโปร่งบนหน้าจอกระเป๋าตอนอยู่ในสถานีย่อยนี้ (สัดส่วนจอ 0–1 นับจากซ้ายล่าง) จุดวางต้องอยู่ในช่องนี้ เต็มจอ = ยังไม่ได้ตั้ง")]
        [SerializeField] private Rect panelHole = new Rect(0f, 0f, 1f, 1f);

        public Rect PanelHole => panelHole;

        private readonly StationModuleGroup modules = new StationModuleGroup();

        // ของบนจุดเปลี่ยนได้ตลอด จึงหาใหม่ทุกครั้งที่เข้า
        private readonly StationModuleGroup seated = new StationModuleGroup();

        public CinemachineCamera ViewCamera => viewCamera;

        public PlacementPoint Seat => seat;

        private void Awake()
        {
            modules.Collect(this);

            // กล้องที่ Save ไว้ใน Scene เปิดรับ mouse look อยู่ ปิดไว้จนกว่าจะถูกเลือก
            CameraManager.SetLookInput(viewCamera, false);
        }

        public void Enter()
        {
            modules.EnterAll();
            seated.CollectAll(seat != null ? seat.FindItem() : null);
            seated.EnterAll();
        }

        public void Exit()
        {
            modules.ExitAll();
            seated.ExitAll();
            seated.Clear();
        }

        private void OnDrawGizmosSelected()
        {
            StationView.DrawGizmos(viewCamera, panelHole, PlacementPoints());
        }

        /// <summary>จุดวางที่ต้องเห็นจากกล้องของสถานีย่อยนี้: จุดของตัวเองกับจุดลูก</summary>
        public List<PlacementPoint> PlacementPoints()
        {
            var points = new List<PlacementPoint>(GetComponentsInChildren<PlacementPoint>(true));
            if (seat != null && !points.Contains(seat)) points.Add(seat);
            return points;
        }
    }
}
