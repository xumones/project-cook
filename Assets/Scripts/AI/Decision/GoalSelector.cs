using System.Collections.Generic;

namespace ProjectCook.AI
{
    public readonly struct GoalChoice
    {
        public readonly AIGoalSO Goal;
        public readonly float Score;

        public GoalChoice(AIGoalSO goal, float score)
        {
            Goal = goal;
            Score = score;
        }
    }

    /// <summary>ชั้นตัดสินใจ: เรียงเป้าหมายที่ควรลองวางแผนก่อน (ชั้นสูงก่อน แล้วคะแนนสูงก่อน แบบ Dual Utility) และบอกว่าเป้าหมายไหนแทรกแผนที่ทำอยู่ได้</summary>
    // เป้าหมายที่ทำอยู่ได้แต้มต่อ (inertia) จะได้ไม่สลับไปมาตอนคะแนนสูสี
    // ความไม่สมบูรณ์ "เลือกแค่พอใช้ได้": ตัวในชั้นเดียวกันที่ได้คะแนนอย่างน้อย (1 - band) เท่าของอันดับหนึ่ง ถูกสุ่มขึ้นมาเป็นอันดับหนึ่งได้
    // เทียบเป็นสัดส่วน ช่วงสุ่มจึงกว้างเท่ากันทุกระดับคะแนน และสุ่มเฉพาะตอนเลือกใหม่ ระหว่างทำแผนอยู่ไม่สุ่มเปลี่ยนใจ
    public class GoalSelector
    {
        private readonly IReadOnlyList<AIGoalSO> goals;
        private readonly float inertia;
        private readonly ImperfectionRoller imperfection;
        private readonly List<GoalChoice> choices = new List<GoalChoice>();

        public GoalSelector(IReadOnlyList<AIGoalSO> goals, float inertia, ImperfectionRoller imperfection)
        {
            this.goals = goals;
            this.inertia = inertia;
            this.imperfection = imperfection;
        }

        /// <summary>ผลการจัดอันดับครั้งล่าสุด</summary>
        public IReadOnlyList<GoalChoice> Choices => choices;

        /// <summary>ช่วงสุ่มที่ใช้ครั้งล่าสุด 0 = ไม่ได้สุ่ม</summary>
        public float Band { get; private set; }

        public IReadOnlyList<GoalChoice> Rank(MeterSet meters, AIGoalSO current, bool hasPlan, float wellbeing)
        {
            Band = hasPlan ? 0f : imperfection.ScoreBand(wellbeing);
            Rank(goals, meters, current, inertia, Band, imperfection, choices);
            return choices;
        }

        /// <summary>เริ่มแล้วทำให้จบ (กินไม่เลิกกลางจานเพราะเริ่มอิ่ม) ระหว่างทำแผนที่ยังดีอยู่ แทรกได้เฉพาะเป้าหมายชั้นสูงกว่า</summary>
        public static bool MayReplace(AIGoalSO candidate, AIGoalSO current, bool committed) =>
            !committed || current == null || candidate.Rank > current.Rank;

        public static void Rank(IReadOnlyList<AIGoalSO> goals, MeterSet meters, AIGoalSO current, float inertia,
            float band, ImperfectionRoller roller, List<GoalChoice> result)
        {
            result.Clear();
            foreach (AIGoalSO goal in goals)
            {
                if (goal == null) continue;

                float score = goal.Score(meters) + (goal == current ? inertia : 0f);
                if (score > 0f) result.Add(new GoalChoice(goal, score));
            }

            // List.Sort ไม่คงลำดับเดิมตอนเท่ากัน จึงเรียงแบบแทรกซึ่งคงลำดับใน profile ไว้
            for (int i = 1; i < result.Count; i++)
            {
                GoalChoice item = result[i];
                int j = i - 1;
                while (j >= 0 && Comes(item, result[j]))
                {
                    result[j + 1] = result[j];
                    j--;
                }
                result[j + 1] = item;
            }

            if (result.Count < 2 || band <= 0f) return;

            float floor = result[0].Score * (1f - band);
            int close = 1;
            while (close < result.Count && result[close].Goal.Rank == result[0].Goal.Rank && result[close].Score >= floor)
            {
                close++;
            }
            if (close < 2) return;

            int picked = roller.Pick(close);
            GoalChoice chosen = result[picked];
            result.RemoveAt(picked);
            result.Insert(0, chosen);
        }

        private static bool Comes(GoalChoice a, GoalChoice b) =>
            a.Goal.Rank > b.Goal.Rank || (a.Goal.Rank == b.Goal.Rank && a.Score > b.Score);
    }
}
