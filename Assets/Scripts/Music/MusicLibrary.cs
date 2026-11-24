using System;
using System.Collections.Generic;
using UnityEngine;
using ProjectCook.Core;
using ProjectCook.Items;

namespace ProjectCook.Music
{
    /// <summary>คลังเพลงของผู้เล่น อยู่ใน Core จึงอยู่ตลอดเกมไม่ว่าเครื่องเล่นจะอยู่ฉากไหน</summary>
    public class MusicLibrary : SceneSingleton<MusicLibrary>, ISaveSection
    {
        [Serializable]
        private class SaveData
        {
            public List<string> discIds = new List<string>();
        }

        [Tooltip("แผ่นที่มีในคลังตั้งแต่เริ่มเกม ต้องมีอย่างน้อยหนึ่งแผ่น เครื่องเล่นจะได้มีเพลงเสมอ")]
        [SerializeField] private List<DiscSO> startingDiscs = new List<DiscSO>();

        public DiscCollection Collection { get; } = new DiscCollection();

        /// <summary>จำนวนแผ่นทั้งหมดที่มีในเกม</summary>
        public int TotalDiscs
        {
            get
            {
                int count = 0;
                foreach (ItemDefinitionSO item in ItemDatabaseSO.Instance.Items)
                {
                    if (item is DiscSO) count++;
                }
                return count;
            }
        }

        protected override void Awake()
        {
            base.Awake();
            foreach (DiscSO disc in startingDiscs) Collection.TryAdd(disc);
        }

        private void Start() => SaveService.Instance?.Register(this);

        protected override void OnDestroy()
        {
            SaveService.Instance?.Unregister(this);
            base.OnDestroy();
        }

        public string SectionKey => "music_library";

        public string Capture()
        {
            var data = new SaveData();
            foreach (DiscSO disc in Collection.Discs) data.discIds.Add(disc.ItemId);
            return JsonUtility.ToJson(data);
        }

        // แผ่นเริ่มต้นใส่ไว้แล้วตั้งแต่ Awake จึงเติมเฉพาะที่ยังไม่มี
        public void Restore(string data)
        {
            foreach (string id in JsonUtility.FromJson<SaveData>(data).discIds)
            {
                if (ItemDatabaseSO.Instance.Find(id) is DiscSO disc) Collection.TryAdd(disc);
                else Debug.LogWarning($"[MusicLibrary] ไม่พบแผ่นรหัส '{id}' ใน ItemDatabase ข้ามแผ่นนี้", this);
            }
        }
    }
}
