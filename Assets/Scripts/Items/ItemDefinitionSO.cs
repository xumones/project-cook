using UnityEngine;
using UnityEngine.Localization;

namespace ProjectCook.Items
{
    /// <summary>ข้อมูลประจำชนิดของไอเทม ของทุกชิ้นที่เป็นชนิดเดียวกันใช้ไฟล์นี้ร่วมกัน</summary>
    [CreateAssetMenu(fileName = "ItemDefinition_", menuName = "ProjectCook/Items/Item Definition")]
    public class ItemDefinitionSO : ScriptableObject
    {
        [Header("General Info")]
        [Tooltip("รหัสอ้างอิงไอเทม ห้ามซ้ำกัน (เช่น pork_chop, plate)")]
        [SerializeField] private string itemId;

        [Tooltip("ชื่อไอเทมที่แสดงใน UI")]
        [SerializeField] private LocalizedString displayName;

        [Tooltip("Prefab ของไอเทมชนิดนี้ ทุกระบบที่สร้างไอเทมต้องอ้างจากตรงนี้ที่เดียว")]
        [SerializeField] private GameObject prefab;

        [Header("Inventory")]
        [Tooltip("จำนวนช่องที่กินในตารางกระเป๋า (กว้าง x สูง) ตอนยังไม่หมุน")]
        [Min(1)]
        [SerializeField] private Vector2Int gridSize = Vector2Int.one;

        [Header("Placement")]
        [Tooltip("ป้ายความสามารถ จุดวางรับของตามป้ายเหล่านี้ (เช่น วัตถุดิบลงกระทะ จานลงที่วางจาน)")]
        [SerializeField] private ItemTagSO[] tags;

        [Header("Shop")]
        [Tooltip("ราคาซื้อจากร้าน")]
        [Min(0)]
        [SerializeField] private int price;

        public string ItemId => itemId;
        public LocalizedString DisplayName => displayName;
        public GameObject Prefab => prefab;
        public Vector2Int GridSize => gridSize;
        public int Price => price;

        /// <summary>เก็บเข้าที่เก็บทั่วไปได้ (prefab มี StorableItem) ของที่ถือได้อย่างเดียว เช่นจาน เป็น false</summary>
        public bool IsStorable => prefab != null && prefab.TryGetComponent(out StorableItem _);

        /// <summary>ถือเข้ามือได้ (prefab มี EquippableItem) ของชิ้นเดียวเป็นได้ทั้งเก็บได้และถือได้</summary>
        public bool IsHoldable => prefab != null && prefab.TryGetComponent(out EquippableItem _);

        public bool HasTag(ItemTagSO tag) => tag != null && tags != null && System.Array.IndexOf(tags, tag) >= 0;

        /// <summary>ชื่อตามภาษาที่เลือกอยู่ ยังไม่ได้ตั้งชื่อ = ใช้รหัสแทน</summary>
        public string GetDisplayName() =>
            displayName != null && !displayName.IsEmpty ? displayName.GetLocalizedString() : itemId;
    }
}
