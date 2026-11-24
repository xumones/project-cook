using UnityEngine;

namespace ProjectCook.Music
{
    /// <summary>ออกเสียงตาม MusicPlayback ผ่าน AudioSource ตัวเดียวกัน และแจ้งกลับเมื่อเพลงจบ</summary>
    // ระยะและความดังเป็นค่าของ AudioSource เอง
    [RequireComponent(typeof(AudioSource))]
    public class MusicSpeaker : MonoBehaviour
    {
        private AudioSource source;
        private MusicPlayback playback;
        private DiscSO loaded;
        private int startCount;

        // ตำแหน่งเพลงล่าสุด ตอนฉากถูกซ่อน (ออกจากบ้าน) AudioSource หยุดและลืมตำแหน่ง เปิดกลับมาจึงเล่นต่อจากตรงนี้
        private float lastTime;
        private bool sounding;

        /// <summary>เวลาของเพลงตอนนี้ (วินาที) หยุดอยู่ก็ยังบอกจุดที่หยุด</summary>
        public float Time => sounding ? source.time : lastTime;

        /// <summary>ความยาวเพลง (วินาที) 0 = ไม่มีเพลง</summary>
        public float Length => source.clip != null ? source.clip.length : 0f;

        public void Seek(float seconds)
        {
            // เว้นท้ายไว้นิด ข้ามไปสุดเพลงพอดี AudioSource จะไม่ยอมรับตำแหน่ง
            lastTime = Mathf.Clamp(seconds, 0f, Mathf.Max(0f, Length - 0.1f));
            if (sounding) source.time = lastTime;
        }

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
        }

        public void Bind(MusicPlayback next)
        {
            if (playback != null) playback.Changed -= Apply;
            playback = next;
            loaded = null;
            if (playback != null) playback.Changed += Apply;
            Apply();
        }

        private void OnEnable() => Apply();

        private void OnDisable() => sounding = false;

        private void OnDestroy()
        {
            if (playback != null) playback.Changed -= Apply;
        }

        private void Update()
        {
            // ระหว่างหยุดเสียงทั้งเกม isPlaying อ่านไม่ได้ว่าเพลงจบจริงไหม
            if (!sounding || AudioListener.pause) return;

            if (source.isPlaying)
            {
                lastTime = source.time;
                return;
            }

            sounding = false;
            playback.HandleTrackEnded();
        }

        private void Apply()
        {
            if (playback == null || !isActiveAndEnabled) return;

            DiscSO disc = playback.Current;
            if (disc != loaded || startCount != playback.StartCount)
            {
                source.Stop();
                source.clip = disc != null ? disc.Clip : null;
                loaded = disc;
                startCount = playback.StartCount;
                lastTime = 0f;
                sounding = false;
            }

            bool shouldSound = playback.IsPlaying && source.clip != null;
            if (shouldSound && !sounding)
            {
                source.Play();
                source.time = lastTime;
            }
            else if (!shouldSound && sounding)
            {
                source.Pause();
            }
            sounding = shouldSound;
        }
    }
}
