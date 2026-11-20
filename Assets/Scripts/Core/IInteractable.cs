using UnityEngine;

namespace ProjectCook.Core
{
    /// <summary>สิ่งที่ผู้เล่นเล็งแล้วกดปุ่ม Interact ใส่ได้</summary>
    public interface IInteractable
    {
        void Interact();
    }

    /// <summary>ของที่ใช้งานแล้วอยากรู้ว่าเล็งโดนชิ้นไหน (เช่น เตาเข้าหน้ากระทะตรงๆ เมื่อเล็งกระทะ)</summary>
    public interface IAimedInteractable
    {
        void Interact(Collider aimed);
    }

    /// <summary>ของที่ตอนนี้นับเป็นส่วนหนึ่งของอย่างอื่น (เช่น กระทะที่วางบนเตา) แตะปุ่ม = ใช้งานสิ่งนั้น กดค้าง = หยิบของชิ้นนี้</summary>
    public interface IInteractionRedirect
    {
        /// <summary>null = ตอนนี้ไม่ได้เป็นส่วนของอะไร ใช้ปุ่มแบบปกติ</summary>
        IInteractable RedirectTarget { get; }
    }
}
