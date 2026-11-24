using UnityEngine;
using ProjectCook.Inventory;
using ProjectCook.Music;

namespace ProjectCook.Stations
{
    /// <summary>เครื่องเล่นของห้องสะสมเพลง: เล่นเพลงในคลัง ได้ยินเฉพาะในระยะ และเป็นที่ใส่แผ่นเข้าคลัง ระหว่างใช้งานเสียงเป็น 2D</summary>
    // เป็น prefab ครบในตัว ไม่อ้างของในฉาก ย้ายไปฉากไหนก็ใช้ได้ ระยะที่ได้ยินตั้งที่ AudioSource
    [RequireComponent(typeof(AudioSource), typeof(MusicSpeaker))]
    public class DiscPlayer : MonoBehaviour, IStationModule
    {
        [SerializeField] private bool playOnStart = true;

        [Header("Spatial Blend")]
        [Tooltip("ระยะเวลาไล่เสียงจาก 3D เป็น 2D ตอนเข้าใช้งานและกลับตอนออก (วินาที)")]
        [SerializeField] private float blendDuration = 0.3f;

        private AudioSource source;

        // ค่า 3D เดิมจาก Inspector ใช้เป็นปลายทางตอนออกจากสถานี
        private float worldSpatialBlend;
        private float targetSpatialBlend;

        private MusicPlayback playback;

        // สร้างตอนถูกถามครั้งแรก ไม่ต้องสนว่า Start ของใครมาก่อน คลังอยู่ใน Core ซึ่งพร้อมแล้วก่อน Start
        public MusicPlayback Playback => playback ??= new MusicPlayback(MusicLibrary.Instance.Collection.Discs);

        public MusicSpeaker Speaker { get; private set; }

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            Speaker = GetComponent<MusicSpeaker>();
            worldSpatialBlend = source.spatialBlend;
            targetSpatialBlend = worldSpatialBlend;
        }

        private void Start()
        {
            Speaker.Bind(Playback);
            if (playOnStart) Playback.TogglePlay();
        }

        private void Update()
        {
            if (Mathf.Approximately(source.spatialBlend, targetSpatialBlend)) return;

            float step = blendDuration > 0f ? Time.deltaTime / blendDuration : 1f;
            source.spatialBlend = Mathf.MoveTowards(source.spatialBlend, targetSpatialBlend, step);
        }

        /// <summary>แผ่นใหม่ที่ผู้เล่นพกมาและใส่ได้</summary>
        public int CountNewDiscs() => MusicLibrary.Instance.Collection.CountNewIn(PlayerInventory.Instance.Storage);

        /// <summary>ใส่แผ่นใหม่ทั้งหมดที่พกมาเข้าคลัง ใส่แล้วเอาออกไม่ได้</summary>
        public void InsertNewDiscs() => MusicLibrary.Instance.Collection.TakeNewFrom(PlayerInventory.Instance.Storage);

        public void OnStationEnter()
        {
            targetSpatialBlend = 0f;
        }

        public void OnStationExit()
        {
            targetSpatialBlend = worldSpatialBlend;
        }
    }
}
