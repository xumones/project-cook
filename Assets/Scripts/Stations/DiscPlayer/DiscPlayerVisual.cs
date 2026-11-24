using UnityEngine;
using ProjectCook.Music;

namespace ProjectCook.Stations
{
    /// <summary>ภาพของเครื่องเล่นแผ่นในฉาก: แผ่นหมุนตอนเล่น ปกเปลี่ยนตามเพลง และไฟที่ติดเฉพาะตอนใช้เครื่อง</summary>
    public class DiscPlayerVisual : MonoBehaviour, IStationModule
    {
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        [SerializeField] private DiscPlayer discPlayer;

        [Tooltip("ชิ้นที่หมุนรอบแกน Y ของตัวเอง ใส่แผ่นของโมเดลจริงแทนแผ่นชั่วคราวได้ ว่าง = ไม่หมุน")]
        [SerializeField] private Transform record;

        [Tooltip("ปกหน้าแผ่น ว่าง = ไม่แสดง")]
        [SerializeField] private Renderer cover;

        [Tooltip("ไฟส่องเครื่อง ติดเฉพาะตอนใช้เครื่อง ว่าง = ไม่มี")]
        [SerializeField] private Light stationLight;

        [Tooltip("ความเร็วหมุน (องศา/วินาที) 33 รอบต่อนาที = 200")]
        [SerializeField] private float spinSpeed = 200f;

        [Tooltip("เวลาเร่งจนเต็มความเร็วและชะลอจนหยุด (วินาที)")]
        [SerializeField] private float spinTime = 1.2f;

        private MusicPlayback playback;
        private MaterialPropertyBlock block;
        private float speed;

        private void Start()
        {
            block = new MaterialPropertyBlock();
            if (stationLight != null) stationLight.enabled = false;

            playback = discPlayer.Playback;
            playback.Changed += ShowCover;
            ShowCover();
        }

        private void OnDestroy()
        {
            if (playback != null) playback.Changed -= ShowCover;
        }

        private void Update()
        {
            if (record == null) return;

            float target = playback.IsPlaying ? spinSpeed : 0f;
            speed = Mathf.MoveTowards(speed, target, spinSpeed / Mathf.Max(spinTime, 0.01f) * Time.deltaTime);
            record.Rotate(0f, speed * Time.deltaTime, 0f, Space.Self);
        }

        private void ShowCover()
        {
            if (cover == null) return;

            DiscSO disc = playback.Current;
            cover.enabled = disc != null && disc.Cover != null;
            if (!cover.enabled) return;

            block.SetTexture(BaseMap, disc.Cover.texture);
            cover.SetPropertyBlock(block);
        }

        public void OnStationEnter()
        {
            if (stationLight != null) stationLight.enabled = true;
        }

        public void OnStationExit()
        {
            if (stationLight != null) stationLight.enabled = false;
        }
    }
}
