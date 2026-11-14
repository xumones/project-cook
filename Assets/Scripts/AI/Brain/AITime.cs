using UnityEngine;

namespace ProjectCook.AI
{
    /// <summary>นาฬิกาของ AI แยกจากเวลาเกม หน้า debug เร่งหรือหยุด AI ได้โดยไม่แตะ Time.timeScale</summary>
    // เดินตามเวลาเกมคูณ Scale นับครั้งเดียวต่อเฟรม ทุกระบบที่ถามในเฟรมเดียวกันจึงได้ค่าเดียวกัน
    public static class AITime
    {
        private static float scale = 1f;
        private static float now;
        private static int frame = -1;

        /// <summary>1 = ปกติ 0 = หยุด AI ทั้งหมด</summary>
        public static float Scale
        {
            get => scale;
            set => scale = Mathf.Max(0f, value);
        }

        public static float DeltaTime
        {
            get
            {
                Advance();
                return Time.deltaTime * scale;
            }
        }

        /// <summary>วินาทีของ AI ตั้งแต่เริ่มเล่น</summary>
        public static float Now
        {
            get
            {
                Advance();
                return now;
            }
        }

        private static void Advance()
        {
            if (frame == Time.frameCount) return;

            frame = Time.frameCount;
            now += Time.deltaTime * scale;
        }

        // เริ่มเล่นใหม่ทุกครั้งต้องกลับเป็นปกติ แม้ปิด Domain Reload ไว้
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetClock()
        {
            scale = 1f;
            now = 0f;
            frame = -1;
        }
    }
}
