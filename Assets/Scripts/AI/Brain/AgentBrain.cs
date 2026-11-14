using UnityEngine;

namespace ProjectCook.AI
{
    /// <summary>สมองกลางของตัวละคร AI: รับรู้ ทำแผนที่มีต่อ แล้วคิดใหม่เมื่อถึงเวลา</summary>
    // แต่ละชั้นเป็นของตัวเอง: ตัดสินใจ (GoalSelector) วางแผน (GoalPlanner) ลงมือ (PlanExecutor)
    // ร่างกาย (AgentVitals, AgentMover, ความจำ, เซนเซอร์) สมองนี้แค่ร้อยชั้นเข้าด้วยกัน
    // ไม่รู้จัก NPC เควส หรือบทสนทนา ส่วนนั้นสั่งผ่าน Hold, Release และ FulfillWants
    // เวลาทั้งหมดใช้นาฬิกา AI (AITime) หน้า debug จึงเร่งหรือหยุดได้โดยไม่กระทบเกม
    [RequireComponent(typeof(AgentMover))]
    [RequireComponent(typeof(AgentVitals))]
    public class AgentBrain : MonoBehaviour
    {
        private const int HistorySize = 10;

        [SerializeField] private AIProfileSO profile;

        [Tooltip("จุดประจำ ว่างแล้วกลับมาที่นี่ และถูกวางที่นี่ตอนฉากกลับมาหลังถูกซ่อน")]
        [SerializeField] private Transform homeSpot;

        [Tooltip("เมล็ดตัวสุ่ม 0 = สุ่มใหม่ทุกครั้งที่เริ่มเกม ตั้งค่าอื่นให้ทุกรอบเหมือนเดิมตอนดีบัก")]
        [SerializeField] private int seed;

        private readonly AgentMemory memory = new AgentMemory();
        private readonly PlanExecutor executor = new PlanExecutor();
        private readonly AgentHistory history = new AgentHistory(HistorySize);

        private AgentMover mover;
        private AgentVitals vitals;
        private AgentContext context;
        private ImperfectionSettings imperfectionSettings;
        private ImperfectionRoller imperfection;
        private SmartObjectSensor objectSensor;
        private GoalSelector selector;
        private GoalPlanner planner;
        private WantFrustration wants;

        private AIGoalSO currentGoal;
        private string holdReason;
        private float holdUntil;
        private bool paused;
        private bool hidden;
        private bool returnHome;
        private bool committed;
        private float nextThink;
        private float lapseUntil;
        private string forgotten;

        /// <summary>บอกสั้น ๆ ว่ากำลังทำอะไรเพราะอะไร สำหรับหน้า debug</summary>
        // สร้างข้อความเฉพาะตอนมีคนถาม ไม่สร้างทุกเฟรม
        public string Summary
        {
            get
            {
                if (context == null) return string.Empty;

                float now = AITime.Now;
                if (now < holdUntil) return holdReason;
                if (now < lapseUntil) return $"Forgot what it was doing (was {forgotten})";

                string doing = executor.Describe();
                if (doing != null) return $"{doing} because {Reason(currentGoal)}";
                return currentGoal != null ? $"{currentGoal.Label} (done)" : "Thinking";
            }
        }

        public bool IsWanting => WantFrustration.IsWanting(vitals.Meters);

        /// <summary>สำเนาค่าความไม่สมบูรณ์ของตัวนี้ตอนเล่น หน้า debug ปรับได้โดยไม่แก้ไฟล์ Profile</summary>
        public ImperfectionSettings Imperfection => imperfectionSettings;

        // ให้ AgentDebugSnapshot อ่านสถานะของแต่ละชั้น
        internal AIProfileSO Profile => profile;
        internal AgentVitals Vitals => vitals;
        internal AgentMemory Memory => memory;
        internal AgentContext Context => context;
        internal GoalSelector Selector => selector;
        internal PlanExecutor Executor => executor;
        internal AgentHistory History => history;
        internal AIGoalSO CurrentGoal => currentGoal;
        internal bool Committed => committed;
        internal string HoldReason => AITime.Now < holdUntil ? holdReason : null;

        private void Awake()
        {
            mover = GetComponent<AgentMover>();
            vitals = GetComponent<AgentVitals>();
            if (profile == null)
            {
                Debug.LogError($"[AgentBrain] {name} ยังไม่ได้ตั้ง Profile", this);
                enabled = false;
                return;
            }

            context = new AgentContext(this, transform, mover, vitals.Meters) { HomeSpot = homeSpot };
            imperfectionSettings = JsonUtility.FromJson<ImperfectionSettings>(JsonUtility.ToJson(profile.Imperfection));
            imperfection = new ImperfectionRoller(imperfectionSettings, seed != 0 ? seed : Random.Range(int.MinValue, int.MaxValue));
            objectSensor = new SmartObjectSensor(transform, memory, imperfection, () => vitals.Wellbeing.Value, () => context.Target);
            selector = new GoalSelector(profile.Goals, profile.Inertia, imperfection);
            planner = new GoalPlanner(profile, context, memory);
            wants = new WantFrustration(profile.Frustration, profile.UnmetWantFrustrationPerMinute,
                profile.UnmetWantFrustrationCap, profile.FulfilledWantRelief);
        }

        private void OnEnable()
        {
            // กลับมาจากฉากถูกซ่อน (ผู้เล่นออกไปข้างนอก) รอ NavMeshAgent เปิดก่อนจึงย้ายในเฟรมถัดไป
            if (hidden) returnHome = true;
            hidden = false;
        }

        private void OnDisable()
        {
            if (context == null) return;

            DropPlan();
            holdUntil = 0f;
            paused = false;
            hidden = true;
        }

        /// <summary>หยุดทุกอย่างไว้จนกว่าจะเรียก Release เช่น ระหว่างคุยกับผู้เล่น แผนที่ทำค้างยังจำไว้</summary>
        public void Hold(string reason)
        {
            holdReason = reason;
            holdUntil = float.PositiveInfinity;
            history.Record(AITime.Now, "Paused: " + reason);
        }

        /// <summary>เลิกหยุดหลังรออีก waitSeconds วินาที (0 = ทันที) แล้วทำแผนเดิมต่อหรือคิดใหม่</summary>
        public void Release(float waitSeconds, string waitReason)
        {
            holdReason = waitReason;
            holdUntil = AITime.Now + waitSeconds;
        }

        /// <summary>มีคนเติมสิ่งที่อยากให้แล้ว</summary>
        public void FulfillWants()
        {
            wants.Fulfill(vitals.Meters);
            history.Record(AITime.Now, "Wants fulfilled");
        }

        /// <summary>หน้า debug: ทำเหมือนแผนที่ทำอยู่ล้มเหลว</summary>
        public void ForceFail()
        {
            if (executor.HasPlan) OnPlanFailed(AITime.Now, executor.Describe() + " (forced)");
        }

        /// <summary>หน้า debug: ทำเหมือนลืมกลางคัน</summary>
        public void ForceLapse()
        {
            if (executor.HasPlan) Lapse(AITime.Now);
        }

        private void Update()
        {
            float now = AITime.Now;
            float deltaTime = AITime.DeltaTime;
            float wellbeing = vitals.Wellbeing.Value;

            if (returnHome)
            {
                returnHome = false;
                if (homeSpot != null) mover.Warp(homeSpot.position, homeSpot.rotation);
                memory.Clear();
                history.Record(now, "Back at home spot after the scene was hidden");
            }

            wants.Advance(vitals.Meters, deltaTime / 60f);
            bool rethink = objectSensor.Update(now);

            if (now < holdUntil)
            {
                Pause();
                return;
            }
            if (paused)
            {
                paused = false;
                executor.Resume();
                rethink = true;
                history.Record(now, "Resumed");
            }
            if (now < lapseUntil) return;

            mover.SetSpeedMultiplier(profile.SpeedMultiplier(wellbeing) * AITime.Scale);
            context.UseTimeMultiplier = profile.UseTimeMultiplier(wellbeing);

            PlanStatus status = executor.Tick(deltaTime);
            if (status == PlanStatus.Failed) OnPlanFailed(now, executor.FailedStep);
            if (status == PlanStatus.Finished)
            {
                history.Record(now, "Finished " + currentGoal.Label);
                DropPlan();
            }
            rethink |= status == PlanStatus.Failed || status == PlanStatus.Finished;

            if (executor.HasPlan && imperfection.RollLapse(wellbeing, deltaTime / 60f, now))
            {
                Lapse(now);
                return;
            }

            if (rethink || now >= nextThink) Think(now, wellbeing);
        }

        private void Think(float now, float wellbeing)
        {
            nextThink = now + profile.ThinkIntervalAt(wellbeing);

            // เปลี่ยนใจกลางแผนได้ก็ต่อเมื่อเป็นเรื่องที่สำคัญกว่า หรือของที่จะใช้ไม่ว่างแล้ว
            committed = executor.HasPlan && planner.TargetStillBelievedFree(now);
            foreach (GoalChoice choice in selector.Rank(vitals.Meters, currentGoal, executor.HasPlan, wellbeing))
            {
                if (!GoalSelector.MayReplace(choice.Goal, currentGoal, committed)) continue;
                if (TryStart(choice.Goal, now)) return;
            }
        }

        private bool TryStart(AIGoalSO goal, float now)
        {
            if (!planner.TryPlan(goal, now)) return false;

            // สำเร็จอยู่แล้ว (เช่น ยืนที่จุดประจำอยู่แล้ว) ไม่มีอะไรต้องทำ และไม่จดซ้ำทุกรอบคิด
            if (planner.Plan.Count == 0)
            {
                executor.Abort();
                currentGoal = goal;
                return true;
            }

            executor.Begin(planner.Plan, context);
            currentGoal = goal;
            committed = true;
            string target = context.Target != null ? " at " + context.Target.Label : string.Empty;
            history.Record(now, $"Chose {goal.Label}{target} because {Reason(goal)}");
            return true;
        }

        private void Pause()
        {
            if (!paused) executor.Pause();
            paused = true;
            mover.Stop();
        }

        private void Lapse(float now)
        {
            forgotten = executor.Describe();
            DropPlan();
            lapseUntil = now + profile.LapsePauseSeconds;
            history.Record(now, "Forgot: " + forgotten);
        }

        private void OnPlanFailed(float now, string step)
        {
            if (context.Target != null) memory.RememberFailure(context.Target, now, profile.FailureMemorySeconds);
            if (profile.Frustration != null) vitals.Meters.Change(profile.Frustration, profile.FrustrationPerFailure);
            history.Record(now, $"Failed: {step}, frustration +{profile.FrustrationPerFailure:0}");
            DropPlan();
        }

        private void DropPlan()
        {
            executor.Abort();
            planner.ReleaseTarget();
            currentGoal = null;
            committed = false;
        }

        private string Reason(AIGoalSO goal)
        {
            if (goal == null || goal.Considerations.Count == 0 || goal.Considerations[0].meter == null) return "nothing else to do";

            MeterSO meter = goal.Considerations[0].meter;
            float value = vitals.Meters.Get(meter);
            return $"{meter.Label} {value:0} = {meter.Describe(value)}";
        }
    }
}
