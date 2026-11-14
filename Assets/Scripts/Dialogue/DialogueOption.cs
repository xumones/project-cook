using System;
using UnityEngine.Localization;

namespace ProjectCook.Dialogue
{
    /// <summary>ผลของตัวเลือก หน้าต่างคุยใช้เลือกไอคอน Speech = คำพูดทั่วไป ไม่มีไอคอน</summary>
    public enum DialogueOptionKind
    {
        Speech,
        Quest,
        Give,
        Shop,
        Leave
    }

    /// <summary>ตัวเลือกหนึ่งข้อในเมนูสนทนา ความสามารถของ NPC เป็นคนสร้างขึ้นมาตามสถานะตอนนั้น</summary>
    public class DialogueOption
    {
        public LocalizedString Label;

        public DialogueOptionKind Kind;

        /// <summary>คำตอบของ NPC หลังเลือก ปล่อย null ถ้าไม่ต้องตอบ อ่านหลัง OnSelected จึงตั้งค่าจากในนั้นได้</summary>
        public LocalizedString Response;

        public Action OnSelected;

        /// <summary>true = จบการคุยหลังตอบ แทนที่จะกลับไปเมนู</summary>
        public bool EndsDialogue;

        /// <summary>มุมกล้องตอนผู้พูดตอบตัวเลือกนี้ ปกติ = สายตาผู้เล่น ใช้มุมอื่นเฉพาะจังหวะที่อยากเน้น</summary>
        public DialogueShot Shot;
    }
}
