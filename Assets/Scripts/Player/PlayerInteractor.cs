using UnityEngine;
using UnityEngine.InputSystem;
using ProjectCook.Core;

namespace ProjectCook.Player
{
    /// <summary>ผู้ฟังปุ่มปฏิสัมพันธ์ตัวเดียว: เป้าที่ใช้งานได้ (IInteractable) ใช้งานก่อน ไม่งั้นส่งให้ผู้ตัดสินการหยิบ</summary>
    // ของที่ทำได้สองอย่าง (IInteractionRedirect เช่น กระทะบนเตา): แตะ = ใช้งานสิ่งที่มันเป็นส่วนอยู่, กดค้าง = หยิบ
    // ของที่ทำได้อย่างเดียวทำทันทีตอนกด ไม่ต้องรอปล่อยปุ่ม
    public class PlayerInteractor : MonoBehaviour
    {
        [Header("Input Settings")]
        [SerializeField] private InputActionReference interactAction; // อ้างอิง Action จาก New Input System

        [Tooltip("ผู้ตัดสินการหยิบของ (ต้อง Implement IPickUpHandler)")]
        [SerializeField] private MonoBehaviour pickUpHandler;

        [Tooltip("กดค้างนานเท่านี้ถึงนับเป็นการหยิบ ใช้เฉพาะของที่ทำได้สองอย่าง (วินาที)")]
        [SerializeField] private float holdTime = 0.35f;

        private IPickUpHandler pickUp;

        // เป้าที่กดค้างรออยู่ null = ไม่ได้รอ
        private Collider pending;
        private IInteractable pendingUse;
        private float pressedAt;

        /// <summary>ความคืบหน้าของการกดค้าง 0–1 ไว้ให้ UI วาดวง 0 = ไม่ได้กดค้างอยู่</summary>
        public float HoldProgress => pending != null ? Mathf.Clamp01((Time.unscaledTime - pressedAt) / holdTime) : 0f;

        private void Awake()
        {
            pickUp = pickUpHandler as IPickUpHandler;
            if (pickUpHandler != null && pickUp == null)
            {
                Debug.LogError($"[PlayerInteractor] {pickUpHandler.name} ไม่ได้ Implement IPickUpHandler หยิบของจะไม่ทำงาน", this);
            }
        }

        private void Start()
        {
            if (interactAction == null || interactAction.action == null)
            {
                Debug.LogError("[PlayerInteractor] ยังไม่ได้ตั้ง Interact Action ปุ่มปฏิสัมพันธ์จะไม่ทำงาน", this);
            }

            if (PlayerAiming.Instance == null)
            {
                Debug.LogError("[PlayerInteractor] ไม่พบ PlayerAiming ใน Scene ปุ่มปฏิสัมพันธ์จะไม่ทำงาน", this);
            }
        }

        private void Update()
        {
            // เป้าที่ถูกทำลายระหว่างรอยังต้องเข้าไปล้าง ไม่งั้นค้างไว้ตลอด
            if (!ReferenceEquals(pending, null))
            {
                UpdatePending();
                return;
            }

            if (!interactAction.WasPressedThisFrame()) return;

            // ค้นหา component เฉพาะตอนกดปุ่ม ไม่ใช่ทุกเฟรม จึงไม่ต้องแคชผลไว้เอง
            Collider target = PlayerAiming.Instance != null ? PlayerAiming.Instance.Target : null;
            if (target == null) return;

            // ใช้งานมาก่อนหยิบ ของชิ้นเดียวที่ทำได้ทั้งสองอย่างจะถูกใช้งาน
            IInteractable interactable = target.GetComponentInParent<IInteractable>();
            if (interactable != null)
            {
                Use(interactable, target);
                return;
            }

            IInteractionRedirect redirect = target.GetComponentInParent<IInteractionRedirect>();
            IInteractable redirected = redirect != null ? redirect.RedirectTarget : null;
            if (redirected != null)
            {
                pending = target;
                pendingUse = redirected;
                pressedAt = Time.unscaledTime;
                return;
            }

            pickUp?.TryPickUp(target);
        }

        private void UpdatePending()
        {
            // เล็งหลุด หรือมีหน้าต่างเปิดทับจนชุดปุ่มปิด (ปุ่มจะอ่านว่าปล่อย) = ยกเลิก ไม่นับเป็นการแตะ
            // เทียบตัวจริง ของที่ถูกทำลายระหว่างกดค้างจะนับว่าเล็งหลุด
            bool stillAiming = pending != null && PlayerAiming.Instance != null && ReferenceEquals(PlayerAiming.Instance.Target, pending);
            bool exploring = GameModeManager.Instance == null || GameModeManager.Instance.CurrentMode == GameMode.Exploring;
            if (!stillAiming || !exploring)
            {
                pending = null;
                return;
            }

            if (interactAction.IsPressed())
            {
                if (Time.unscaledTime - pressedAt < holdTime) return;

                Collider held = pending;
                pending = null;
                pickUp?.TryPickUp(held);
                return;
            }

            // ปล่อยก่อนครบเวลา = แตะ
            Collider tapped = pending;
            pending = null;
            Use(pendingUse, tapped);
        }

        private static void Use(IInteractable interactable, Collider aimed)
        {
            if (interactable is IAimedInteractable aimedInteractable) aimedInteractable.Interact(aimed);
            else interactable.Interact();
        }
    }
}
