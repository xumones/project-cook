using UnityEngine;
using UnityEngine.InputSystem;
using ProjectCook.Core;
using ProjectCook.Stations;

namespace ProjectCook.Cooking
{
    /// <summary>เลื่อนและเอียงกระทะด้วยปุ่มทิศทางระหว่างผู้เล่นเข้าสถานีย่อยของหัวเตา ออกแล้วกระทะกลับท่าเดิม</summary>
    // กระทะบนหัวเตาถูก SeatedCollider ล็อกนิ่งไว้แล้ว ท่าตั้งต้นคือท่าตอนเริ่มคุม ไม่ได้อ้างวัตถุแม่
    [RequireComponent(typeof(Rigidbody))]
    public class PanController : MonoBehaviour, IStationModule
    {
        [Header("Movement Settings")]
        [Tooltip("ความเร็วเลื่อนกระทะ (เมตร/วินาที)")]
        [SerializeField] private float moveSpeed = 1.5f;

        [Tooltip("กระทะตามตำแหน่งเป้าหมายเร็วแค่ไหน ยิ่งมากยิ่งไว")]
        [SerializeField] private float smoothSpeed = 15f;

        [Tooltip("เลื่อนได้ไกลสุดจากจุดเริ่มในแนว X และ Z (เมตร)")]
        [SerializeField] private Vector2 moveBounds = new Vector2(0.3f, 0.3f);

        [Header("Height Settings")]
        [Tooltip("ยกกระทะขึ้นเท่านี้ตอนเริ่มใช้ (เมตร)")]
        [SerializeField] private float startHeightOffset = 0.05f;

        [Header("Tilt Settings")]
        [Tooltip("มุมเอียงสูงสุดแต่ละทิศ (องศา)")]
        [SerializeField] private float maxTiltAngle = 12f;

        [Tooltip("กระทะเอียงตามเร็วแค่ไหน ยิ่งมากยิ่งไว")]
        [SerializeField] private float tiltSmoothSpeed = 12f;

        [Tooltip("ปล่อยปุ่มแล้วกระทะกลับมาราบ")]
        [SerializeField] private bool autoCenterRotationOnRelease = true;

        [Header("Input Settings")]
        [Tooltip("ปุ่มทิศทาง (Vector2)")]
        [SerializeField] private InputActionReference moveAction;

        private Rigidbody panRigidbody;
        private Camera cachedMainCamera;

        // ท่าตอนเริ่มคุม ระยะเลื่อนวัดในแกนของท่านี้
        private Vector3 homePosition;
        private Quaternion homeRotation;

        private Vector3 offset;
        private Quaternion targetRotation;

        private bool isControllerActive;
        private bool isResetting;

        private Camera GetMainCamera()
        {
            if (cachedMainCamera == null) cachedMainCamera = Camera.main;
            return cachedMainCamera;
        }

        private void Awake()
        {
            panRigidbody = GetComponent<Rigidbody>();
            panRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
        }

        public void OnStationEnter()
        {
            // คุมได้เฉพาะกระทะที่วางบนจุดแล้ว (SeatedCollider ล็อกนิ่งให้) กระทะที่ตกได้ขยับด้วย MovePosition ไม่ได้
            if (!panRigidbody.isKinematic) return;

            // คุมต่อระหว่างกำลังกลับที่ ใช้ท่าตั้งต้นเดิม ไม่งั้นท่าที่ยังยกค้างจะกลายเป็นท่าใหม่
            if (!isResetting)
            {
                homePosition = transform.position;
                homeRotation = transform.rotation;
            }

            isControllerActive = true;
            isResetting = false;
            offset = Vector3.up * startHeightOffset;
            targetRotation = homeRotation;
        }

        public void OnStationExit()
        {
            if (!isControllerActive) return;

            isControllerActive = false;
            isResetting = true;
        }

        private void Update()
        {
            if (!isControllerActive) return;

            // เปิดหน้าต่างทับสถานีอยู่ ชุดปุ่ม Station ปิด ค่าเป็นศูนย์ กระทะจึงคืนมุมเหมือนปล่อยปุ่ม
            Vector2 input = moveAction.ReadValue<Vector2>();
            if (input.sqrMagnitude > 0.001f)
            {
                // ทิศอ้างอิง = กล้องที่มองอยู่ (Cinemachine ย้าย Camera.main มาที่กล้องสถานีแล้ว)
                Camera mainCam = GetMainCamera();
                Transform refTrans = mainCam != null ? mainCam.transform : transform;
                Vector3 forward = Vector3.ProjectOnPlane(refTrans.forward, Vector3.up).normalized;
                Vector3 right = Vector3.ProjectOnPlane(refTrans.right, Vector3.up).normalized;

                Vector3 worldMove = (forward * input.y + right * input.x) * (moveSpeed * Time.deltaTime);
                offset += Quaternion.Inverse(homeRotation) * worldMove;
                offset.x = Mathf.Clamp(offset.x, -moveBounds.x, moveBounds.x);
                offset.y = startHeightOffset;
                offset.z = Mathf.Clamp(offset.z, -moveBounds.y, moveBounds.y);

                // เอียงตามทิศที่กล้องมอง ดันไปทางไหน ขอบกระทะฝั่งนั้นต่ำลง
                targetRotation = Quaternion.AngleAxis(input.y * maxTiltAngle, right)
                    * Quaternion.AngleAxis(-input.x * maxTiltAngle, forward)
                    * homeRotation;
            }
            else if (autoCenterRotationOnRelease)
            {
                targetRotation = homeRotation;
            }
        }

        private void FixedUpdate()
        {
            if (isControllerActive)
            {
                MoveTowards(homePosition + homeRotation * offset, targetRotation);
            }
            else if (isResetting)
            {
                MoveTowards(homePosition, homeRotation);

                bool posReached = (transform.position - homePosition).sqrMagnitude < 0.00001f;
                bool rotReached = Quaternion.Angle(transform.rotation, homeRotation) < 0.1f;
                if (posReached && rotReached)
                {
                    ApplyPhysicsTransform(homePosition, homeRotation);
                    isResetting = false;
                }
            }
        }

        private void MoveTowards(Vector3 position, Quaternion rotation)
        {
            ApplyPhysicsTransform(
                Vector3.Lerp(transform.position, position, Time.fixedDeltaTime * smoothSpeed),
                Quaternion.Slerp(transform.rotation, rotation, Time.fixedDeltaTime * tiltSmoothSpeed));
        }

        // ย้ายผ่าน MovePosition/MoveRotation ของที่วางบนกระทะจึงถูกพาไปด้วยตามฟิสิกส์ ไม่วาร์ปทะลุ
        private void ApplyPhysicsTransform(Vector3 position, Quaternion rotation)
        {
            panRigidbody.MovePosition(position);
            panRigidbody.MoveRotation(rotation);
        }
    }
}
