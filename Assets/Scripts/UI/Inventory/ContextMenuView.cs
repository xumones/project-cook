using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;
using ProjectCook.Inventory;

namespace ProjectCook.UI
{
    /// <summary>ตัวเลือกหนึ่งข้อในเมนูคลิกขวา: ข้อความกับสิ่งที่ทำเมื่อเลือก</summary>
    public readonly struct MenuOption
    {
        public readonly string Label;
        public readonly Action Run;

        public MenuOption(string label, Action run)
        {
            Label = label;
            Run = run;
        }
    }

    /// <summary>เมนูคลิกขวาตัวเดียวของหน้าจอกระเป๋า ใช้ทั้งกับไอเทม (ตัวเลือกจาก ItemActions) และหัว panel เลือกแล้วทำและปิด คลิกที่อื่นก็ปิด</summary>
    // วางบน GameObject เต็มจอที่มี Graphic โปร่งใสเปิด Raycast Target ไว้รับคลิกนอกเมนู
    public class ContextMenuView : MonoBehaviour, IPointerDownHandler
    {
        [Serializable]
        private class VerbLabel
        {
            public ItemVerb verb;

            [Tooltip("ข้อความแปลภาษา ว่างไว้ = ใช้ Fallback")]
            public LocalizedString label;

            public string fallback;

            public string Text => label != null && !label.IsEmpty ? label.GetLocalizedString() : fallback;
        }

        [Tooltip("กล่องเมนู pivot มุมซ้ายบน ขยายตามจำนวนแถวเอง")]
        [SerializeField] private RectTransform panel;

        [Tooltip("แถวตัวเลือก (ปิดไว้) ต้องมีข้อความ TMP เป็นลูก")]
        [SerializeField] private Button rowTemplate;

        [SerializeField] private VerbLabel[] labels =
        {
            new VerbLabel { verb = ItemVerb.Hold, fallback = "Hold" },
            new VerbLabel { verb = ItemVerb.Store, fallback = "Put in bag" },
            new VerbLabel { verb = ItemVerb.WearBag, fallback = "Wear" },
            new VerbLabel { verb = ItemVerb.Drop, fallback = "Drop" },
        };

        private readonly List<ItemOption> itemOptions = new List<ItemOption>();
        private readonly List<MenuOption> options = new List<MenuOption>();
        private readonly List<Button> rows = new List<Button>();

        public bool IsOpen => gameObject.activeSelf;

        /// <summary>เมนูของไอเทม: เฉพาะสิ่งที่ทำได้ตอนนี้ ไม่มีเลย = ไม่เปิด</summary>
        public void Open(ItemSource source, Vector2 screenPosition, Camera eventCamera)
        {
            PlayerItemTransfer.Instance.Actions.CollectOptions(source, itemOptions);
            var mapped = new List<MenuOption>(itemOptions.Count);
            foreach (ItemOption option in itemOptions) mapped.Add(new MenuOption(LabelOf(option.Verb), option.Run));
            Open(mapped, screenPosition, eventCamera);
        }

        public void Open(IReadOnlyList<MenuOption> choices, Vector2 screenPosition, Camera eventCamera)
        {
            options.Clear();
            options.AddRange(choices);
            if (options.Count == 0)
            {
                Close();
                return;
            }

            gameObject.SetActive(true);
            for (int i = 0; i < options.Count; i++)
            {
                Button row = GetRow(i);
                row.gameObject.SetActive(true);
                row.GetComponentInChildren<TMP_Text>().text = options[i].Label;
            }
            for (int i = options.Count; i < rows.Count; i++)
            {
                rows[i].gameObject.SetActive(false);
            }

            var area = (RectTransform)transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screenPosition, eventCamera, out Vector2 local);
            panel.localPosition = local;
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
            KeepInside(area);
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        // คลิกนอกกล่องเมนู (บนพื้นโปร่งใส) = ปิด
        public void OnPointerDown(PointerEventData eventData) => Close();

        private Button GetRow(int index)
        {
            if (index < rows.Count) return rows[index];

            Button row = Instantiate(rowTemplate, rowTemplate.transform.parent);
            int captured = index;
            row.onClick.AddListener(() => Choose(captured));
            rows.Add(row);
            return row;
        }

        // ปิดก่อนทำ คำสั่งที่เปลี่ยนของจะได้ไม่วาดเมนูเก่าค้าง
        private void Choose(int index)
        {
            if (index >= options.Count) return;

            Action run = options[index].Run;
            Close();
            run();
        }

        private string LabelOf(ItemVerb verb)
        {
            foreach (VerbLabel entry in labels)
            {
                if (entry.verb == verb) return entry.Text;
            }
            return verb.ToString();
        }

        // เมนูที่เปิดใกล้ขอบจอเลื่อนเข้ามาให้เห็นทั้งกล่อง
        private void KeepInside(RectTransform area)
        {
            Rect bounds = area.rect;
            Vector2 size = panel.rect.size;
            Vector2 position = panel.localPosition;
            position.x = Mathf.Min(position.x, bounds.xMax - size.x);
            position.y = Mathf.Max(position.y, bounds.yMin + size.y);
            panel.localPosition = position;
        }
    }
}
