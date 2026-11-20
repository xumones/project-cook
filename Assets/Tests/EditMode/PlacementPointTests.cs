using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using ProjectCook.Items;

namespace ProjectCook.Tests
{
    // กฎการรับของตามป้าย ส่วนการหาจุดว่างกับการตกลงใช้ฟิสิกส์ ทดสอบใน Play mode
    public class PlacementPointTests
    {
        private readonly List<Object> objects = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in objects) Object.DestroyImmediate(created);
            objects.Clear();
        }

        private ItemTagSO CreateTag()
        {
            var tag = ScriptableObject.CreateInstance<ItemTagSO>();
            objects.Add(tag);
            return tag;
        }

        private ItemDefinitionSO CreateDefinition(params ItemTagSO[] tags)
        {
            var definition = ScriptableObject.CreateInstance<ItemDefinitionSO>();
            SetArray(definition, "tags", tags);
            objects.Add(definition);
            return definition;
        }

        private PlacementPoint CreatePoint(params ItemTagSO[] accepts)
        {
            var go = new GameObject("point");
            objects.Add(go);
            PlacementPoint point = go.AddComponent<PlacementPoint>();
            SetArray(point, "accepts", accepts);
            return point;
        }

        private static void SetArray(Object target, string property, ItemTagSO[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty array = serialized.FindProperty(property);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [Test]
        public void Accepts_ItemWithAnAcceptedTag()
        {
            ItemTagSO ingredient = CreateTag();
            ItemTagSO dish = CreateTag();

            Assert.IsTrue(CreatePoint(dish, ingredient).Accepts(CreateDefinition(ingredient)));
        }

        [Test]
        public void Refuses_ItemWithoutAnAcceptedTag()
        {
            ItemTagSO ingredient = CreateTag();

            Assert.IsFalse(CreatePoint(ingredient).Accepts(CreateDefinition(CreateTag())));
            Assert.IsFalse(CreatePoint(ingredient).Accepts(CreateDefinition()));
        }

        [Test]
        public void PointWithoutTags_AcceptsNothing()
        {
            Assert.IsFalse(CreatePoint().Accepts(CreateDefinition(CreateTag())));
        }
    }
}
