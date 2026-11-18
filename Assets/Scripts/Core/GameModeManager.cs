using System;
using UnityEngine;

namespace ProjectCook.Core
{
    /// <summary>แหล่งความจริงเดียวว่าเกมอยู่โหมดไหน โหมดซ้อนกันได้: ระบบที่เข้าทีหลังอยู่ชั้นบน ออกแล้วกลับไปโหมดชั้นล่างเอง</summary>
    public class GameModeManager : SceneSingleton<GameModeManager>
    {
        private readonly ModeStack layers = new ModeStack();

        /// <summary>โหมดชั้นบนสุด ไม่มีชั้นไหนเลย = เดินสำรวจ ชุดปุ่มที่ใช้ได้ตามโหมดนี้ (InputContextSwitcher)</summary>
        public GameMode CurrentMode => layers.Current;

        /// <summary>มีการเข้าหรือออกโหมดชั้นใดก็ได้ ส่งโหมดบนสุดมาให้</summary>
        // static: ผู้ฟังสมัครใน OnEnable ถอนใน OnDisable ได้เลยโดยไม่ต้องจำ Instance (ตอนปิดเกม Instance เป็น null ก่อน)
        // ประกาศได้จากคลาสนี้เท่านั้น จึงไม่มีใครปลอมการเปลี่ยนโหมดได้ ค่าปัจจุบันอ่านจาก Instance.CurrentMode
        public static event Action<GameMode> ModeChanged;

        /// <summary>มีโหมดนี้อยู่ชั้นใดชั้นหนึ่งไหม เช่น เปิดกระเป๋าทับสถานี สถานียังนับว่าอยู่</summary>
        public bool Contains(GameMode mode) => layers.Contains(mode);

        /// <summary>เข้าโหมดในนามของ owner เป็นชั้นบนสุด ถ้า owner มีชั้นอยู่แล้วจะถูกแทนที่</summary>
        public void Enter(UnityEngine.Object owner, GameMode mode)
        {
            layers.Enter(owner, mode);
            NotifyChanged();
        }

        /// <summary>ออกจากโหมดของ owner ไม่ว่าจะอยู่ชั้นไหน</summary>
        public void Exit(UnityEngine.Object owner)
        {
            if (layers.Exit(owner)) NotifyChanged();
        }

        // เจ้าของที่ถูกทำลายโดยไม่ได้ออก (เช่น อยู่ในฉากที่ถูกปลด) จะทำให้เกมค้างโหมดนั้นตลอด จึงตัดทิ้งเองแล้วเตือนให้ไปแก้ที่เจ้าของ
        private void LateUpdate()
        {
            // เช็คก่อน ส่ง WarnLeftover เป็น delegate จะสร้างวัตถุใหม่ทุกเฟรม
            if (layers.HasDestroyedOwner && layers.RemoveDestroyed(WarnLeftover) > 0) NotifyChanged();
        }

        private void WarnLeftover(string ownerName, GameMode mode) =>
            Debug.LogWarning($"[GameModeManager] {ownerName} ถูกทำลายโดยไม่ได้ออกจากโหมด {mode} ตัดชั้นนี้ทิ้งแล้ว", this);

        private void NotifyChanged() => ModeChanged?.Invoke(CurrentMode);
    }
}
