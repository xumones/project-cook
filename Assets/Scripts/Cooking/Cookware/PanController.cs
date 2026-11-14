using UnityEngine;
using UnityEngine.InputSystem;
using ProjectCook.Core;
using ProjectCook.Stations;

namespace ProjectCook.Cooking
{
    /// <summary>เลื่อนและเอียงกระทะบนเตาด้วยปุ่มทิศทาง ระหว่างอยู่ที่สถานี ออกแล้วกระทะกลับที่เดิม</summary>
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

        private Vector3 initialLocalPosition;
        private Quaternion initialLocalRotation;

        private Vector3 targetLocalPosition;
        private Quaternion targetLocalRotation;

        private bool isControllerActive = false;
        private bool isResetting = false;

        private Camera GetMainCamera()
        {
            if (cachedMainCamera == null) cachedMainCamera = Camera.main;
            return cachedMainCamera;
        }

        private void Awake()
        {
            panRigidbody = GetComponent<Rigidbody>();
            panRigidbody.isKinematic = true;
            panRigidbody.useGravity = false;
            panRigidbody.interpolation = RigidbodyInterpolation.Interpolate;

            initialLocalPosition = transform.localPosition;
            initialLocalRotation = transform.localRotation;

            targetLocalPosition = initialLocalPosition;
            targetLocalRotation = initialLocalRotation;
        }

        public void OnStationEnter()
        {
            SetControllerActive(true);
        }

        public void OnStationExit()
        {
            SetControllerActive(false);
        }

        private void SetControllerActive(bool active)
        {
            isControllerActive = active;
            if (!active)
            {
                ResetPanPosition();
            }
            else
            {
                isResetting = false;
                targetLocalPosition = initialLocalPosition + new Vector3(0f, startHeightOffset, 0f);
            }
        }

        private void ResetPanPosition()
        {
            targetLocalPosition = initialLocalPosition;
            targetLocalRotation = initialLocalRotation;
            isResetting = true;
        }

        private void Update()
        {
            if (isControllerActive)
            {
                // เปิดหน้าต่างทับสถานีอยู่ ชุดปุ่ม Station ปิด ค่าเป็นศูนย์ กระทะจึงคืนมุมเหมือนปล่อยปุ่ม
                Vector2 input = moveAction.ReadValue<Vector2>();

                if (input.sqrMagnitude > 0.001f)
                {
                    // ทิศอ้างอิง = กล้องที่มองอยู่ (Cinemachine ย้าย Camera.main มาที่กล้องสถานีแล้ว)
                    Camera mainCam = GetMainCamera();
                    Transform refTrans = mainCam != null ? mainCam.transform : transform;
                    Vector3 forward = Vector3.ProjectOnPlane(refTrans.forward, Vector3.up).normalized;
                    Vector3 right = Vector3.ProjectOnPlane(refTrans.right, Vector3.up).normalized;

                    Vector3 worldMoveDir = (forward * input.y) + (right * input.x);

                    Vector3 localMoveDir = transform.parent != null
                        ? transform.parent.InverseTransformDirection(worldMoveDir)
                        : worldMoveDir;

                    Vector3 moveDelta = localMoveDir * (moveSpeed * Time.deltaTime);
                    targetLocalPosition += moveDelta;

                    targetLocalPosition.x = Mathf.Clamp(
                        targetLocalPosition.x,
                        initialLocalPosition.x - moveBounds.x,
                        initialLocalPosition.x + moveBounds.x
                    );
                    targetLocalPosition.y = initialLocalPosition.y + startHeightOffset;
                    targetLocalPosition.z = Mathf.Clamp(
                        targetLocalPosition.z,
                        initialLocalPosition.z - moveBounds.y,
                        initialLocalPosition.z + moveBounds.y
                    );

                    // เอียงตามทิศที่กล้องมอง ดันไปทางไหน ขอบกระทะฝั่งนั้นต่ำลง
                    Quaternion tiltWorldRot = Quaternion.AngleAxis(input.y * maxTiltAngle, right) *
                                              Quaternion.AngleAxis(-input.x * maxTiltAngle, forward);

                    Transform parentTrans = transform.parent;
                    Quaternion initialWorldRot = parentTrans != null ? parentTrans.rotation * initialLocalRotation : initialLocalRotation;
                    Quaternion targetWorldRot = tiltWorldRot * initialWorldRot;

                    targetLocalRotation = parentTrans != null
                        ? Quaternion.Inverse(parentTrans.rotation) * targetWorldRot
                        : targetWorldRot;
                }
                else if (autoCenterRotationOnRelease)
                {
                    targetLocalRotation = initialLocalRotation;
                }
            }
        }

        private void FixedUpdate()
        {
            if (isControllerActive)
            {
                Vector3 newLocalPos = Vector3.Lerp(
                    transform.localPosition,
                    targetLocalPosition,
                    Time.fixedDeltaTime * smoothSpeed
                );

                Quaternion newLocalRot = Quaternion.Slerp(
                    transform.localRotation,
                    targetLocalRotation,
                    Time.fixedDeltaTime * tiltSmoothSpeed
                );

                ApplyPhysicsTransform(newLocalPos, newLocalRot);
            }
            else if (isResetting)
            {
                Vector3 newLocalPos = Vector3.Lerp(
                    transform.localPosition,
                    initialLocalPosition,
                    Time.fixedDeltaTime * smoothSpeed
                );

                Quaternion newLocalRot = Quaternion.Slerp(
                    transform.localRotation,
                    initialLocalRotation,
                    Time.fixedDeltaTime * tiltSmoothSpeed
                );

                ApplyPhysicsTransform(newLocalPos, newLocalRot);

                bool posReached = Vector3.SqrMagnitude(transform.localPosition - initialLocalPosition) < 0.00001f;
                bool rotReached = Quaternion.Angle(transform.localRotation, initialLocalRotation) < 0.1f;

                if (posReached && rotReached)
                {
                    ApplyPhysicsTransform(initialLocalPosition, initialLocalRotation);
                    isResetting = false;
                }
            }
        }

        // ย้ายผ่าน MovePosition/MoveRotation ของที่วางบนกระทะจึงถูกพาไปด้วยตามฟิสิกส์ ไม่วาร์ปทะลุ
        private void ApplyPhysicsTransform(Vector3 localPos, Quaternion localRot)
        {
            Transform parentTrans = transform.parent;
            Vector3 worldPos = parentTrans != null ? parentTrans.TransformPoint(localPos) : localPos;
            Quaternion worldRot = parentTrans != null ? parentTrans.rotation * localRot : localRot;

            panRigidbody.MovePosition(worldPos);
            panRigidbody.MoveRotation(worldRot);
        }
    }
}
