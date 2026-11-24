using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ProjectCook.Music
{
    /// <summary>แถบเวลาเพลงของลำโพงหนึ่งตัว คลิกหรือลากเพื่อข้ามไปจุดนั้น</summary>
    // ต้องมี Graphic ที่ Raycast Target เต็มแถบ
    [RequireComponent(typeof(RectTransform))]
    public class SongTimeBar : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        [Tooltip("ส่วนที่เล่นไปแล้ว ยืดด้วย anchor ต้องเป็นลูกของแถบ")]
        [SerializeField] private RectTransform fill;

        [SerializeField] private TMP_Text elapsedText;
        [SerializeField] private TMP_Text lengthText;

        private MusicSpeaker speaker;
        private int shownSecond = -1;
        private int shownLength = -1;

        public void Bind(MusicSpeaker target)
        {
            speaker = target;
            shownSecond = shownLength = -1;
        }

        private void Update()
        {
            if (speaker == null) return;

            fill.anchorMax = new Vector2(speaker.Length > 0f ? Mathf.Clamp01(speaker.Time / speaker.Length) : 0f, fill.anchorMax.y);
            ShowTime(elapsedText, speaker.Time, ref shownSecond);
            ShowTime(lengthText, speaker.Length, ref shownLength);
        }

        public void OnPointerDown(PointerEventData eventData) => SeekTo(eventData);

        public void OnDrag(PointerEventData eventData) => SeekTo(eventData);

        private void SeekTo(PointerEventData eventData)
        {
            if (speaker == null || eventData.button != PointerEventData.InputButton.Left) return;

            var rect = (RectTransform)transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position, eventData.pressEventCamera, out Vector2 local);
            speaker.Seek(Mathf.InverseLerp(rect.rect.xMin, rect.rect.xMax, local.x) * speaker.Length);
        }

        // เปลี่ยนข้อความเฉพาะตอนวินาทีเปลี่ยน ไม่สร้าง string ทุกเฟรม
        private static void ShowTime(TMP_Text label, float seconds, ref int shown)
        {
            int whole = Mathf.FloorToInt(seconds);
            if (whole == shown) return;

            shown = whole;
            label.text = $"{whole / 60}:{whole % 60:00}";
        }
    }
}
