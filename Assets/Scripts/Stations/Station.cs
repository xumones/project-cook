using UnityEngine;
using UnityEngine.InputSystem;
using ProjectCook.AI;
using ProjectCook.Core;
using ProjectCook.Items;
using ProjectCook.Player;
using Unity.Cinemachine;

namespace ProjectCook.Stations
{
    /// <summary>จุดที่ผู้เล่นเข้าไป "ใช้งาน" แล้วกล้องล็อกอยู่กับที่ (กระทะบนหัวเตา เขียง เครื่องเล่นแผ่น ฯลฯ) จัดการกล้อง โหมดเกม เคอร์เซอร์ ปุ่มออก และเปิด/ปิดโมดูล</summary>
    // การวางของไม่ต้องเข้าสถานี: หน้าต่างมุมมองในหน้าจอกระเป๋าเห็นจุดวางจากกล้องที่มองอยู่
    public class Station : MonoBehaviour, IInteractable, IAimHintProvider, IStationModuleOwner, IOccupancy
    {
        [Header("Camera Settings")]
        [Tooltip("Cinemachine Virtual Camera ประจำสถานีนี้ ไม่ต้องมี PanTilt/InputAxisController ถ้าไม่อยากให้ผู้เล่นหันกล้องระหว่างใช้งาน")]
        [SerializeField] private CinemachineCamera stationCamera;

        [Header("Input Settings")]
        [Tooltip("Action สำหรับกดออกจากสถานี (เช่น Cancel หรือ Escape)")]
        [SerializeField] private InputActionReference exitAction;

        [Tooltip("สถานีที่ใช้เมาส์กดปุ่ม UI ให้ปลดล็อกเคอร์เซอร์ตลอดที่อยู่ในสถานี")]
        [SerializeField] private bool unlockCursor;

        [Tooltip("จุดวางของสถานีนี้ (เช่น จุดวางกระทะบนหัวเตา) โมดูลของของที่วางอยู่ (PanController) ทำงานพร้อมสถานี ว่างได้ จุดต้องเป็นลูกของสถานี กด F ที่ของบนจุดจะได้เข้าสถานีนี้")]
        [SerializeField] private PlacementPoint seat;

        private readonly StationModuleGroup modules = new StationModuleGroup();

        // ของบนจุดเปลี่ยนได้ตลอด จึงหาใหม่ทุกครั้งที่เข้า
        private readonly StationModuleGroup seated = new StationModuleGroup();

        private bool isActive;

        /// <summary>ผู้เล่นกำลังใช้สถานีนี้ ตัวละคร AI จะไม่เข้ามาใช้ซ้อน</summary>
        public bool IsOccupied => isActive;

        private void Awake()
        {
            modules.Collect(this);

            // ค่าที่ Save ไว้ใน Scene ของกล้องสถานีจะเป็น enabled เสมอ ปิดไว้ก่อนกันมันแอบอ่าน mouse look ทั้งที่ยังไม่ได้เข้าสถานี
            CameraManager.SetLookInput(stationCamera, false);
        }

        public AimHint GetAimHint() => AimHint.Use;

        public void Interact() => EnterStation();

        /// <summary>สลับกล้องมายังสถานีนี้ เปลี่ยนโหมดเกม แล้วสั่งเปิดโมดูลทั้งหมด รวมโมดูลของของที่วางบนจุด</summary>
        public void EnterStation()
        {
            if (isActive) return;

            isActive = true;
            if (CameraManager.Instance != null)
            {
                CameraManager.Instance.SetStationCamera(stationCamera);
            }
            GameModeManager.Instance.Enter(this, GameMode.Station);
            if (unlockCursor) CursorManager.RequestUnlock(this);

            modules.EnterAll();
            seated.CollectAll(seat != null ? seat.FindItem() : null);
            seated.EnterAll();
        }

        /// <summary>สั่งปิดโมดูลทั้งหมด แล้วออกจากโหมดสถานีให้กล้องกลับมุมมองผู้เล่น</summary>
        public void ExitStation()
        {
            if (!isActive) return;

            isActive = false;

            modules.ExitAll();
            seated.ExitAll();
            seated.Clear();

            if (unlockCursor) CursorManager.ReleaseUnlock(this);
            GameModeManager.Instance.Exit(this);
        }

        private void Update()
        {
            // หน้าต่างที่เปิดทับ (กระเป๋า) ปิดชุดปุ่ม Station อยู่ Esc จึงไปที่หน้าต่างก่อน
            if (isActive && exitAction.WasPressedThisFrame()) ExitStation();
        }
    }
}
