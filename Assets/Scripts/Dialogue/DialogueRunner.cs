using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using ProjectCook.Core;
using ProjectCook.Dialogue.UI;

namespace ProjectCook.Dialogue
{
    /// <summary>วงจรการคุย: ทักทาย → เมนูตัวเลือก → NPC ตอบ → กลับเมนู จนกว่าจะเลือกตัวเลือกที่จบการคุย
    /// และแสดงบทพูดทีละบรรทัดให้ระบบอื่น (เช่น cutscene) ผ่าน PlayLine</summary>
    // บรรทัดเดี่ยวไม่อ่านปุ่มเอง ผู้เรียกเป็นเจ้าของปุ่มของโหมดตัวเองแล้วสั่ง AdvanceLine
    public class DialogueRunner : SceneSingleton<DialogueRunner>
    {
        private enum Phase { Idle, Typing, PageWait, AwaitMenu, Menu, Confirming, AwaitClose }

        [Header("Settings")]
        [SerializeField] private float typingSpeed = 0.03f;

        [Tooltip("วินาทีที่ข้อที่เลือกค้างสีไฮไลต์ก่อนทำงาน")]
        [Min(0f)]
        [SerializeField] private float confirmDelay = 0.25f;

        [Tooltip("ตัวเลือกปิดการคุยที่ต่อท้ายเมนูทุกครั้ง")]
        [SerializeField] private LocalizedString farewellLabel;

        [Header("Input")]
        [Tooltip("ไปต่อ / ยืนยันตัวเลือก")]
        [SerializeField] private InputActionReference submitAction;
        [SerializeField] private InputActionReference navigateAction;
        [Tooltip("ออกจากการคุยทันที ไม่มีผลกับบทพูดใน cutscene")]
        [SerializeField] private InputActionReference leaveAction;

        [Header("UI")]
        [SerializeField] private DialogueUI dialogueUI;

        private IDialogueSpeaker speaker;
        private Phase phase = Phase.Idle;

        private readonly List<DialogueOption> options = new List<DialogueOption>();
        private readonly List<string> optionTexts = new List<string>();
        private int selectedIndex = -1;

        // งานที่กำลังรอเวลาอยู่ (พิมพ์ทีละตัว หรือค้างไฮไลต์ก่อนยืนยัน) มีได้ทีละอย่าง
        private Coroutine routine;
        private bool endAfterLine;
        private int page;
        private int pageCount;
        private int pageEnd;
        private WaitForSecondsRealtime typingDelay;

        // โหมดบรรทัดเดี่ยว: มีค่า = มีบรรทัดค้างอยู่ รอผู้เรียกสั่งไปต่อ
        private bool lineMode;
        private Action lineAdvanced;

        private void Update()
        {
            if (lineMode || phase == Phase.Idle) return;

            if (leaveAction.WasPressedThisFrame())
            {
                End();
                return;
            }

            if (phase == Phase.Menu) HandleMenuInput();
            else if (submitAction.WasPressedThisFrame()) Advance();
        }

        public void Begin(IDialogueSpeaker newSpeaker) => Begin(newSpeaker, null);

        /// <summary>เริ่มคุยโดยผู้พูดเปิดด้วยประโยคนี้แทนคำทักทาย (เช่น ตอบของที่เพิ่งได้รับ) แล้วเข้าเมนูตามปกติ null = ทักทายตามปกติ</summary>
        public void Begin(IDialogueSpeaker newSpeaker, LocalizedString opening)
        {
            if (newSpeaker == null || phase != Phase.Idle || lineMode) return;

            speaker = newSpeaker;
            GameModeManager.Instance?.Enter(this, GameMode.Dialogue);
            MessageBus<DialogueStarted>.Publish(new DialogueStarted(speaker.SpeakerId));

            dialogueUI.Show();
            dialogueUI.SetSpeaker(Resolve(speaker.DisplayName), Resolve(speaker.Title), speaker.TextStyle);

            if (opening != null && !opening.IsEmpty)
            {
                PublishBeat(DialogueBeat.Response);
                Say(opening, endAfter: false);
            }
            else if (speaker.TryGetGreeting(out LocalizedString greeting))
            {
                PublishBeat(DialogueBeat.Greeting);
                Say(greeting, endAfter: false);
            }
            else
            {
                dialogueUI.SetLine(string.Empty);
                ShowMenu();
            }
        }

        private void End()
        {
            StopRoutine();

            string speakerId = speaker.SpeakerId;
            phase = Phase.Idle;
            options.Clear();
            optionTexts.Clear();
            speaker = null;

            dialogueUI.Hide();
            // ส่งก่อนออกจากโหมด ระบบที่รอให้คุยจบ (เช่น cutscene) จะเปิดคำขอทันก่อนเกมกลับไปเดินสำรวจ
            MessageBus<DialogueEnded>.Publish(new DialogueEnded(speakerId));
            GameModeManager.Instance?.Exit(this);
        }

        /// <summary>แสดงหนึ่งบรรทัดแบบพิมพ์ทีละตัว onAdvanced ถูกเรียกครั้งเดียวเมื่อผู้เล่นอ่านจบแล้วกดไปต่อ
        /// หน้าต่างยังค้างจนกว่าจะเรียก HideLine หรือบรรทัดถัดไป speaker = null คือไม่แสดงชื่อ</summary>
        public void PlayLine(ISpeakerIdentity lineSpeaker, LocalizedString line, Action onAdvanced)
        {
            if (phase != Phase.Idle && !lineMode) return;

            lineMode = true;
            lineAdvanced = onAdvanced;
            dialogueUI.Show();
            dialogueUI.SetSpeaker(Resolve(lineSpeaker?.DisplayName), Resolve(lineSpeaker?.Title), lineSpeaker?.TextStyle);
            Say(line, endAfter: true);
        }

        /// <summary>กดไปต่อของบรรทัดเดี่ยว: กำลังพิมพ์ = แสดงทั้งหน้า, มีหน้าต่อ = หน้าถัดไป, จบบรรทัดแล้ว = แจ้งผู้เรียก</summary>
        public void AdvanceLine()
        {
            if (lineMode) Advance();
        }

        public void HideLine()
        {
            if (!lineMode) return;

            StopRoutine();
            phase = Phase.Idle;
            lineMode = false;
            lineAdvanced = null;
            dialogueUI.Hide();
        }

        private void Advance()
        {
            switch (phase)
            {
                case Phase.Typing:
                    SkipTyping();
                    break;
                case Phase.PageWait:
                    TypePage(page + 1);
                    break;
                case Phase.AwaitMenu:
                    ShowMenu();
                    break;
                case Phase.AwaitClose:
                    if (lineMode) FinishLine();
                    else End();
                    break;
            }
        }

        private void FinishLine()
        {
            phase = Phase.Idle;
            dialogueUI.SetContinuePrompt(false);
            Action advanced = lineAdvanced;
            lineAdvanced = null;
            advanced?.Invoke();
        }

        private void Say(LocalizedString line, bool endAfter)
        {
            endAfterLine = endAfter;
            pageCount = dialogueUI.SetLine(Resolve(line));
            TypePage(1);
        }

        private void TypePage(int newPage)
        {
            page = newPage;
            dialogueUI.SetContinuePrompt(false);
            dialogueUI.ShowPage(page, out int firstVisible, out pageEnd);
            phase = Phase.Typing;

            StopRoutine();
            routine = StartCoroutine(TypePageRoutine(firstVisible));
        }

        private IEnumerator TypePageRoutine(int firstVisible)
        {
            WaitForSecondsRealtime delay = GetTypingDelay();

            for (int i = firstVisible + 1; i <= pageEnd; i++)
            {
                dialogueUI.SetVisibleCharacters(i);
                yield return delay;
            }

            routine = null;
            OnPageFinished();
        }

        private void SkipTyping()
        {
            StopRoutine();
            dialogueUI.SetVisibleCharacters(pageEnd);
            OnPageFinished();
        }

        // ทุกจุดจบรอผู้เล่นกดก่อน คำตอบจึงไม่ดันประโยคขึ้นระหว่างที่ยังอ่านไม่จบ
        private void OnPageFinished()
        {
            if (page < pageCount) phase = Phase.PageWait;
            else if (endAfterLine) phase = Phase.AwaitClose;
            else phase = Phase.AwaitMenu;

            dialogueUI.SetContinuePrompt(true);
        }

        // รวมตัวเลือกใหม่ทุกครั้ง เพราะตัวเลือกก่อนหน้าอาจเปลี่ยนสถานะไปแล้ว (รับเควส/ให้ของ)
        private void ShowMenu()
        {
            options.Clear();
            optionTexts.Clear();
            speaker.CollectOptions(options);
            options.Add(new DialogueOption { Label = farewellLabel, Kind = DialogueOptionKind.Leave, EndsDialogue = true });

            for (int i = 0; i < options.Count; i++)
            {
                optionTexts.Add(Resolve(options[i].Label));
            }

            selectedIndex = -1;
            phase = Phase.Menu;
            dialogueUI.SetContinuePrompt(false);
            PublishBeat(DialogueBeat.Menu);
            dialogueUI.ShowOptions(optionTexts, options);
        }

        private void HandleMenuInput()
        {
            int direction = ReadNavigateDirection();
            if (direction != 0) MoveSelection(direction);

            // ต้องเลื่อนไฮไลต์ก่อนถึงยืนยันได้ กันกดปุ่มเดียวกับ advance แล้วเลือกข้อแรกโดยไม่ตั้งใจ
            if (selectedIndex >= 0 && submitAction.WasPressedThisFrame())
            {
                Select(options[selectedIndex]);
            }
        }

        private void MoveSelection(int direction)
        {
            selectedIndex = selectedIndex < 0
                ? 0
                : Mathf.Clamp(selectedIndex - direction, 0, options.Count - 1);

            dialogueUI.SetSelected(selectedIndex);
        }

        // ข้อที่เลือกค้างไฮไลต์ครู่หนึ่งก่อนทำงาน ให้ผู้เล่นเห็นว่าเลือกข้อไหน
        private void Select(DialogueOption option)
        {
            phase = Phase.Confirming;
            routine = StartCoroutine(ConfirmRoutine(option));
        }

        private IEnumerator ConfirmRoutine(DialogueOption option)
        {
            yield return new WaitForSecondsRealtime(confirmDelay);
            routine = null;
            Confirm(option);
        }

        private void Confirm(DialogueOption option)
        {
            dialogueUI.HideOptions();
            MessageBus<DialogueOptionSelected>.Publish(new DialogueOptionSelected(speaker.SpeakerId));
            option.OnSelected?.Invoke();

            if (option.Response != null && !option.Response.IsEmpty)
            {
                PublishBeat(DialogueBeat.Response, option.Shot);
                Say(option.Response, option.EndsDialogue);
            }
            else if (option.EndsDialogue)
            {
                End();
            }
            else
            {
                ShowMenu();
            }
        }

        private void StopRoutine()
        {
            if (routine == null) return;

            StopCoroutine(routine);
            routine = null;
        }

        private void PublishBeat(DialogueBeat beat, DialogueShot shot = DialogueShot.Player) =>
            MessageBus<DialogueBeatStarted>.Publish(new DialogueBeatStarted(speaker.SpeakerId, beat, shot));

        private static string Resolve(LocalizedString text) =>
            text != null && !text.IsEmpty ? text.GetLocalizedString() : string.Empty;

        // ใช้เวลาจริง ยังพิมพ์ได้ตอน cutscene เต็มหยุดเวลาของเกม
        private WaitForSecondsRealtime GetTypingDelay()
        {
            if (typingDelay == null) typingDelay = new WaitForSecondsRealtime(typingSpeed);
            return typingDelay;
        }

        /// <summary>1 = ขึ้น, -1 = ลง, 0 = ไม่ได้กด</summary>
        private int ReadNavigateDirection()
        {
            if (!navigateAction.WasPressedThisFrame()) return 0;

            float y = navigateAction.ReadValue<Vector2>().y;
            if (y > 0.5f) return 1;
            if (y < -0.5f) return -1;
            return 0;
        }
    }
}
