using UnityEngine;
using UnityEngine.InputSystem;
using ProjectCook.Core;
using ProjectCook.Items;
using ProjectCook.Player;

namespace ProjectCook.Stations
{
    /// <summary>สถานีหลักที่มีหลายสถานีย่อย (เช่น เตา) เข้าแล้วเห็นมุมรวม คลิกสถานีย่อยเพื่อเข้าไปใช้งาน Esc ถอยกลับมุมรวมก่อนออก</summary>
    // กดเข้าจากโลกขณะเล็งของของสถานีย่อย (กระทะบนหัวเตา) = เข้าสถานีย่อยนั้นตรงๆ ไม่ผ่านมุมรวม
    public class MainStation : Station, IAimedInteractable
    {
        [Header("Sub Stations")]
        [Tooltip("ปุ่มคลิกเลือกสถานีย่อยในมุมรวม")]
        [SerializeField] private InputActionReference selectAction;

        private SubStation current;
        private SubStation[] subStations;

        protected override void Awake()
        {
            base.Awake();
            subStations = GetComponentsInChildren<SubStation>(true);
        }

        public void Interact(Collider aimed)
        {
            Interact();
            if (isActive && current == null) TryEnterSubStation(aimed);
        }

        public override void ExitStation()
        {
            if (!isActive) return;

            ExitSubStation();
            base.ExitStation();
        }

        protected override void Update()
        {
            base.Update();

            if (isActive && current == null && selectAction.WasPressedThisFrame())
            {
                TryEnterSubStation(PlayerAiming.Instance != null ? PlayerAiming.Instance.Target : null);
            }
        }

        protected override void OnExitPressed()
        {
            if (current == null)
            {
                ExitStation();
                return;
            }

            ExitSubStation();
            if (CameraManager.Instance != null) CameraManager.Instance.SetStationCamera(stationCamera);
        }

        private void TryEnterSubStation(Collider target)
        {
            SubStation subStation = target != null ? target.GetComponentInParent<SubStation>() ?? FindBySeatedItem(target) : null;
            if (subStation == null || subStation.ViewCamera == null) return;

            current = subStation;
            if (CameraManager.Instance != null) CameraManager.Instance.SetStationCamera(subStation.ViewCamera);

            // สถานีย่อยเล็งกลางจอ เคอร์เซอร์ใช้เฉพาะมุมรวม
            if (unlockCursor) CursorManager.ReleaseUnlock(this);
            subStation.Enter();
        }

        // ของที่วางบนจุดของสถานีย่อย (กระทะ) ไม่ได้เป็นลูกของมัน คลิกของแล้วต้องหาเจ้าของจุดเอง
        private SubStation FindBySeatedItem(Collider target)
        {
            Item item = target.GetComponentInParent<Item>();
            if (item == null) return null;

            foreach (SubStation subStation in subStations)
            {
                if (subStation.Seat != null && subStation.Seat.FindItem() == item) return subStation;
            }
            return null;
        }

        private void ExitSubStation()
        {
            if (current == null) return;

            current.Exit();
            current = null;
            if (unlockCursor) CursorManager.RequestUnlock(this);
        }
    }
}
