using UnityEngine;
using ProjectCook.Items;

namespace ProjectCook.Music
{
    /// <summary>แผ่นเพลงหนึ่งใบ เป็นทั้งไอเทมที่เก็บได้และเพลงที่เล่นได้ เพิ่มเพลงใหม่ = สร้าง asset นี้ ใช้ prefab แผ่นร่วมกัน แล้ว Refresh ItemDatabase</summary>
    // ItemDatabase โหลดตั้งแต่เริ่มเกม ไฟล์เพลงต้องตั้ง Streaming ไม่งั้นทุกเพลงถูกโหลดเข้าหน่วยความจำ
    [CreateAssetMenu(fileName = "Disc_", menuName = "ProjectCook/Audio/Disc")]
    public class DiscSO : ItemDefinitionSO
    {
        [Header("Disc")]
        [SerializeField] private string title;
        [SerializeField] private AudioClip clip;
        [Tooltip("ปกแผ่น เว้นว่างได้ UI จะใช้ placeholder")]
        [SerializeField] private Sprite cover;

        public string Title => title;
        public AudioClip Clip => clip;
        public Sprite Cover => cover;
    }
}
