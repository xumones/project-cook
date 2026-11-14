using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ProjectCook.Dialogue.UI
{
    /// <summary>หน้าต่างคุยแบบพื้นล่างไล่ดำ: ซ้าย = หัวผู้พูด + ประโยคแบ่งหน้า, ขวา = รายการคำตอบที่เลื่อนตามข้อที่เลือก</summary>
    // แสดงผลอย่างเดียว ลำดับการคุยและการอ่านปุ่มเป็นของ DialogueRunner
    public class DialogueUI : MonoBehaviour
    {
        [Header("Panel")]
        [Tooltip("ทั้งหน้าต่าง ต้องเป็นคนละ GameObject กับตัวนี้ เพราะถูกปิดหลังจางหาย")]
        [SerializeField] private CanvasGroup panel;
        [Min(0.01f)]
        [SerializeField] private float fadeDuration = 0.2f;

        [Header("Layout")]
        [Tooltip("ฝั่งซ้าย (หัวผู้พูด + ประโยค) ลูกของ Column เดียวกับ Option Viewport")]
        [SerializeField] private RectTransform leftArea;
        [Tooltip("สัดส่วนความกว้างฝั่งซ้าย ที่เหลือเป็นของคำตอบ ใช้ตอนเริ่มเกม")]
        [Range(0.3f, 0.9f)]
        [SerializeField] private float split = 0.7f;
        [Tooltip("ช่องว่างระหว่างสองฝั่ง")]
        [Min(0f)]
        [SerializeField] private float splitGap = 40f;

        [Header("Option Reveal")]
        [Tooltip("ระยะที่รายการคำตอบเลื่อนเข้ามาจากขวา")]
        [Min(0f)]
        [SerializeField] private float revealSlide = 40f;
        [Min(0.01f)]
        [SerializeField] private float revealDuration = 0.2f;
        [Tooltip("วินาทีที่คำตอบจางหายหลังเลือก")]
        [Min(0.01f)]
        [SerializeField] private float hideDuration = 0.12f;

        [Header("Speaker")]
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI titleText;

        [Header("Line")]
        [Tooltip("ความสูงของกล่องนี้คือหนึ่งหน้า ประโยคที่ยาวกว่าจะถูกแบ่งหน้า")]
        [SerializeField] private TextMeshProUGUI lineText;
        [SerializeField] private GameObject continuePrompt;

        [Header("Options")]
        [Tooltip("กรอบที่ตัดรายการเมื่อสูงเกิน ความสูงของมันคือเพดานของรายการ")]
        [SerializeField] private RectMask2D optionViewport;
        [Tooltip("อยู่บน Viewport ใช้ค่อยๆ แสดง/ซ่อนรายการทั้งชุด")]
        [SerializeField] private CanvasGroup optionGroup;
        [Tooltip("ลูกของ Viewport ยึดขอบบน pivot บน มี VerticalLayoutGroup + ContentSizeFitter")]
        [SerializeField] private RectTransform optionContent;
        [SerializeField] private DialogueOptionRow rowTemplate;
        [Tooltip("ความสูงขอบจางบน/ล่างตอนรายการล้น")]
        [Min(0)]
        [SerializeField] private int edgeFade = 24;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color selectedColor = new Color(1f, 0.8f, 0.45f);

        [Header("Option Icons")]
        [SerializeField] private Sprite questIcon;
        [SerializeField] private Sprite giveIcon;
        [SerializeField] private Sprite shopIcon;
        [SerializeField] private Sprite leaveIcon;

        private readonly List<DialogueOptionRow> rows = new List<DialogueOptionRow>();
        private int shownCount;
        private Coroutine fade;
        private Coroutine motion;

        // 0 = รายการซ่อนอยู่ทางขวา, 1 = เข้าที่แล้ว
        private float reveal;
        private float viewportX;

        // หน้าตาเดิมจากฉาก ใช้คืนค่าเมื่อผู้พูดไม่มีสไตล์ของตัวเอง
        private TMP_FontAsset defaultNameFont;
        private TMP_FontAsset defaultTitleFont;
        private TMP_FontAsset defaultLineFont;
        private float defaultNameSize;
        private float defaultLineSize;

        private void Awake()
        {
            defaultNameFont = nameText.font;
            defaultTitleFont = titleText.font;
            defaultLineFont = lineText.font;
            defaultNameSize = nameText.fontSize;
            defaultLineSize = lineText.fontSize;

            lineText.overflowMode = TextOverflowModes.Page;

            // ขอบบนล่างเว้นเท่าขอบจาง ข้อแรกและข้อสุดท้ายจึงไม่จมในขอบตอนเลื่อนสุด
            VerticalLayoutGroup layout = optionContent.GetComponent<VerticalLayoutGroup>();
            layout.padding.top = edgeFade;
            layout.padding.bottom = edgeFade;

            ApplySplit();

            rowTemplate.gameObject.SetActive(false);
            ClearOptions();
            SetReveal(0f);
            SetContinuePrompt(false);
            panel.alpha = 0f;
            panel.gameObject.SetActive(false);
        }

        public void Show()
        {
            StopMotion();
            ClearOptions();
            SetReveal(0f);
            panel.gameObject.SetActive(true);
            FadeTo(1f);
        }

        public void Hide()
        {
            StopMotion();
            ClearOptions();
            SetContinuePrompt(false);
            FadeTo(0f);
        }

        /// <summary>style = null คือหน้าตาปกติ ตำแหน่งว่างก็ยังกันที่ไว้ ข้อความจะได้ไม่ขยับ</summary>
        public void SetSpeaker(string speakerName, string title, DialogueTextStyleSO style)
        {
            TMP_FontAsset font = style != null ? style.Font : null;
            nameText.text = speakerName;
            nameText.font = font != null ? font : defaultNameFont;
            nameText.fontSize = style != null && style.NameFontSize > 0f ? style.NameFontSize : defaultNameSize;

            titleText.text = title;
            titleText.font = font != null ? font : defaultTitleFont;

            lineText.font = font != null ? font : defaultLineFont;
            lineText.fontSize = style != null && style.DialogueFontSize > 0f ? style.DialogueFontSize : defaultLineSize;
        }

        /// <summary>ใส่ประโยคใหม่แบบยังไม่เห็นสักตัว คืนจำนวนหน้า</summary>
        public int SetLine(string text)
        {
            lineText.text = text;
            lineText.pageToDisplay = 1;
            lineText.maxVisibleCharacters = 0;
            lineText.ForceMeshUpdate();
            return Mathf.Max(1, lineText.textInfo.pageCount);
        }

        /// <summary>เปิดหน้าที่ (เริ่ม 1) แบบยังไม่เห็นตัวอักษรของหน้านั้น
        /// firstVisible/endVisible = ค่า SetVisibleCharacters ตอนเริ่มและตอนครบหน้า</summary>
        public void ShowPage(int page, out int firstVisible, out int endVisible)
        {
            TMP_TextInfo info = lineText.textInfo;
            lineText.pageToDisplay = page;

            if (info.characterCount == 0 || page > info.pageCount)
            {
                firstVisible = endVisible = 0;
            }
            else
            {
                TMP_PageInfo pageInfo = info.pageInfo[page - 1];
                firstVisible = pageInfo.firstCharacterIndex;
                endVisible = pageInfo.lastCharacterIndex + 1;
            }

            lineText.maxVisibleCharacters = firstVisible;
        }

        public void SetVisibleCharacters(int count) => lineText.maxVisibleCharacters = count;

        public void SetContinuePrompt(bool visible) => continuePrompt.SetActive(visible);

        /// <summary>labels กับ options เรียงตรงกัน ยังไม่มีข้อที่ถูกเลือก รายการเลื่อนเข้ามาจากขวา ประโยคไม่ขยับ</summary>
        public void ShowOptions(IReadOnlyList<string> labels, IReadOnlyList<DialogueOption> options)
        {
            StopMotion();
            ClearOptions();

            for (int i = 0; i < labels.Count; i++)
            {
                if (i == rows.Count) rows.Add(Instantiate(rowTemplate, optionContent));
                rows[i].Show(labels[i], IconFor(options[i].Kind));
                rows[i].SetSelected(false, normalColor);
            }

            shownCount = labels.Count;
            KeepInView(-1);
            motion = StartCoroutine(RevealRoutine());
        }

        /// <summary>-1 = ยังไม่เลือกข้อไหน</summary>
        public void SetSelected(int index)
        {
            for (int i = 0; i < shownCount; i++)
            {
                bool selected = i == index;
                rows[i].SetSelected(selected, selected ? selectedColor : normalColor);
            }

            KeepInView(index);
        }

        /// <summary>รายการค่อยๆ จางหาย ประโยคไม่ขยับ</summary>
        public void HideOptions()
        {
            StopMotion();
            motion = StartCoroutine(HideRoutine());
        }

        private void ClearOptions()
        {
            for (int i = 0; i < rows.Count; i++) rows[i].gameObject.SetActive(false);

            shownCount = 0;
            optionViewport.softness = Vector2Int.zero;
            SetScroll(0f);
        }

        private IEnumerator RevealRoutine()
        {
            while (reveal < 1f)
            {
                SetReveal(Mathf.MoveTowards(reveal, 1f, Time.unscaledDeltaTime / revealDuration));
                yield return null;
            }

            motion = null;
        }

        private IEnumerator HideRoutine()
        {
            while (optionGroup.alpha > 0f)
            {
                optionGroup.alpha = Mathf.MoveTowards(optionGroup.alpha, 0f, Time.unscaledDeltaTime / hideDuration);
                yield return null;
            }

            ClearOptions();
            SetReveal(0f);
            motion = null;
        }

        // เลื่อนเข้าจากขวาแบบช้าลงตอนท้าย พร้อมค่อยๆ ปรากฏ
        private void SetReveal(float value)
        {
            reveal = value;
            float eased = 1f - (1f - value) * (1f - value);
            RectTransform viewport = (RectTransform)optionViewport.transform;
            viewport.anchoredPosition = new Vector2(viewportX + revealSlide * (1f - eased), viewport.anchoredPosition.y);
            optionGroup.alpha = value;
        }

        // ซ้ายกว้าง split ของ Column ขวาเป็นรายการคำตอบ คั่นด้วย splitGap
        private void ApplySplit()
        {
            float half = splitGap * 0.5f;
            leftArea.anchorMin = new Vector2(0f, 0f);
            leftArea.anchorMax = new Vector2(split, 1f);
            leftArea.offsetMin = Vector2.zero;
            leftArea.offsetMax = new Vector2(-half, 0f);

            RectTransform viewport = (RectTransform)optionViewport.transform;
            viewport.anchorMin = new Vector2(split, 0f);
            viewport.anchorMax = new Vector2(1f, 1f);
            viewport.offsetMin = new Vector2(half, 0f);
            viewport.offsetMax = Vector2.zero;
            viewportX = viewport.anchoredPosition.x;
        }

        private void StopMotion()
        {
            if (motion == null) return;

            StopCoroutine(motion);
            motion = null;
        }

        private Sprite IconFor(DialogueOptionKind kind) => kind switch
        {
            DialogueOptionKind.Quest => questIcon,
            DialogueOptionKind.Give => giveIcon,
            DialogueOptionKind.Shop => shopIcon,
            DialogueOptionKind.Leave => leaveIcon,
            _ => null
        };

        // เลื่อนเท่าที่จำเป็นให้ข้อที่เลือกพ้นขอบจางทั้งข้อ ขอบจางขึ้นเฉพาะตอนรายการล้น
        private void KeepInView(int index)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(optionContent);
            float viewHeight = ((RectTransform)optionViewport.transform).rect.height;
            float contentHeight = optionContent.rect.height;
            bool overflow = contentHeight > viewHeight + 0.5f;

            optionViewport.softness = new Vector2Int(0, overflow ? edgeFade : 0);

            if (!overflow || index < 0)
            {
                SetScroll(0f);
                return;
            }

            RectTransform row = (RectTransform)rows[index].transform;
            float rowTop = -(row.localPosition.y + row.rect.yMax);
            float rowBottom = -(row.localPosition.y + row.rect.yMin);
            float scroll = optionContent.anchoredPosition.y;

            if (rowTop - edgeFade < scroll) scroll = rowTop - edgeFade;
            if (rowBottom + edgeFade > scroll + viewHeight) scroll = rowBottom + edgeFade - viewHeight;

            SetScroll(Mathf.Clamp(scroll, 0f, contentHeight - viewHeight));
        }

        private void SetScroll(float y) => optionContent.anchoredPosition = new Vector2(optionContent.anchoredPosition.x, y);

        private void FadeTo(float target)
        {
            if (fade != null) StopCoroutine(fade);
            fade = StartCoroutine(Fade(target));
        }

        // เวลาจริง cutscene เต็มที่หยุดเวลาเกมก็ยังเฟดได้ เปิดซ้ำกลางทางจะต่อจากความมืดตอนนั้น
        private IEnumerator Fade(float target)
        {
            while (!Mathf.Approximately(panel.alpha, target))
            {
                panel.alpha = Mathf.MoveTowards(panel.alpha, target, Time.unscaledDeltaTime / fadeDuration);
                yield return null;
            }

            fade = null;
            if (target <= 0f) panel.gameObject.SetActive(false);
        }
    }
}
