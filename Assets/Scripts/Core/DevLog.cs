using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace ProjectCook.Core
{
    /// <summary>log สำหรับนักพัฒนา ขึ้นใน Editor และ Development Build ส่วนเกมจริงถูกตัดทั้งบรรทัดตอน compile (ไม่สร้างข้อความด้วย)</summary>
    // ตั้งค่าผิดหรือข้อมูลเสียยังใช้ Debug.LogWarning/LogError ตามเดิม เพราะต้องเห็นแม้ในเกมจริง
    public static class DevLog
    {
        /// <summary>ผู้เล่นทำสิ่งนี้ไม่ได้ตามกติกาเกม (ไม่ใช่ข้อผิดพลาด) ออกมาเป็น "[ระบบ] action ไม่ได้: reason" คลิก log แล้วเลือก source ให้</summary>
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Refused(Object source, string action, string reason) =>
            Debug.Log($"[{source.GetType().Name}] {action} ไม่ได้: {reason}", source);
    }
}
