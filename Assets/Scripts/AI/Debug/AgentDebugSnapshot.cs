using System.Collections.Generic;
using UnityEngine;

namespace ProjectCook.AI
{
    public struct MeterReading
    {
        public MeterSO Meter;
        public float Value;
    }

    public struct GoalReading
    {
        public string Label;
        public int Rank;
        public float Score;
        public bool IsCurrent;
    }

    public struct BeliefReading
    {
        public string Label;
        public bool Seen;
        public bool BelievedFree;
        public float Age;
        public bool ActuallyFree;
        public bool ReservedByOther;
        public bool FailedRecently;

        /// <summary>เคยเห็นแล้วแต่เชื่อไม่ตรงความจริง (เข้าใจผิดอยู่)</summary>
        public bool Mistaken => Seen && BelievedFree != ActuallyFree;
    }

    /// <summary>สถานะทุกชั้นของตัวละครหนึ่งตัว ณ ตอนนี้ หน้า debug วาดจากข้อมูลนี้อย่างเดียว ไม่ต้องรู้จักโครงสร้างข้างในของสมอง</summary>
    // ใช้ซ้ำทุกครั้งที่วาด รายการจึงถูกล้างแล้วเติมใหม่ ไม่สร้างขยะทุกรอบ
    public class AgentDebugSnapshot
    {
        private const string ActionPrefix = "Action_";

        public string Summary;

        // Body
        public readonly List<MeterReading> Meters = new List<MeterReading>();
        public float Wellbeing;
        public float WellbeingTarget;
        public float SpeedMultiplier;
        public float UseTimeMultiplier;
        public float ThinkInterval;

        // Decide
        public readonly List<GoalReading> Goals = new List<GoalReading>();
        public bool Committed;
        public float ScoreBand;

        // Plan และ Act
        public readonly List<string> PlanSteps = new List<string>();
        public int PlanIndex;
        public string StepProgress;
        public string HoldReason;
        public bool HasTarget;
        public Vector3 TargetPosition;

        public readonly List<BeliefReading> Beliefs = new List<BeliefReading>();
        public readonly List<HistoryEntry> History = new List<HistoryEntry>();

        public void Capture(AgentBrain brain)
        {
            float now = AITime.Now;
            AIProfileSO profile = brain.Profile;
            AgentVitals vitals = brain.Vitals;
            MeterSet meters = vitals.Meters;
            Wellbeing = vitals.Wellbeing.Value;

            Summary = brain.Summary;
            Meters.Clear();
            foreach (MeterSO meter in meters.Meters)
            {
                Meters.Add(new MeterReading { Meter = meter, Value = meters.Get(meter) });
            }
            WellbeingTarget = vitals.Wellbeing.Target;
            SpeedMultiplier = profile.SpeedMultiplier(Wellbeing);
            UseTimeMultiplier = profile.UseTimeMultiplier(Wellbeing);
            ThinkInterval = profile.ThinkIntervalAt(Wellbeing);

            Goals.Clear();
            foreach (GoalChoice choice in brain.Selector.Choices)
            {
                Goals.Add(new GoalReading
                {
                    Label = choice.Goal.Label,
                    Rank = choice.Goal.Rank,
                    Score = choice.Score,
                    IsCurrent = choice.Goal == brain.CurrentGoal
                });
            }
            Committed = brain.Committed;
            ScoreBand = brain.Selector.Band;

            PlanExecutor executor = brain.Executor;
            PlanSteps.Clear();
            foreach (AIActionSO step in executor.Steps)
            {
                PlanSteps.Add(step.name.StartsWith(ActionPrefix) ? step.name.Substring(ActionPrefix.Length) : step.name);
            }
            PlanIndex = executor.Index;
            StepProgress = executor.Progress();
            HoldReason = brain.HoldReason;

            AgentContext context = brain.Context;
            HasTarget = context.Target != null;
            if (HasTarget) TargetPosition = context.Target.UsePosition;

            AgentMemory memory = brain.Memory;
            Beliefs.Clear();
            foreach (SmartObject smartObject in SmartObject.All)
            {
                bool seen = memory.TryRecall(smartObject, now, out bool believedFree, out float age);
                Beliefs.Add(new BeliefReading
                {
                    Label = smartObject.Label,
                    Seen = seen,
                    BelievedFree = !seen || believedFree,
                    Age = age,
                    ActuallyFree = !smartObject.IsOccupied,
                    ReservedByOther = smartObject.IsReservedByOther(context.Owner),
                    FailedRecently = memory.HasFailedRecently(smartObject, now)
                });
            }

            brain.History.CopyTo(History);
        }
    }
}
