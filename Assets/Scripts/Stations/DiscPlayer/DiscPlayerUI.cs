using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ProjectCook.Inventory;
using ProjectCook.Music;

namespace ProjectCook.Stations
{
    /// <summary>หน้าจอเต็มจอของเครื่องเล่นแผ่น: ซ้ายเห็นเครื่องจริงกับแถวควบคุมเพลง ขวาเป็นชั้นปกและปุ่มใส่แผ่น แสดงเฉพาะตอนอยู่ในสถานี (เคอร์เซอร์เป็นหน้าที่ของ Station)</summary>
    public class DiscPlayerUI : MonoBehaviour, IStationModule
    {
        [Header("Source")]
        [SerializeField] private DiscPlayer discPlayer;
        [SerializeField] private Station station;

        [Header("Panel")]
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private SongTimeBar timeBar;
        [SerializeField] private DiscShelfView shelf;

        [Header("Buttons")]
        [SerializeField] private Button previousButton;
        [SerializeField] private Button playPauseButton;
        [SerializeField] private Button nextButton;

        [Tooltip("สลับวนทั้งคลัง / วนเพลงเดียว ต้องมีข้อความ TMP เป็นลูก")]
        [SerializeField] private Button loopButton;

        [SerializeField] private Button closeButton;

        [Tooltip("ปุ่มใส่แผ่น แสดงเฉพาะตอนพกแผ่นใหม่มา ต้องมีข้อความ TMP เป็นลูก")]
        [SerializeField] private Button insertButton;

        [Header("Play/Pause Icon")]
        [SerializeField] private Image playPauseIcon;
        [SerializeField] private Sprite playSprite;
        [SerializeField] private Sprite pauseSprite;

        // เปิดกระเป๋าทับสถานีแล้วย้ายแผ่นได้ จึงต้องฟังกระเป๋าด้วย
        private ItemStorage storage;

        private void Awake()
        {
            panel.SetActive(false);

            previousButton.onClick.AddListener(() => discPlayer.Playback.Previous());
            playPauseButton.onClick.AddListener(() => discPlayer.Playback.TogglePlay());
            nextButton.onClick.AddListener(() => discPlayer.Playback.Next());
            loopButton.onClick.AddListener(ToggleLoop);
            insertButton.onClick.AddListener(() => discPlayer.InsertNewDiscs());
            closeButton.onClick.AddListener(() => station.ExitStation());
        }

        public void OnStationEnter()
        {
            storage = PlayerInventory.Instance.Storage;
            storage.Changed += Refresh;
            discPlayer.Playback.Changed += Refresh;
            MusicLibrary.Instance.Collection.Changed += Refresh;
            timeBar.Bind(discPlayer.Speaker);
            Refresh();
            panel.SetActive(true);
        }

        public void OnStationExit()
        {
            Unsubscribe();
            panel.SetActive(false);
        }

        // เครื่องถูกทำลายระหว่างใช้งาน (ฉากถูกปลด) คลังและกระเป๋าอยู่ใน Core และยังอยู่ต่อ
        private void OnDestroy() => Unsubscribe();

        private void Unsubscribe()
        {
            if (storage == null) return;

            storage.Changed -= Refresh;
            storage = null;
            discPlayer.Playback.Changed -= Refresh;
            if (MusicLibrary.Instance != null) MusicLibrary.Instance.Collection.Changed -= Refresh;
        }

        private void ToggleLoop()
        {
            MusicPlayback playback = discPlayer.Playback;
            playback.SetLoop(playback.Loop == MusicLoop.All ? MusicLoop.One : MusicLoop.All);
        }

        private void Refresh()
        {
            MusicPlayback playback = discPlayer.Playback;
            MusicLibrary library = MusicLibrary.Instance;
            DiscSO disc = playback.Current;

            titleText.text = disc != null ? disc.Title : string.Empty;
            previousButton.interactable = playback.CanSkip;
            nextButton.interactable = playback.CanSkip;
            playPauseButton.interactable = disc != null;
            playPauseIcon.sprite = playback.IsPlaying ? pauseSprite : playSprite;
            loopButton.GetComponentInChildren<TMP_Text>(true).text = playback.Loop == MusicLoop.One ? "Loop: One" : "Loop: All";

            shelf.Show(library.Collection.Discs, library.TotalDiscs, disc, playback.Play);

            int newDiscs = discPlayer.CountNewDiscs();
            insertButton.gameObject.SetActive(newDiscs > 0);
            insertButton.GetComponentInChildren<TMP_Text>(true).text = $"Insert discs ({newDiscs})";
        }
    }
}
