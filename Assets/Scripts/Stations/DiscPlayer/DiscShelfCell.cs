using System;
using UnityEngine;
using UnityEngine.UI;
using ProjectCook.Music;

namespace ProjectCook.Stations
{
    /// <summary>หนึ่งช่องบนชั้นปก: แผ่นที่มีแล้ว (คลิกเพื่อเล่น) หรือช่องของแผ่นที่ยังไม่เจอ</summary>
    public class DiscShelfCell : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image cover;

        [Tooltip("แสดงเมื่อยังไม่มีแผ่น")]
        [SerializeField] private GameObject unknownMark;

        [Tooltip("กรอบของแผ่นที่เลือกเล่นอยู่")]
        [SerializeField] private GameObject selectedFrame;

        private Action clicked;

        private void Awake() => button.onClick.AddListener(() => clicked?.Invoke());

        public void ShowDisc(DiscSO disc, Sprite placeholder, bool selected, Action onClick)
        {
            clicked = onClick;
            button.interactable = true;
            cover.gameObject.SetActive(true);
            cover.sprite = disc.Cover != null ? disc.Cover : placeholder;
            unknownMark.SetActive(false);
            selectedFrame.SetActive(selected);
        }

        public void ShowUnknown()
        {
            clicked = null;
            button.interactable = false;
            cover.gameObject.SetActive(false);
            unknownMark.SetActive(true);
            selectedFrame.SetActive(false);
        }
    }
}
