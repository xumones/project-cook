using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectCook.Cooking
{
    /// <summary>เสียงของภาชนะ: เสียงของตกลงมา เสียงสุก และเสียงซู่ซ่าระหว่างทอด</summary>
    [DisallowMultipleComponent]
    public class ContainerAudioController : MonoBehaviour
    {
        [Header("Target Container")]
        [Tooltip("เว้นว่าง = หาบน GameObject นี้ หรือ parent/child")]
        [SerializeField] private FoodContainer foodContainer;

        [Header("Audio References")]
        [Tooltip("สำหรับเสียงครั้งเดียว (ตก/สุก) แยกจากเสียงซู่ซ่าที่วนอยู่ จะได้ไม่แย่ง pitch กัน เว้นว่าง = สร้างให้")]
        [SerializeField] private AudioSource sfxAudioSource;

        [Header("Fade Settings")]
        [Tooltip("เสียงดังขึ้นเร็วแค่ไหนตอนเริ่มทอด")]
        [Range(0.1f, 5.0f)]
        [SerializeField] private float fadeInSpeed = 1.0f;

        [Tooltip("เสียงเบาลงเร็วแค่ไหนตอนหยุดทอด")]
        [Range(0.1f, 5.0f)]
        [SerializeField] private float fadeOutSpeed = 1.0f;

        [Header("Optimization Settings")]
        [Tooltip("เช็คว่ามีอะไรทอดอยู่ทุกกี่วินาที (เช็คแต่ละครั้งยิง Raycast)")]
        [Range(0.05f, 0.5f)]
        [SerializeField] private float checkInterval = 0.5f;

        [Tooltip("เสียงซู่ซ่าต่างชนิดเล่นพร้อมกันได้สูงสุดกี่เสียง เลือกชนิดที่มีหลายชิ้นที่สุดก่อน")]
        [Range(1, 4)]
        [SerializeField] private int maxConcurrentVoices = 3;

        // นับตามชนิดวัตถุดิบ ไม่ใช่ตาม clip เพราะ pitch ต่างกันได้แม้ clip เดียวกัน
        private struct SizzleGroup
        {
            public IngredientDataSO Data;
            public int Count;
        }

        private class SizzleVoice
        {
            public AudioSource Source;
            public IngredientDataSO CurrentData;
            public float TargetVolume;
            public float FadeSpeed;
        }

        private static readonly Comparison<SizzleGroup> DescendingByCount = (a, b) => b.Count.CompareTo(a.Count);

        private readonly List<SizzleGroup> groups = new List<SizzleGroup>(8);
        private SizzleVoice[] voices;
        private bool[] voiceMatchedBuffer;
        private bool[] selectedConsumedBuffer;

        private float checkTimer = 0f;

        private void Awake()
        {
            if (foodContainer == null)
            {
                foodContainer = FoodContainer.FindFor(this);
            }

            InitAudioSources();
        }

        /// <summary>สร้าง AudioSource ที่ยังไม่มี</summary>
        private void InitAudioSources()
        {
            if (sfxAudioSource == null)
            {
                sfxAudioSource = GetComponent<AudioSource>();
                if (sfxAudioSource == null)
                {
                    sfxAudioSource = gameObject.AddComponent<AudioSource>();
                }
            }

            if (sfxAudioSource != null)
            {
                sfxAudioSource.playOnAwake = false;
                sfxAudioSource.loop = false;
                sfxAudioSource.dopplerLevel = 0f;
                sfxAudioSource.spatialBlend = 1f;
            }

            if (voices == null || voices.Length != maxConcurrentVoices)
            {
                voices = new SizzleVoice[maxConcurrentVoices];
                voiceMatchedBuffer = new bool[maxConcurrentVoices];
                selectedConsumedBuffer = new bool[maxConcurrentVoices];

                for (int i = 0; i < maxConcurrentVoices; i++)
                {
                    var source = gameObject.AddComponent<AudioSource>();
                    source.playOnAwake = false;
                    source.loop = true;
                    source.dopplerLevel = 0f;
                    source.spatialBlend = 1f;
                    voices[i] = new SizzleVoice { Source = source };
                }
            }
        }

        private void OnEnable()
        {
            if (foodContainer != null)
            {
                foodContainer.OnIngredientDropped += HandleIngredientDropped;
                foodContainer.OnIngredientCooked += HandleIngredientCooked;
            }
        }

        private void OnDisable()
        {
            if (foodContainer != null)
            {
                foodContainer.OnIngredientDropped -= HandleIngredientDropped;
                foodContainer.OnIngredientCooked -= HandleIngredientCooked;
            }
        }

        private void HandleIngredientDropped(IngredientDataSO data)
        {
            PlayDropSFX(data);
            // ของเพิ่งตกลงมา เช็คทันทีไม่ต้องรอรอบ
            checkTimer = checkInterval;
        }

        private void HandleIngredientCooked(IngredientDataSO data)
        {
            PlayCookedDoneSFX(data);
        }

        private void PlayDropSFX(IngredientDataSO data)
        {
            if (data != null && data.DropSFX != null && sfxAudioSource != null)
            {
                float randomOffset = UnityEngine.Random.Range(-data.PitchRandomness, data.PitchRandomness);
                sfxAudioSource.pitch = 1f + randomOffset;
                sfxAudioSource.PlayOneShot(data.DropSFX, data.SFXVolume);
            }
        }

        private void PlayCookedDoneSFX(IngredientDataSO data)
        {
            if (data != null && data.CookedDoneSFX != null && sfxAudioSource != null)
            {
                sfxAudioSource.pitch = 1f;
                sfxAudioSource.PlayOneShot(data.CookedDoneSFX, data.SFXVolume);
            }
        }

        private void Update()
        {
            if (foodContainer == null || voices == null) return;

            // เช็คการทอดเป็นรอบเพราะต้องยิง Raycast ส่วนความดังไล่ทุกเฟรมให้นุ่ม
            checkTimer += Time.deltaTime;
            if (checkTimer >= checkInterval)
            {
                checkTimer = 0f;
                EvaluateCookingAudioState();
            }

            UpdateVolumeInterpolation();
        }

        private void EvaluateCookingAudioState()
        {
            var items = foodContainer.Contents;
            groups.Clear();

            float heat = foodContainer.Heat;
            if (heat > 0f)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    var entry = items[i];
                    IngredientInstance ingredient = entry.Ingredient;
                    if (ingredient == null || !ingredient.gameObject.activeInHierarchy || ingredient.IsBurnt) continue;

                    var data = ingredient.Data;
                    if (data == null || data.SizzleSFX == null) continue;

                    if (!foodContainer.IsReceivingHeat(entry)) continue;

                    AddToGroup(data);
                }
            }

            // เล่นเฉพาะชนิดที่มีหลายชิ้นที่สุด ไม่เกินจำนวน voice
            groups.Sort(DescendingByCount);
            int selectedCount = Mathf.Min(groups.Count, voices.Length);

            // หลายเสียงพร้อมกันดังรวมกันเกิน จึงหารด้วยรากของจำนวนเสียง แล้วคูณความร้อน
            float loudnessScale = (selectedCount > 1 ? 1f / Mathf.Sqrt(selectedCount) : 1f) * heat;

            Array.Clear(voiceMatchedBuffer, 0, voiceMatchedBuffer.Length);
            Array.Clear(selectedConsumedBuffer, 0, selectedConsumedBuffer.Length);

            // voice ที่เล่นชนิดที่ยังถูกเลือกอยู่ เล่นต่อไม่ตัดกลางคัน
            for (int v = 0; v < voices.Length; v++)
            {
                var voice = voices[v];
                if (voice.CurrentData == null) continue;

                int selIdx = -1;
                for (int s = 0; s < selectedCount; s++)
                {
                    if (!selectedConsumedBuffer[s] && groups[s].Data == voice.CurrentData)
                    {
                        selIdx = s;
                        break;
                    }
                }

                if (selIdx >= 0)
                {
                    selectedConsumedBuffer[selIdx] = true;
                    voiceMatchedBuffer[v] = true;
                    voice.TargetVolume = ComputeClipVolume(groups[selIdx].Count, loudnessScale);
                    voice.FadeSpeed = fadeInSpeed;
                }
                else
                {
                    voice.TargetVolume = 0f;
                    voice.FadeSpeed = fadeOutSpeed;
                }
            }

            // ชนิดที่เพิ่งถูกเลือกได้ voice ที่เหลือ (ว่างอยู่ หรือกำลังเฟดออกเพราะชนิดเดิมหลุดไปแล้ว)
            int nextSelIdx = 0;
            for (int v = 0; v < voices.Length; v++)
            {
                if (voiceMatchedBuffer[v]) continue;

                while (nextSelIdx < selectedCount && selectedConsumedBuffer[nextSelIdx]) nextSelIdx++;
                if (nextSelIdx >= selectedCount) break;

                var voice = voices[v];
                var cc = groups[nextSelIdx];

                voice.Source.Stop();
                voice.Source.clip = cc.Data.SizzleSFX;
                voice.Source.pitch = cc.Data.SizzlePitch;
                voice.CurrentData = cc.Data;
                voice.TargetVolume = ComputeClipVolume(cc.Count, loudnessScale);
                voice.FadeSpeed = fadeInSpeed;

                selectedConsumedBuffer[nextSelIdx] = true;
                nextSelIdx++;
            }
        }

        private void AddToGroup(IngredientDataSO data)
        {
            for (int i = 0; i < groups.Count; i++)
            {
                if (groups[i].Data == data)
                {
                    var group = groups[i];
                    group.Count++;
                    groups[i] = group;
                    return;
                }
            }
            groups.Add(new SizzleGroup { Data = data, Count = 1 });
        }

        private static float ComputeClipVolume(int count, float loudnessScale)
        {
            return Mathf.Clamp01((0.35f + count * 0.12f) * loudnessScale);
        }

        private void UpdateVolumeInterpolation()
        {
            for (int i = 0; i < voices.Length; i++)
            {
                var voice = voices[i];
                var source = voice.Source;
                float currentVol = source.volume;

                // ต้องมีคลิปก่อน ไม่งั้น isPlaying เป็น false ตลอด แล้ว Play() ถูกเรียกทุกเฟรม
                if (voice.TargetVolume > 0.001f && source.clip != null && !source.isPlaying)
                {
                    source.volume = 0f;
                    currentVol = 0f;
                    source.Play();
                }

                if (!Mathf.Approximately(currentVol, voice.TargetVolume))
                {
                    source.volume = Mathf.MoveTowards(currentVol, voice.TargetVolume, voice.FadeSpeed * Time.deltaTime);
                }

                if (voice.TargetVolume <= 0.001f && source.volume <= 0.001f && source.isPlaying)
                {
                    // ไม่ล้าง clip เผื่อสถานะสลับไปมา (คีบขึ้นลง) จะได้ไม่โหลดคลิปซ้ำ
                    source.Pause();
                }
            }
        }
    }
}
