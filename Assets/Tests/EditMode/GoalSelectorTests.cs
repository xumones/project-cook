using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using ProjectCook.AI;

namespace ProjectCook.Tests
{
    public class GoalSelectorTests
    {
        private NeedSO satiety, energy;
        private MeterSet meters;
        private ImperfectionRoller roller;

        [SetUp]
        public void SetUp()
        {
            satiety = MeterTests.Create<NeedSO>("satiety");
            energy = MeterTests.Create<NeedSO>("energy");
            meters = new MeterSet();
            meters.Add(satiety, 100f);
            meters.Add(energy, 100f);
            roller = new ImperfectionRoller(new ImperfectionSettings(), 7);
        }

        private static AIGoalSO Goal(string label, int rank, float weight, MeterSO meter)
        {
            var goal = ScriptableObject.CreateInstance<AIGoalSO>();
            var so = new SerializedObject(goal);
            so.FindProperty("label").stringValue = label;
            so.FindProperty("rank").intValue = rank;
            so.FindProperty("weight").floatValue = weight;
            if (meter != null)
            {
                SerializedProperty considerations = so.FindProperty("considerations");
                considerations.arraySize = 1;
                considerations.GetArrayElementAtIndex(0).FindPropertyRelative("meter").objectReferenceValue = meter;
                considerations.GetArrayElementAtIndex(0).FindPropertyRelative("power").floatValue = 1f;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return goal;
        }

        [Test]
        public void HigherRank_ComesFirst_EvenWithLowerScore()
        {
            var eat = Goal("eat", 0, 1f, satiety);
            var duty = Goal("duty", 1, 0.1f, null);
            meters.Set(satiety, 0f);
            var result = new List<GoalChoice>();

            GoalSelector.Rank(new[] { eat, duty }, meters, null, 0f, 0f, roller, result);

            Assert.AreSame(duty, result[0].Goal);
            Assert.AreSame(eat, result[1].Goal);
        }

        [Test]
        public void CurrentGoal_KeepsLead_WhenScoresAreClose()
        {
            var eat = Goal("eat", 0, 1f, satiety);
            var rest = Goal("rest", 0, 1f, energy);
            meters.Set(satiety, 50f);
            meters.Set(energy, 45f);
            var result = new List<GoalChoice>();

            GoalSelector.Rank(new[] { eat, rest }, meters, null, 0.1f, 0f, roller, result);
            Assert.AreSame(rest, result[0].Goal);

            GoalSelector.Rank(new[] { eat, rest }, meters, eat, 0.1f, 0f, roller, result);
            Assert.AreSame(eat, result[0].Goal);
        }

        [Test]
        public void Satisficing_SometimesPicksAGoalInsideTheBand_ButNeverOutside()
        {
            // eat 0.6, rest 0.55, idle 0.05 ช่วง 10% = ได้ 0.54 ขึ้นไป
            var eat = Goal("eat", 0, 1f, satiety);
            var rest = Goal("rest", 0, 1f, energy);
            var idle = Goal("idle", 0, 0.05f, null);
            meters.Set(satiety, 40f);
            meters.Set(energy, 45f);
            var result = new List<GoalChoice>();
            var firsts = new HashSet<AIGoalSO>();

            for (int i = 0; i < 50; i++)
            {
                GoalSelector.Rank(new[] { eat, rest, idle }, meters, null, 0f, 0.1f, roller, result);
                firsts.Add(result[0].Goal);
            }

            CollectionAssert.AreEquivalent(new[] { eat, rest }, firsts);
        }

        [Test]
        public void SatisficingBand_IsRelative_SoItScalesWithTheTopScore()
        {
            // eat 0.2, rest 0.15 ห่างกัน 0.05 เท่าเทสต์ก่อน แต่เกิน 10% ของอันดับหนึ่ง จึงไม่ถูกสุ่ม
            var eat = Goal("eat", 0, 0.2f, satiety);
            var rest = Goal("rest", 0, 0.2f, energy);
            meters.Set(satiety, 0f);
            meters.Set(energy, 25f);
            var result = new List<GoalChoice>();

            for (int i = 0; i < 50; i++)
            {
                GoalSelector.Rank(new[] { eat, rest }, meters, null, 0f, 0.1f, roller, result);
                Assert.AreSame(eat, result[0].Goal);
            }
        }

        [Test]
        public void WithPlan_NeverSatisfices_EvenAtLowWellbeing()
        {
            var eat = Goal("eat", 0, 1f, satiety);
            var rest = Goal("rest", 0, 1f, energy);
            meters.Set(satiety, 40f);
            meters.Set(energy, 45f);
            var selector = new GoalSelector(new[] { eat, rest }, 0f, roller);
            var firsts = new HashSet<AIGoalSO>();

            for (int i = 0; i < 50; i++)
            {
                firsts.Add(selector.Rank(meters, null, true, 0f)[0].Goal);
            }

            CollectionAssert.AreEquivalent(new[] { eat }, firsts);
        }

        [Test]
        public void Committed_OnlyHigherRankMayReplace()
        {
            var eat = Goal("eat", 0, 1f, null);
            var rest = Goal("rest", 0, 1f, null);
            var duty = Goal("duty", 1, 1f, null);

            Assert.IsFalse(GoalSelector.MayReplace(rest, eat, true));
            Assert.IsFalse(GoalSelector.MayReplace(eat, eat, true));
            Assert.IsTrue(GoalSelector.MayReplace(duty, eat, true));
        }

        [Test]
        public void NotCommitted_OrNoCurrentGoal_AnyGoalMayReplace()
        {
            var eat = Goal("eat", 0, 1f, null);
            var rest = Goal("rest", 0, 1f, null);

            Assert.IsTrue(GoalSelector.MayReplace(rest, eat, false));
            Assert.IsTrue(GoalSelector.MayReplace(rest, null, true));
        }
    }
}
