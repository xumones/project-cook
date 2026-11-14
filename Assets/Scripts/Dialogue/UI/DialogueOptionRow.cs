using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ProjectCook.Dialogue.UI
{
    /// <summary>ตัวเลือกหนึ่งข้อในหน้าต่างคุย: ไอคอน + ข้อความเต็มประโยค + แถบไฮไลต์ตอนถูกเลือก</summary>
    public class DialogueOptionRow : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI label;

        [Tooltip("ไม่มีภาพ = ช่องว่าง แต่ยังกันที่ไว้ให้ข้อความเริ่มตรงกัน")]
        [SerializeField] private Image icon;

        [SerializeField] private Graphic highlight;

        public void Show(string text, Sprite iconSprite)
        {
            label.text = text;
            icon.sprite = iconSprite;
            icon.enabled = iconSprite != null;
            gameObject.SetActive(true);
        }

        public void SetSelected(bool selected, Color color)
        {
            highlight.enabled = selected;
            label.color = color;
            icon.color = color;
        }
    }
}
