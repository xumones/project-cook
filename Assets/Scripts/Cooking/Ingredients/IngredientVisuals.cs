using UnityEngine;

namespace ProjectCook.Cooking
{
    /// <summary>แสดงความสุกของวัตถุดิบลงทุก Renderer ในตัว ผ่าน MaterialPropertyBlock</summary>
    // ค่าที่ไม่ได้ตั้งใน block ใช้ค่าของ material เอง (เช่น texture) จึงตั้งเฉพาะค่าที่เปลี่ยนตามความสุก
    // CookingMaterial ไล่ดิบ→สุก→ไหม้เองจาก progress ส่วน _BaseColor ใช้กับ material ทั่วไป (URP Lit) เช่นผักที่ไม่มี CookingMaterial
    [DisallowMultipleComponent]
    public class IngredientVisuals : MonoBehaviour
    {
        // เปลี่ยนน้อยกว่านี้ตาแยกไม่ออก ไม่ต้องส่งค่าใหม่ให้ GPU
        private const float ColorThresholdSqr = 0.000025f;
        private const float ValueThreshold = 0.005f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int SideAProgressId = Shader.PropertyToID("_SideAProgress");
        private static readonly int SideBProgressId = Shader.PropertyToID("_SideBProgress");
        private static readonly int BurntColorId = Shader.PropertyToID("_BurntColor");
        private static readonly int TintIntensityId = Shader.PropertyToID("_TintIntensity");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");

        // ทุกชิ้นของวัตถุดิบเดียวกันใช้ material และค่าเดียวกันเสมอ จึงใช้ block เดียวส่งให้ทุกตัว
        private Renderer[] renderers;
        private MaterialPropertyBlock propertyBlock;

        private Material blockMaterial;
        private float baseSmoothness;
        private bool applied;
        private Color lastColor;
        private float lastSideA;
        private float lastSideB;
        private float lastSmoothness;

        public void Init()
        {
            renderers = GetComponentsInChildren<Renderer>(true);
            propertyBlock = new MaterialPropertyBlock();
        }

        private bool HasRenderers => renderers != null && renderers.Length > 0;

        /// <summary>ตั้งการแสดงผลใหม่ทั้งชุดตามข้อมูลวัตถุดิบ</summary>
        public void Configure(IngredientDataSO data, float sideACookTime, float sideBCookTime, float omniCookTime)
        {
            if (HasRenderers && data != null && data.CookingMaterial != null) SetSharedMaterial(data.CookingMaterial);
            applied = false;
            ApplyVisuals(data, sideACookTime, sideBCookTime, omniCookTime);
        }

        /// <summary>สลับ material เฉพาะตอนไหม้ (ถ้าตั้ง BurntMaterial ไว้) ดิบ→สุกให้ shader ของ CookingMaterial ไล่เอง</summary>
        public void UpdateMaterialForState(CookingState state, IngredientDataSO data)
        {
            if (!HasRenderers || data == null) return;

            Material target = state == CookingState.Burnt && data.BurntMaterial != null ? data.BurntMaterial : data.CookingMaterial;
            if (target != null && renderers[0].sharedMaterial != target) SetSharedMaterial(target);
        }

        public void ApplyVisuals(IngredientDataSO data, float sideACookTime, float sideBCookTime, float omniCookTime)
        {
            if (!HasRenderers || data == null) return;

            Material material = renderers[0].sharedMaterial;
            if (material != blockMaterial)
            {
                // block ยังถือค่าของ material เก่า ล้างทิ้งแล้วอ่านความเงาตั้งต้นของตัวใหม่
                propertyBlock.Clear();
                blockMaterial = material;
                baseSmoothness = material != null && material.HasProperty(SmoothnessId) ? material.GetFloat(SmoothnessId) : data.RawSmoothness;
                applied = false;
            }

            float sideA = data.IsTwoSidedCooking ? Progress(sideACookTime, data) : Progress(omniCookTime, data);
            float sideB = data.IsTwoSidedCooking ? Progress(sideBCookTime, data) : sideA;
            float cookTime = data.IsTwoSidedCooking ? (sideACookTime + sideBCookTime) * 0.5f : omniCookTime;
            Color color = BurntTint(data, cookTime);
            float smoothness = SmoothnessAt(data, cookTime);

            if (applied && !HasVisibleChange(color, sideA, sideB, smoothness)) return;

            lastColor = color;
            lastSideA = sideA;
            lastSideB = sideB;
            lastSmoothness = smoothness;
            applied = true;

            propertyBlock.SetColor(BaseColorId, color);
            propertyBlock.SetFloat(SideAProgressId, sideA);
            propertyBlock.SetFloat(SideBProgressId, sideB);
            propertyBlock.SetColor(BurntColorId, data.BurntColor);
            propertyBlock.SetFloat(TintIntensityId, data.TintIntensity);
            propertyBlock.SetFloat(SmoothnessId, smoothness);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].SetPropertyBlock(propertyBlock);
            }
        }

        private void SetSharedMaterial(Material material)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].sharedMaterial = material;
            }
        }

        private bool HasVisibleChange(Color color, float sideA, float sideB, float smoothness)
        {
            Color diff = color - lastColor;
            return diff.r * diff.r + diff.g * diff.g + diff.b * diff.b + diff.a * diff.a >= ColorThresholdSqr
                   || Mathf.Abs(sideA - lastSideA) >= ValueThreshold
                   || Mathf.Abs(sideB - lastSideB) >= ValueThreshold
                   || Mathf.Abs(smoothness - lastSmoothness) >= ValueThreshold;
        }

        private static float Progress(float time, IngredientDataSO data) => data.CookTime > 0f ? time / data.CookTime : 0f;

        // 0 = เพิ่งสุก 1 = ไหม้เต็มที่
        private static float BurnRatio(IngredientDataSO data, float cookTime) =>
            data.BurnTime > 0f ? Mathf.Clamp01((cookTime - data.CookTime) / data.BurnTime) : 1f;

        private float SmoothnessAt(IngredientDataSO data, float cookTime)
        {
            if (cookTime > data.CookTime) return Mathf.Lerp(data.CookedSmoothness, data.BurntSmoothness, BurnRatio(data, cookTime));

            float cookRatio = data.CookTime > 0f ? Mathf.Clamp01(cookTime / data.CookTime) : 1f;
            return Mathf.Lerp(baseSmoothness, data.CookedSmoothness, cookRatio);
        }

        // ไม่ไหม้ = ขาว (ไม่ย้อมสี) ไหม้แล้วไล่เข้าหาสีไหม้ตามความเข้มที่ตั้งไว้
        private static Color BurntTint(IngredientDataSO data, float cookTime)
        {
            if (cookTime <= data.CookTime) return Color.white;

            Color burnt = Color.Lerp(Color.white, data.BurntColor, BurnRatio(data, cookTime));
            Color tint = Color.Lerp(Color.white, burnt, Mathf.Clamp01(data.TintIntensity));
            tint.a = 1f;
            return tint;
        }
    }
}
