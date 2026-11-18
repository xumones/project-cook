using UnityEngine;
using ProjectCook.AI;
using ProjectCook.Core;
using ProjectCook.Quests;

namespace ProjectCook.NPC
{
    /// <summary>ต่อสมองกลาง (AgentBrain) เข้ากับโลกของ NPC: หยุดตอนผู้เล่นคุยด้วย และหายอยากเมื่อผู้เล่นทำเควสให้</summary>
    // ร้านค้า เควส และการให้ของยังเป็นของความสามารถเดิม ความสามารถอ่านใจ NPC ได้ผ่าน INPCMind เท่านั้น
    [RequireComponent(typeof(NPCCharacter))]
    [RequireComponent(typeof(AgentBrain))]
    public class NPCBrain : MonoBehaviour, INPCMind
    {
        [Tooltip("คุยจบแล้วยืนรอกี่วินาทีก่อนทำแผนต่อ เผื่อผู้เล่นจะคุยอีก")]
        [Min(0f)]
        [SerializeField] private float afterTalkWaitSeconds = 5f;

        private NPCCharacter character;
        private AgentBrain brain;

        public bool IsCraving => brain.IsWanting;

        private void Awake()
        {
            character = GetComponent<NPCCharacter>();
            brain = GetComponent<AgentBrain>();
        }

        private void OnEnable()
        {
            character.ConversationStarted += HandleConversationStarted;
            character.ConversationEnded += HandleConversationEnded;
            MessageBus<QuestCompleted>.Subscribe(HandleQuestCompleted);
        }

        private void OnDisable()
        {
            character.ConversationStarted -= HandleConversationStarted;
            character.ConversationEnded -= HandleConversationEnded;
            MessageBus<QuestCompleted>.Unsubscribe(HandleQuestCompleted);
        }

        private void HandleConversationStarted() => brain.Hold("Talking with the player");

        // ยืนรออีกครู่เผื่อผู้เล่นจะคุยอีก
        private void HandleConversationEnded() => brain.Release(afterTalkWaitSeconds, "Waiting for the player");

        private void HandleQuestCompleted(QuestCompleted message)
        {
            if (message.GiverId == character.Profile.NpcId) brain.FulfillWants();
        }
    }
}
