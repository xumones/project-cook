using NUnit.Framework;
using UnityEngine;
using ProjectCook.UI;

namespace ProjectCook.Tests
{
    public class PanelLayoutTests
    {
        private static PanelLayout Create()
        {
            var layout = new PanelLayout(16, 9);
            layout.TryAdd("bag", new RectInt(0, 0, 3, 7));
            layout.TryAdd("hands", new RectInt(3, 0, 3, 2));
            layout.TryAdd("drop", new RectInt(6, 0, 2, 2));
            return layout;
        }

        [Test]
        public void Overlapping_IsNotFree()
        {
            PanelLayout layout = Create();

            Assert.IsFalse(layout.IsFree(new RectInt(2, 0, 2, 2)));
            Assert.IsTrue(layout.IsFree(new RectInt(3, 2, 2, 2)));
            Assert.IsTrue(layout.IsFree(new RectInt(3, 0, 3, 2), ignore: "hands"));
        }

        [Test]
        public void OutsideTheGrid_IsNotFree()
        {
            Assert.IsFalse(Create().IsFree(new RectInt(15, 0, 2, 2)));
        }

        [Test]
        public void NearestFree_PrefersTheVisibleArea()
        {
            PanelLayout layout = Create();

            Assert.IsTrue(layout.TryFindNearestFree(new Vector2Int(2, 2), new Vector2Int(3, 0), new RangeInt(0, 16), null, out Vector2Int found));
            Assert.AreEqual(new Vector2Int(3, 2), found);
        }

        [Test]
        public void NearestFree_NothingVisible_TakesFirstSpotToTheRight()
        {
            PanelLayout layout = Create();
            layout.TryAdd("wall", new RectInt(8, 0, 2, 9));
            layout.TryAdd("floor", new RectInt(3, 2, 5, 7));
            layout.TryAdd("under", new RectInt(0, 7, 3, 2));

            Assert.IsTrue(layout.TryFindNearestFree(new Vector2Int(2, 2), new Vector2Int(0, 0), new RangeInt(0, 10), null, out Vector2Int found));
            Assert.AreEqual(10, found.x);
        }

        [Test]
        public void Insert_ShiftsEveryPanelFromTheSeamRightByItsWidth()
        {
            PanelLayout layout = Create();
            layout.TryAdd("loot", new RectInt(10, 3, 4, 4));

            Assert.IsTrue(layout.TryInsertAt("loot", 3, 0));

            Assert.AreEqual(new RectInt(3, 0, 4, 4), layout.RectOf("loot"));
            Assert.AreEqual(7, layout.RectOf("hands").x);
            Assert.AreEqual(10, layout.RectOf("drop").x);
            Assert.AreEqual(0, layout.RectOf("bag").x);
        }

        [Test]
        public void Insert_LockedPanelsSlideAlong()
        {
            PanelLayout layout = Create();
            layout.SetLocked("drop", true);
            layout.TryAdd("loot", new RectInt(10, 3, 2, 2));

            Assert.IsTrue(layout.TryInsertAt("loot", 6, 0));
            Assert.AreEqual(8, layout.RectOf("drop").x);
        }

        [Test]
        public void Gap_OpensRightOfTheBagAndClosesBack()
        {
            PanelLayout layout = Create();

            var shifted = layout.OpenGap(3, 5);
            Assert.AreEqual(8, layout.RectOf("hands").x);
            Assert.IsTrue(layout.IsFree(new RectInt(3, 0, 5, 9)));

            layout.CloseGap(shifted, 5);
            Assert.AreEqual(3, layout.RectOf("hands").x);
            Assert.AreEqual(6, layout.RectOf("drop").x);
        }

        [Test]
        public void Gap_NoRoomOnTheRight_IsRefused()
        {
            Assert.IsNull(Create().OpenGap(3, 9));
        }

        [Test]
        public void SetRect_GrowIntoNeighbour_IsRefused_ShrinkFromTopLeft_Works()
        {
            var layout = new PanelLayout(16, 9);
            layout.TryAdd("a", new RectInt(0, 0, 3, 3));
            layout.TryAdd("b", new RectInt(3, 0, 3, 3));

            Assert.IsFalse(layout.TrySetRect("a", new RectInt(0, 0, 4, 3)));
            Assert.IsTrue(layout.TrySetRect("b", new RectInt(4, 1, 2, 2)));
            Assert.AreEqual(new RectInt(4, 1, 2, 2), layout.RectOf("b"));
        }
    }
}
