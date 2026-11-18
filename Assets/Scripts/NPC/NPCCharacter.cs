using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using ProjectCook.Core;
using ProjectCook.Dialogue;

namespace ProjectCook.NPC
{
    /// <summary>NPC ใน scene: คุยด้วยได้เสมอ ความสามารถอื่นมาจาก NPCCapability ที่ใส่เพิ่มบน GameObject เดียวกัน</summary>
    public class NPCCharacter : MonoBehaviour, IInteractable, IAimHintProvider, IDialogueSpeaker
    {
        [SerializeField] private NPCProfileSO profile;

        private NPCCapability[] capabilities;

        /// <summary>ผู้เล่นเริ่มคุยกับ NPC ตัวนี้ (รวมตอนบทสนทนาเปิดกลับมาหลังร้านค้าหรือกล่องให้ของ)</summary>
        public event Action ConversationStarted;

        /// <summary>ผู้เล่นกลับไปเดินสำรวจหลังคุยกับ NPC ตัวนี้ สิ่งที่เปิดต่อจากบทสนทนา (ร้านค้า กล่องให้ของ) ยังนับว่าคุยอยู่</summary>
        public event Action ConversationEnded;

        public bool InConversation { get; private set; }

        public NPCProfileSO Profile => profile;

        /// <summary>ตัวสุ่มประโยคของ NPC ตัวนี้ ความสามารถทุกตัวใช้ร่วมกัน</summary>
        public LinePicker Lines { get; } = new LinePicker();

        public string SpeakerId => profile.NpcId;
        public LocalizedString DisplayName => profile.DisplayName;
        public LocalizedString Title => profile.Title;
        public DialogueTextStyleSO TextStyle => profile.TextStyle;

        private void Awake()
        {
            capabilities = GetComponents<NPCCapability>();
        }

        private void OnEnable()
        {
            MessageBus<DialogueStarted>.Subscribe(HandleDialogueStarted);
            GameModeManager.ModeChanged += HandleModeChanged;
        }

        private void OnDisable()
        {
            MessageBus<DialogueStarted>.Unsubscribe(HandleDialogueStarted);
            GameModeManager.ModeChanged -= HandleModeChanged;
            InConversation = false;
        }

        private void HandleDialogueStarted(DialogueStarted message)
        {
            if (profile == null || message.SpeakerId != SpeakerId) return;

            InConversation = true;
            ConversationStarted?.Invoke();
        }

        private void HandleModeChanged(GameMode mode)
        {
            if (mode != GameMode.Exploring || !InConversation) return;

            InConversation = false;
            ConversationEnded?.Invoke();
        }

        public AimHint GetAimHint() => AimHint.Talk;

        public void Interact()
        {
            if (profile == null)
            {
                Debug.LogWarning($"[NPCCharacter] {name} ยังไม่ได้ตั้ง Profile", this);
                return;
            }

            DialogueRunner.Instance?.Begin(this);
        }

        public bool TryGetGreeting(out LocalizedString greeting) => Lines.TryPick(profile.Greeting, out greeting);

        public void CollectOptions(List<DialogueOption> options)
        {
            for (int i = 0; i < capabilities.Length; i++)
            {
                capabilities[i].BuildOptions(options);
            }
        }
    }
}
