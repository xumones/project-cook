using NUnit.Framework;
using UnityEngine;
using ProjectCook.Core;

namespace ProjectCook.Tests
{
    public class ModeStackTests
    {
        private GameObject station;
        private GameObject inventory;

        [SetUp]
        public void SetUp()
        {
            station = new GameObject("Station");
            inventory = new GameObject("Inventory");
        }

        [TearDown]
        public void TearDown()
        {
            if (station != null) Object.DestroyImmediate(station);
            if (inventory != null) Object.DestroyImmediate(inventory);
        }

        [Test]
        public void Empty_IsExploring()
        {
            Assert.AreEqual(GameMode.Exploring, new ModeStack().Current);
        }

        [Test]
        public void ExitTopLayer_ReturnsToLayerBelow()
        {
            var stack = new ModeStack();
            stack.Enter(station, GameMode.Station);
            stack.Enter(inventory, GameMode.Inventory);
            Assert.AreEqual(GameMode.Inventory, stack.Current);

            stack.Exit(inventory);

            Assert.AreEqual(GameMode.Station, stack.Current);
        }

        [Test]
        public void ExitLowerLayer_KeepsTop()
        {
            var stack = new ModeStack();
            stack.Enter(station, GameMode.Station);
            stack.Enter(inventory, GameMode.Inventory);

            stack.Exit(station);

            Assert.AreEqual(GameMode.Inventory, stack.Current);
            Assert.IsFalse(stack.Contains(GameMode.Station));
        }

        [Test]
        public void EnterAgain_SameOwner_ReplacesItsLayer()
        {
            var stack = new ModeStack();
            stack.Enter(station, GameMode.Station);
            stack.Enter(station, GameMode.Dialogue);

            Assert.IsFalse(stack.Contains(GameMode.Station));
            Assert.IsTrue(stack.Exit(station));
            Assert.AreEqual(GameMode.Exploring, stack.Current);
        }

        [Test]
        public void DestroyedOwner_IsRemovedWithItsName()
        {
            var stack = new ModeStack();
            stack.Enter(station, GameMode.Station);
            stack.Enter(inventory, GameMode.Inventory);
            Object.DestroyImmediate(inventory);

            string removedName = null;
            Assert.IsTrue(stack.HasDestroyedOwner);
            int removed = stack.RemoveDestroyed((name, mode) => removedName = name);

            Assert.AreEqual(1, removed);
            Assert.AreEqual("Inventory", removedName);
            Assert.AreEqual(GameMode.Station, stack.Current);
            Assert.IsFalse(stack.HasDestroyedOwner);
        }
    }
}
