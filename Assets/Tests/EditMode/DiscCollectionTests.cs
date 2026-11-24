using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using ProjectCook.Inventory;
using ProjectCook.Items;
using ProjectCook.Music;

namespace ProjectCook.Tests
{
    public class DiscCollectionTests
    {
        private readonly List<Object> objects = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in objects) Object.DestroyImmediate(created);
            objects.Clear();
        }

        private T Create<T>() where T : ScriptableObject
        {
            var created = ScriptableObject.CreateInstance<T>();
            objects.Add(created);
            return created;
        }

        private static ItemStorage StorageWith(params ItemDefinitionSO[] definitions)
        {
            var storage = new ItemStorage(new[] { new ItemGrid(new Vector2Int(4, 4)) });
            foreach (ItemDefinitionSO definition in definitions) storage.TryAdd(new InventoryItem(new ItemInstance(definition)));
            return storage;
        }

        [Test]
        public void SameDisc_IsAddedOnce()
        {
            var collection = new DiscCollection();
            DiscSO disc = Create<DiscSO>();

            Assert.IsTrue(collection.TryAdd(disc));
            Assert.IsFalse(collection.TryAdd(disc));
            Assert.AreEqual(1, collection.Discs.Count);
        }

        [Test]
        public void TakeNew_LeavesOtherItemsOwnedDiscsAndDuplicates()
        {
            var collection = new DiscCollection();
            DiscSO owned = Create<DiscSO>();
            DiscSO fresh = Create<DiscSO>();
            collection.TryAdd(owned);
            ItemStorage storage = StorageWith(Create<ItemDefinitionSO>(), owned, fresh, fresh);

            Assert.AreEqual(1, collection.CountNewIn(storage));
            Assert.AreEqual(1, collection.TakeNewFrom(storage));
            Assert.IsTrue(collection.Contains(fresh));
            Assert.AreEqual(3, storage.Grids[0].Items.Count);
            Assert.AreEqual(0, collection.CountNewIn(storage));
        }
    }
}
