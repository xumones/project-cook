using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using ProjectCook.Music;

namespace ProjectCook.Stations
{
    /// <summary>ชั้นปก: แผ่นที่มีเรียงตามลำดับที่ใส่ ตามด้วยช่องว่างของแผ่นที่ยังไม่เจอ</summary>
    public class DiscShelfView : MonoBehaviour
    {
        [Tooltip("ช่องต้นแบบ (ปิดไว้) เป็นลูกของกล่องที่จัดเรียงช่อง")]
        [SerializeField] private DiscShelfCell cellTemplate;

        [SerializeField] private TMP_Text countText;

        [Tooltip("ปกที่ใช้เมื่อแผ่นไม่มีรูป")]
        [SerializeField] private Sprite placeholderCover;

        private readonly List<DiscShelfCell> cells = new List<DiscShelfCell>();

        public void Show(IReadOnlyList<DiscSO> discs, int total, DiscSO current, Action<DiscSO> onPick)
        {
            countText.text = $"{discs.Count} / {total}";
            int count = Mathf.Max(total, discs.Count);
            for (int i = 0; i < count; i++)
            {
                DiscShelfCell cell = GetCell(i);
                if (i >= discs.Count)
                {
                    cell.ShowUnknown();
                    continue;
                }

                DiscSO disc = discs[i];
                cell.ShowDisc(disc, placeholderCover, disc == current, () => onPick(disc));
            }
        }

        private DiscShelfCell GetCell(int index)
        {
            if (index < cells.Count) return cells[index];

            DiscShelfCell cell = Instantiate(cellTemplate, cellTemplate.transform.parent);
            cell.gameObject.SetActive(true);
            cells.Add(cell);
            return cell;
        }
    }
}
