using UnityEngine;
using UnityEngine.InputSystem;
using ProjectCook.AI;
using ProjectCook.Core;
using ProjectCook.Items;
using ProjectCook.Player;
using Unity.Cinemachine;

namespace ProjectCook.Stations
{
    /// <summary>จุดที่ผู้เล่นเข้าไป "ใช้งาน" แล้วกล้องล็อกอยู่กับที่ (สถานีทำอาหาร เครื่องเล่นแผ่น ฯลฯ) จัดการกล้อง โหมดเกม เคอร์เซอร์ ปุ่มออก และเปิด/ปิดโมดูล</summary>
    public class Station : MonoBehaviour, IInteractable, IAimHintProvider, IStationModuleOwner, IOccupancy
    {
        [Header("Camera Settings")]
        [Tooltip("Cinemachine Virtual Camera ประจำสถานีนี้ ไม่ต้องมี PanTilt/InputAxisController ถ้าไม่อยากให้ผู้เล่นหันกล้องระหว่างใช้งาน")]
        [SerializeField] protected CinemachineCamera stationCamera;

        [Header("Input Settings")]
        [Tooltip("Action สำหรับกดออกจากสถานี (เช่น Cancel หรือ Escape)")]
        [SerializeField] private InputActionReference exitAction;

        [Tooltip("สถานีที่ใช้เมาส์กดปุ่ม UI ให้ปลดล็อกเคอร์เซอร์ตลอดที่อยู่ในสถานี")]
        [SerializeField] protected bool unlockCursor;

        [Header("Panel Hole")]
        [Tooltip("ช่องโปร่งบนหน้าจอกระเป๋าที่มองทะลุเห็นสถานี (สัดส่วนจอ 0–1 นับจากซ้ายล่าง) จัดกล้องให้จุดวางทุกจุดอยู่ในช่องนี้ เต็มจอ = ยังไม่ได้ตั้ง")]
        [SerializeField] private Rect panelHole = new Rect(0f, 0f, 1f, 1f);

        public Rect PanelHole => panelHole;

        public CinemachineCamera StationCamera => stationCamera;

        private readonly StationModuleGroup modules = new StationModuleGroup();

        protected bool isActive;

        /// <summary>ผู้เล่นกำลังใช้สถานีนี้ ตัวละคร AI จะไม่เข้ามาใช้ซ้อน</summary>
        public bool IsOccupied => isActive;

        protected virtual void Awake()
        {
            modules.Collect(this);

            // ค่าที่ Save ไว้ใน Scene ของกล้องสถานีจะเป็น enabled เสมอ ปิดไว้ก่อนกันมันแอบอ่าน mouse look ทั้งที่ยังไม่ได้เข้าสถานี
            CameraManager.SetLookInput(stationCamera, false);
        }

        public virtual AimHint GetAimHint() => AimHint.Use;

        /// <summary>สถานีที่มีเงื่อนไขก่อนเข้าใช้งานให้ Override แล้วเรียก EnterStation เอง</summary>
        public virtual void Interact()
        {
            EnterStation();
        }

        /// <summary>สลับกล้องมายังสถานีนี้ เปลี่ยนโหมดเกม แล้วสั่งเปิดโมดูลทั้งหมด</summary>
        public virtual void EnterStation()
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
        }

        /// <summary>สั่งปิดโมดูลทั้งหมด แล้วออกจากโหมดสถานีให้กล้องกลับมุมมองผู้เล่น</summary>
        public virtual void ExitStation()
        {
            if (!isActive) return;

            isActive = false;

            modules.ExitAll();

            if (unlockCursor) CursorManager.ReleaseUnlock(this);
            GameModeManager.Instance.Exit(this);
        }

        protected virtual void Update()
        {
            // หน้าต่างที่เปิดทับ (กระเป๋า) ปิดชุดปุ่ม Station อยู่ Esc จึงไปที่หน้าต่างก่อน
            if (isActive && exitAction.WasPressedThisFrame())
            {
                OnExitPressed();
            }
        }

        /// <summary>สถานีที่มีหลายชั้น (เช่น เตาที่เลือกภาชนะอยู่) Override เพื่อถอยทีละชั้น</summary>
        protected virtual void OnExitPressed()
        {
            ExitStation();
        }

        private void OnDrawGizmosSelected()
        {
            StationView.DrawGizmos(stationCamera, panelHole, GetComponentsInChildren<PlacementPoint>(true));
        }
    }
}
