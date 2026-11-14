using System.Collections.Generic;

namespace ProjectCook.AI
{
    public enum PlanStatus
    {
        Idle,
        Running,
        Finished,
        Failed
    }

    /// <summary>ทำตามแผนทีละขั้น หยุดชั่วคราวแล้วทำขั้นเดิมต่อได้ ขั้นไหนล้มเหลวทิ้งแผนทั้งแผน</summary>
    public class PlanExecutor
    {
        private readonly List<AIActionSO> steps = new List<AIActionSO>();
        private AgentContext context;
        private ActionRun run;
        private int index;

        public bool HasPlan => index < steps.Count;
        public bool IsPaused => HasPlan && run == null;

        /// <summary>ขั้นทั้งหมดของแผนที่ทำอยู่ และขั้นที่ถึงแล้ว</summary>
        public IReadOnlyList<AIActionSO> Steps => steps;
        public int Index => index;

        /// <summary>ขั้นที่ล้มเหลวครั้งล่าสุด เช่น "Using Sofa" (ตั้งเฉพาะตอนล้มเหลว ไม่สร้างข้อความทุกเฟรม)</summary>
        public string FailedStep { get; private set; }

        public string Describe() => run != null ? run.Describe() : null;

        /// <summary>ความคืบหน้าของขั้นที่ทำอยู่ เช่น "12 / 20 s" null = ขั้นนี้ไม่มีให้บอก</summary>
        public string Progress() => run?.Progress();

        public void Begin(IEnumerable<AIActionSO> plan, AgentContext agentContext)
        {
            Abort();
            steps.AddRange(plan);
            context = agentContext;
            if (HasPlan) run = steps[0].Begin(context);
        }

        public PlanStatus Tick(float deltaTime)
        {
            if (run == null) return PlanStatus.Idle;

            ActionStatus status = run.Tick(deltaTime);
            if (status == ActionStatus.Running) return PlanStatus.Running;
            if (status == ActionStatus.Failed)
            {
                FailedStep = run.Describe();
                Abort();
                return PlanStatus.Failed;
            }

            index++;
            if (!HasPlan)
            {
                Abort();
                return PlanStatus.Finished;
            }

            run = steps[index].Begin(context);
            return PlanStatus.Running;
        }

        /// <summary>หยุดขั้นที่ทำอยู่แต่จำไว้ว่าถึงขั้นไหน Resume แล้วเริ่มขั้นนั้นใหม่</summary>
        public void Pause()
        {
            run?.Stop();
            run = null;
        }

        public void Resume()
        {
            if (IsPaused) run = steps[index].Begin(context);
        }

        public void Abort()
        {
            run?.Stop();
            run = null;
            steps.Clear();
            index = 0;
        }
    }
}
