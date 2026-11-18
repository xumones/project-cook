using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectCook.Core
{
    /// <summary>ไฟล์ save ก้อนเดียวของเกม: รวมส่วนที่แต่ละระบบลงทะเบียนไว้ save อัตโนมัติเฉพาะตอนอยู่ในพื้นที่ที่ไม่ใช่ข้างนอก</summary>
    // ตอนพัฒนา save ปิดเป็นค่าเริ่มต้น กด Play แล้วเริ่มใหม่ทุกครั้ง ปุ่ม Dev/ToggleSave เปิดปิดและจำค่าข้ามการกด Play เกมจริง save เสมอ
    // ข้อมูลเดิมห้ามหายเพราะระบบเดียวพัง: ไฟล์ที่อ่านไม่ได้ถูกย้ายเก็บ และส่วนที่พังเขียนข้อมูลล่าสุดที่ดีกลับไปแทน
    public class SaveService : SceneSingleton<SaveService>
    {
        private const int Version = 1;
        private const string DevEnabledKey = "ProjectCook.DevSaveEnabled";

        [Tooltip("ปุ่มเปิดปิดการ save ตอนพัฒนา (Dev/ToggleSave)")]
        [SerializeField] private InputActionReference toggleAction;

        [Tooltip("save อัตโนมัติทุกกี่วินาทีระหว่างอยู่ในพื้นที่ที่ save ได้")]
        [Min(5f)]
        [SerializeField] private float autosaveInterval = 30f;

        private readonly Dictionary<string, ISaveSection> sections = new Dictionary<string, ISaveSection>();

        // ข้อมูลที่เจ้าของไม่ได้ลงทะเบียนอยู่ (ยังไม่โหลด หรือถูกปลดไปแล้ว) ต้องเขียนกลับทุกครั้งแม้ไม่มีใครรับ
        private readonly Dictionary<string, string> unclaimed = new Dictionary<string, string>();

        // ข้อมูลล่าสุดที่ดีของแต่ละส่วน ใช้แทนเมื่อจดข้อมูลส่วนนั้นไม่ได้
        private readonly Dictionary<string, string> lastGood = new Dictionary<string, string>();

        // ส่วนที่คืนข้อมูลไม่สำเร็จ สถานะในเกมไม่ตรงกับไฟล์ จึงเขียนข้อมูลเดิมกลับแทนการจดใหม่จนกว่าจะเริ่มเกมใหม่
        private readonly HashSet<string> restoreFailed = new HashSet<string>();

        private LocationLoader loader;
        private float nextAutosave;

        /// <summary>เปิดการ save อยู่ไหม ปิด = ไม่อ่านไม่เขียนไฟล์</summary>
        public bool IsEnabled { get; private set; }

        public event Action EnabledChanged;

        private static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");

        // สำเนาของไฟล์ก่อนเขียนทับครั้งล่าสุด ใช้แทนเมื่อไฟล์หลักอ่านไม่ได้
        private static string BackupPath => FilePath + ".bak";

        private static string TempPath => FilePath + ".tmp";

        protected override void Awake()
        {
            base.Awake();
            if (Instance != this) return;

            IsEnabled = !Debug.isDebugBuild || PlayerPrefs.GetInt(DevEnabledKey, 0) == 1;
            if (IsEnabled) Load();
        }

        private void Start()
        {
            loader = LocationLoader.Instance;
            if (loader != null) loader.Arrived += HandleArrived;
            nextAutosave = Time.unscaledTime + autosaveInterval;
        }

        protected override void OnDestroy()
        {
            if (loader != null) loader.Arrived -= HandleArrived;
            base.OnDestroy();
        }

        /// <summary>ลงทะเบียนส่วนของระบบหนึ่ง ถ้าไฟล์มีข้อมูลของส่วนนี้จะคืนให้ทันที</summary>
        public void Register(ISaveSection section)
        {
            string key = section.SectionKey;
            sections[key] = section;
            if (!unclaimed.TryGetValue(key, out string data)) return;

            unclaimed.Remove(key);
            lastGood[key] = data;
            try
            {
                section.Restore(data);
            }
            catch (Exception e)
            {
                restoreFailed.Add(key);
                Debug.LogError($"[SaveService] คืนข้อมูลส่วน '{key}' ไม่สำเร็จ จะเก็บข้อมูลเดิมไว้ในไฟล์โดยไม่จดทับ", this);
                Debug.LogException(e, this);
            }
        }

        public void Unregister(ISaveSection section)
        {
            string key = section.SectionKey;
            if (!sections.TryGetValue(key, out ISaveSection registered) || registered != section) return;

            sections.Remove(key);

            // เจ้าของถูกปลด (เช่น ฉากพื้นที่ถูกปลด) ข้อมูลยังต้องอยู่ในไฟล์ จดตอนนี้ไม่ได้เพราะของในฉากอาจถูกทำลายไปบางส่วนแล้ว
            if (lastGood.TryGetValue(key, out string data)) unclaimed[key] = data;
        }

        private void Update()
        {
            if (Debug.isDebugBuild && toggleAction.WasPressedThisFrame()) ToggleDevSave();

            if (IsEnabled && CanSaveHere && Time.unscaledTime >= nextAutosave) Save();
        }

        private void OnApplicationQuit()
        {
            if (IsEnabled && CanSaveHere) Save();
        }

        // ข้างนอกไม่ save ตาย/ออกเกมกลางทาง = กลับไปที่ save ล่าสุดในบ้าน
        private bool CanSaveHere =>
            loader != null && loader.Current != null && !loader.Current.IsOutside
            && GameModeManager.Instance != null && GameModeManager.Instance.CurrentMode != GameMode.Loading;

        private void HandleArrived(LocationSO location)
        {
            if (IsEnabled && !location.IsOutside) Save();
        }

        public void Save()
        {
            var data = new Dictionary<string, string>(unclaimed);
            foreach (KeyValuePair<string, ISaveSection> section in sections)
            {
                data[section.Key] = CaptureOrLastGood(section.Key, section.Value);
            }

            Write(SaveFileFormat.Write(Version, data));
            nextAutosave = Time.unscaledTime + autosaveInterval;
        }

        private string CaptureOrLastGood(string key, ISaveSection section)
        {
            if (!restoreFailed.Contains(key))
            {
                try
                {
                    string captured = section.Capture();
                    lastGood[key] = captured;
                    return captured;
                }
                catch (Exception e)
                {
                    Debug.LogError($"[SaveService] จดข้อมูลส่วน '{key}' ไม่สำเร็จ ใช้ข้อมูลล่าสุดที่ดีแทน", this);
                    Debug.LogException(e, this);
                }
            }

            return lastGood.TryGetValue(key, out string old) ? old : string.Empty;
        }

        // เขียนไฟล์ชั่วคราวก่อนแล้วสลับเข้าแทนที่ ไฟล์จริงจึงมีอยู่เสมอแม้เกมดับกลางการเขียน
        private void Write(string json)
        {
            try
            {
                File.WriteAllText(TempPath, json);
                if (File.Exists(FilePath)) File.Replace(TempPath, FilePath, BackupPath);
                else File.Move(TempPath, FilePath);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError($"[SaveService] เขียนไฟล์ save ไม่สำเร็จ: {e.Message}", this);
            }
        }

        private void Load()
        {
            if (TryLoadFrom(FilePath)) return;

            // ไฟล์หลักใช้ไม่ได้ ลองสำเนาก่อนเขียนทับครั้งล่าสุด
            if (TryLoadFrom(BackupPath))
            {
                Debug.LogWarning("[SaveService] ใช้ไฟล์สำรองแทนไฟล์หลัก", this);
            }
        }

        private bool TryLoadFrom(string path)
        {
            if (!File.Exists(path)) return false;

            string json;
            try
            {
                json = File.ReadAllText(path);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError($"[SaveService] อ่าน {Path.GetFileName(path)} ไม่ได้: {e.Message}", this);
                return false;
            }

            if (!SaveFileFormat.TryRead(json, Version, out Dictionary<string, string> loaded, out string problem))
            {
                SetAside(path, problem);
                return false;
            }

            foreach (KeyValuePair<string, string> section in loaded)
            {
                unclaimed[section.Key] = section.Value;
            }
            return true;
        }

        // ย้ายไฟล์ที่ใช้ไม่ได้ไปเก็บไว้ ไม่ให้ save รอบถัดไปเขียนทับ ยังเปิดดูหรือกู้เองได้ภายหลัง
        private void SetAside(string path, string problem)
        {
            string kept = $"{path}.unreadable-{DateTime.Now:yyyyMMdd-HHmmss}";
            try
            {
                File.Move(path, kept);
                Debug.LogError($"[SaveService] {Path.GetFileName(path)} ใช้ไม่ได้ ({problem}) ย้ายไปเก็บที่ {kept}", this);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError($"[SaveService] {Path.GetFileName(path)} ใช้ไม่ได้ ({problem}) และย้ายไปเก็บไม่ได้: {e.Message}", this);
            }
        }

        // เปิด = เริ่มบันทึกตั้งแต่ตอนนี้ ไม่โหลด save เก่าที่อาจเข้ากับโค้ดใหม่ไม่ได้
        private void ToggleDevSave()
        {
            IsEnabled = !IsEnabled;
            PlayerPrefs.SetInt(DevEnabledKey, IsEnabled ? 1 : 0);
            PlayerPrefs.Save();

            if (IsEnabled)
            {
                unclaimed.Clear();
                lastGood.Clear();
                restoreFailed.Clear();
                if (File.Exists(FilePath)) File.Delete(FilePath);
                if (File.Exists(BackupPath)) File.Delete(BackupPath);
                if (CanSaveHere) Save();
            }

            Debug.Log($"[SaveService] Dev save {(IsEnabled ? "เปิด" : "ปิด")} ({FilePath})", this);
            EnabledChanged?.Invoke();
        }
    }
}
