using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using ProjectCook.Items;
using ProjectCook.Stations;

namespace ProjectCook.Editor
{
    /// <summary>ตรวจข้อมูลทั้งโปรเจกต์ที่พังแบบเงียบๆ: รหัสว่างหรือซ้ำ รหัสที่อ้างถึงแต่ไม่มีใครส่ง ช่องที่ต้องมีแต่ว่าง script ที่หาย และจุดวางที่หลุดช่องโปร่ง</summary>
    // อ่านช่อง private ผ่าน SerializedObject และอ่านฉากจากไฟล์ตรงๆ จึงไม่ต้องเปิดฉากและไม่แก้อะไรเลย
    // จุดวางกับช่องโปร่งต้องใช้ตำแหน่งจริง จึงตรวจเฉพาะฉากที่เปิดอยู่
    internal static class ProjectValidator
    {
        private const string LogTag = "[ProjectValidator]";

        private static readonly Regex ScriptGuid = new Regex(@"m_Script: \{fileID: \d+, guid: ([0-9a-f]{32}), type: 3\}");

        private struct Problem
        {
            public string Message;
            public Object Context;
        }

        [MenuItem("Project Cook/Validate Project")]
        private static void Run()
        {
            var problems = new List<Problem>();
            List<ScriptableObject> assets = LoadGameData();
            SceneData scenes = ReadSceneFiles(problems);

            CheckIds(assets, problems);
            CheckReferences(assets, scenes, problems);
            CheckItems(assets, problems);
            CheckOpenScenes(problems);

            foreach (Problem problem in problems)
            {
                Debug.LogWarning($"{LogTag} {problem.Message}", problem.Context);
            }
            Debug.Log(problems.Count == 0
                ? $"{LogTag} ไม่พบปัญหา (จุดวางและช่องโปร่งตรวจเฉพาะฉากที่เปิดอยู่)"
                : $"{LogTag} พบ {problems.Count} ปัญหา (จุดวางและช่องโปร่งตรวจเฉพาะฉากที่เปิดอยู่)");
        }

        // ---------- รหัส ----------

        private static void CheckIds(List<ScriptableObject> assets, List<Problem> problems)
        {
            CheckUnique(assets, "ItemDefinitionSO", "itemId", "ไอเทม", problems);
            CheckUnique(assets, "QuestSO", "questId", "เควส", problems);
            CheckUnique(assets, "NPCProfileSO", "npcId", "NPC", problems);
            CheckUnique(assets, "CutsceneSO", "cutsceneId", "cutscene", problems);
            CheckUnique(assets, "MeterSO", "meterId", "meter", problems);
        }

        private static void CheckUnique(List<ScriptableObject> assets, string typeName, string field, string label, List<Problem> problems)
        {
            var seen = new Dictionary<string, Object>();
            foreach (ScriptableObject asset in OfType(assets, typeName))
            {
                string id = ReadString(asset, field);
                if (string.IsNullOrEmpty(id))
                {
                    Add(problems, $"รหัส{label}ว่าง: {asset.name}", asset);
                    continue;
                }

                if (seen.TryGetValue(id, out Object first)) Add(problems, $"รหัส{label} \"{id}\" ซ้ำกันที่ {first.name} กับ {asset.name}", asset);
                else seen[id] = asset;
            }
        }

        // ---------- รหัสที่อ้างถึง ----------

        private static void CheckReferences(List<ScriptableObject> assets, SceneData scenes, List<Problem> problems)
        {
            var questIds = Collect(assets, "QuestSO", "questId");
            var npcIds = Collect(assets, "NPCProfileSO", "npcId");

            // ผู้ส่งเหตุการณ์: กล่องในฉาก และ cutscene ที่ส่งเหตุการณ์ตอนจบ
            var eventSenders = new HashSet<string>(scenes.EventIds);
            eventSenders.UnionWith(Collect(assets, "CutsceneSO", "finishEvent"));

            foreach (ScriptableObject asset in OfType(assets, "ReachLocationObjectiveSO"))
            {
                RequireKnown(ReadString(asset, "eventId"), eventSenders, $"เป้าหมาย {asset.name} รอเหตุการณ์", "ไม่มี WorldEventTrigger หรือ cutscene ไหนส่ง", asset, problems);
            }
            foreach (ScriptableObject asset in OfType(assets, "TalkToObjectiveSO"))
            {
                RequireKnown(ReadString(asset, "speakerId"), npcIds, $"เป้าหมาย {asset.name} รอคุยกับ", "ไม่ตรงกับ NPC ไหน", asset, problems);
            }
            // ว่าง = ส่งให้ผู้ให้เควส ตามที่ ServeDishObjectiveSO ออกแบบไว้
            foreach (ScriptableObject asset in OfType(assets, "ServeDishObjectiveSO"))
            {
                RequireKnown(ReadString(asset, "recipientId"), npcIds, $"เป้าหมาย {asset.name} ส่งอาหารให้", "ไม่ตรงกับ NPC ไหน", asset, problems, allowEmpty: true);
            }

            // ตัวกระตุ้นของ cutscene: 0 = WorldEvent, 1 = QuestStarted, 2 = QuestCompleted, 3 = DialogueEnded (ตาม CutsceneTrigger)
            foreach (ScriptableObject asset in OfType(assets, "CutsceneSO"))
            {
                var serialized = new SerializedObject(asset);
                int trigger = serialized.FindProperty("trigger").enumValueIndex;
                string id = serialized.FindProperty("triggerId").stringValue;
                HashSet<string> known = trigger == 0 ? eventSenders : trigger == 3 ? npcIds : questIds;
                RequireKnown(id, known, $"cutscene {asset.name} รอ", "ไม่มีใครส่ง หรือไม่ตรงกับรหัสที่มีอยู่", asset, problems);
            }

            foreach (KeyValuePair<string, string> door in scenes.DoorSpawnIds)
            {
                if (!scenes.SpawnIds.Contains(door.Key)) Add(problems, $"ประตูในฉาก {door.Value} พาไปจุดเกิด \"{door.Key}\" ที่ไม่มี LocationSpawn ไหนใช้", AssetDatabase.LoadAssetAtPath<Object>(door.Value));
            }
        }

        private static void RequireKnown(string id, HashSet<string> known, string what, string why, Object context, List<Problem> problems, bool allowEmpty = false)
        {
            if (string.IsNullOrEmpty(id))
            {
                if (!allowEmpty) Add(problems, $"{what} รหัสว่าง", context);
                return;
            }
            if (!known.Contains(id)) Add(problems, $"{what} \"{id}\" {why}", context);
        }

        // ---------- ไอเทมและป้าย ----------

        private static void CheckItems(List<ScriptableObject> assets, List<Problem> problems)
        {
            var usedTags = new HashSet<ItemTagSO>();
            foreach (ScriptableObject asset in OfType(assets, "ItemDefinitionSO"))
            {
                var definition = (ItemDefinitionSO)asset;
                if (definition.Prefab == null) Add(problems, $"ไอเทม {asset.name} ไม่มี Prefab ทิ้งหรือวางลงฉากไม่ได้", asset);

                SerializedProperty tags = new SerializedObject(asset).FindProperty("tags");
                for (int i = 0; i < tags.arraySize; i++)
                {
                    if (tags.GetArrayElementAtIndex(i).objectReferenceValue is ItemTagSO tag) usedTags.Add(tag);
                }
            }

            foreach (ScriptableObject asset in OfType(assets, "ItemTagSO"))
            {
                if (!usedTags.Contains((ItemTagSO)asset)) Add(problems, $"ป้าย {asset.name} ไม่มีไอเทมไหนติดไว้ จุดที่รับป้ายนี้จะไม่รับอะไรเลย", asset);
            }
        }

        // ---------- ฉากที่เปิดอยู่: จุดวางและช่องโปร่ง ----------

        private static void CheckOpenScenes(List<Problem> problems)
        {
            foreach (PlacementPoint point in Object.FindObjectsByType<PlacementPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                SerializedProperty accepts = new SerializedObject(point).FindProperty("accepts");
                if (accepts.arraySize == 0) Add(problems, $"จุดวาง {PathOf(point.transform)} ไม่ได้ตั้งป้ายที่รับ จะไม่รับอะไรเลย", point);
            }

            foreach (Station station in Object.FindObjectsByType<Station>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (station.GetComponentsInChildren<Collider>(true).Length == 0) Add(problems, $"สถานี {station.name} ไม่มี collider ให้เล็ง กด F เข้าไม่ได้", station);
                CheckHole(station.name, station.StationCamera, station.PanelHole, station.GetComponentsInChildren<PlacementPoint>(true), station, problems);
            }

            foreach (SubStation subStation in Object.FindObjectsByType<SubStation>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                CheckHole(subStation.name, subStation.ViewCamera, subStation.PanelHole, subStation.PlacementPoints(), subStation, problems);
            }
        }

        private static void CheckHole(string owner, Unity.Cinemachine.CinemachineCamera camera, Rect hole, IEnumerable<PlacementPoint> points, Object context, List<Problem> problems)
        {
            if (camera == null)
            {
                Add(problems, $"สถานี {owner} ไม่มีกล้อง", context);
                return;
            }

            foreach (PlacementPoint point in points)
            {
                if (!StationView.IsInsideHole(camera, hole, point.transform.position)) Add(problems, $"จุดวาง {PathOf(point.transform)} หลุดช่องโปร่งของ {owner} ผู้เล่นจะลากของไปวางไม่ได้", point);
            }
        }

        // ---------- อ่านไฟล์ฉากและ prefab ----------

        private class SceneData
        {
            public readonly HashSet<string> EventIds = new HashSet<string>();
            public readonly HashSet<string> SpawnIds = new HashSet<string>();
            public readonly Dictionary<string, string> DoorSpawnIds = new Dictionary<string, string>();
        }

        // แต่ละก้อนในไฟล์ฉากคือ object หนึ่งตัว หา script ของก้อนจาก guid แล้วอ่านช่องที่ต้องการเป็นข้อความ
        private static SceneData ReadSceneFiles(List<Problem> problems)
        {
            var data = new SceneData();
            string triggerGuid = GuidOfScript("WorldEventTrigger");
            string spawnGuid = GuidOfScript("LocationSpawn");
            string doorGuid = GuidOfScript("LocationDoor");

            var paths = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" })) paths.Add(AssetDatabase.GUIDToAssetPath(guid));
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" })) paths.Add(AssetDatabase.GUIDToAssetPath(guid));

            var missingReported = new HashSet<string>();
            foreach (string path in paths)
            {
                string text = File.ReadAllText(path);

                // ค่าที่ตั้งทับบน prefab ที่วางในฉาก เก็บเป็นรายการแก้ ไม่ได้อยู่ในก้อนของ component
                foreach (Match changed in OverrideValue("eventId").Matches(text)) AddIfAny(data.EventIds, changed.Groups[1].Value.Trim());
                foreach (Match changed in OverrideValue("spawnId").Matches(text)) AddIfAny(data.SpawnIds, changed.Groups[1].Value.Trim());

                foreach (string block in text.Split(new[] { "\n--- " }, System.StringSplitOptions.None))
                {
                    Match script = ScriptGuid.Match(block);
                    if (!script.Success) continue;

                    string guid = script.Groups[1].Value;
                    if (string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(guid)))
                    {
                        if (missingReported.Add(path)) Add(problems, $"{path} มี component ที่ script หายไป", AssetDatabase.LoadAssetAtPath<Object>(path));
                        continue;
                    }

                    if (guid == triggerGuid) AddIfAny(data.EventIds, ReadYamlString(block, "eventId"));
                    else if (guid == spawnGuid) AddIfAny(data.SpawnIds, ReadYamlString(block, "spawnId"));
                    else if (guid == doorGuid)
                    {
                        string id = ReadYamlString(block, "spawnId");
                        if (!string.IsNullOrEmpty(id)) data.DoorSpawnIds[id] = path;
                    }
                }
            }
            return data;
        }

        private static Regex OverrideValue(string field) => new Regex($@"propertyPath: {field}\s*\n\s*value: (.*)");

        private static string ReadYamlString(string block, string field)
        {
            Match match = Regex.Match(block, $@"\n  {field}: ?(.*)");
            return match.Success ? match.Groups[1].Value.Trim() : null;
        }

        private static void AddIfAny(HashSet<string> set, string value)
        {
            if (!string.IsNullOrEmpty(value)) set.Add(value);
        }

        private static string GuidOfScript(string className)
        {
            foreach (string guid in AssetDatabase.FindAssets($"{className} t:MonoScript"))
            {
                if (Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid)) == className) return guid;
            }
            return null;
        }

        // ---------- ตัวช่วย ----------

        private static List<ScriptableObject> LoadGameData()
        {
            var assets = new List<ScriptableObject>();
            foreach (string guid in AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets/GameData" }))
            {
                foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)))
                {
                    if (asset is ScriptableObject scriptable && !assets.Contains(scriptable)) assets.Add(scriptable);
                }
            }
            return assets;
        }

        // เทียบชื่อชนิดรวมชนิดแม่ ข้อมูลของ assembly อื่นจึงตรวจได้โดยไม่ต้องอ้างถึงมัน
        private static IEnumerable<ScriptableObject> OfType(List<ScriptableObject> assets, string typeName)
        {
            foreach (ScriptableObject asset in assets)
            {
                for (System.Type type = asset.GetType(); type != null; type = type.BaseType)
                {
                    if (type.Name != typeName) continue;

                    yield return asset;
                    break;
                }
            }
        }

        private static HashSet<string> Collect(List<ScriptableObject> assets, string typeName, string field)
        {
            var ids = new HashSet<string>();
            foreach (ScriptableObject asset in OfType(assets, typeName)) AddIfAny(ids, ReadString(asset, field));
            return ids;
        }

        private static string ReadString(Object asset, string field)
        {
            SerializedProperty property = new SerializedObject(asset).FindProperty(field);
            return property != null ? property.stringValue : null;
        }

        private static string PathOf(Transform transform)
        {
            string path = transform.name;
            for (Transform parent = transform.parent; parent != null; parent = parent.parent) path = $"{parent.name}/{path}";
            return path;
        }

        private static void Add(List<Problem> problems, string message, Object context) =>
            problems.Add(new Problem { Message = message, Context = context });
    }
}
