using UnityEngine;
using ProjectCook.Inventory;

namespace ProjectCook.UI
{
    /// <summary>ของที่กำลังลากอยู่ ปลายทางอ่านไปตัดสินว่ารับได้ไหมและวางตรงไหน</summary>
    public class ItemDrag
    {
        public ItemSource Source;
        public bool Rotated;

        /// <summary>ระยะจากมุมซ้ายบนของของถึงจุดที่จับ (x ขวา y ลง)</summary>
        public Vector2 GrabOffset;

        /// <summary>true = จับกลางของเสมอ (ลากจากช่องมือหรือช่องกระเป๋า ซึ่งไม่มีขนาดในตาราง)</summary>
        public bool GrabCentered;

        public Vector2 Pointer;
        public Camera EventCamera;
    }

    /// <summary>ที่ที่ปล่อยของที่ลากลงได้ (ตาราง ช่องมือ ช่องกระเป๋า พื้นที่ว่าง = ทิ้ง) ตัวคุมการลากไม่ต้องรู้ว่าปลายทางคืออะไร</summary>
    // ต้องอยู่บน GameObject ที่มี Graphic เปิด Raycast Target หรือเป็นลูกของมัน
    public interface IItemDropTarget
    {
        bool CanAccept(ItemDrag drag);

        void Accept(ItemDrag drag);

        /// <summary>จัดเงาให้ตรงจุดที่จะลงจริง false = ปลายทางนี้ไม่จัด ให้เงาตามเมาส์</summary>
        bool TrySnapGhost(ItemDrag drag, RectTransform ghost);
    }

    /// <summary>ปลายทางที่ไม่มีรูปร่างให้เห็น (พื้นที่ว่าง = ทิ้ง) บอกคำบนเงาให้ผู้เล่นรู้ก่อนปล่อย</summary>
    public interface IItemDropLabel
    {
        string LabelFor(ItemDrag drag);
    }
}
