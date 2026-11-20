using UnityEngine;
using ProjectCook.Items;

namespace ProjectCook.Cooking
{
    /// <summary>หัวเตาหนึ่งหัว ส่งระดับไฟจากลูกบิดไปเป็นความร้อนของภาชนะที่วางอยู่บนจุดวางของหัวเตา</summary>
    // ถามจุดวางทุกเฟรมเหมือนอ่านลูกบิด ภาชนะยกเข้าออกได้ตลอดโดยไม่ต้องมีใครแจ้ง
    public class StoveBurner : MonoBehaviour
    {
        [SerializeField] private StoveKnob knob;

        [Tooltip("จุดวางภาชนะบนหัวเตา รัศมีต้องครอบระยะที่กระทะเลื่อนได้ตอนคุม ไม่งั้นไฟดับระหว่างเลื่อน")]
        [SerializeField] private PlacementPoint seat;

        private HeatingFoodContainer occupant;

        private void Update()
        {
            HeatingFoodContainer current = FindOccupant();
            if (current != occupant)
            {
                // ภาชนะที่ยกออกไปแล้วต้องเลิกร้อน ไม่งั้นค้างระดับไฟล่าสุด
                if (occupant != null) occupant.HeatInput = 0f;
                occupant = current;
            }

            if (occupant != null && knob != null) occupant.HeatInput = knob.NormalizedLevel;
        }

        private HeatingFoodContainer FindOccupant()
        {
            Item item = seat != null ? seat.FindItem() : null;
            return item != null ? item.GetComponentInChildren<HeatingFoodContainer>() : null;
        }
    }
}
