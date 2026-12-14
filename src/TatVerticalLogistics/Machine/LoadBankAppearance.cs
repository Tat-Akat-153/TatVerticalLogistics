using System;
using UnityEngine;

namespace TatVerticalLogistics.Machine
{
    /// <summary>
    /// All texture pixels are generated in code. The model uses a vanilla power building as a
    /// structural/collision template; material color, emissive strips and animation parameters
    /// are replaced at runtime without distributing any game art.
    /// </summary>
    public static class LoadBankAppearance
    {
        public static Texture2D PanelTexture;
        public static Texture2D EmissionTexture;
        public static Sprite Icon;
        public static Sprite RecipeIcon;
        private static Material panelMaterial;
        private static Material emissionMaterial;
        private static int animationFrame;

        public static void Generate()
        {
            if (Icon != null) return;
            try
            {
                Icon = PixelArt.CreateLoadIcon(128, false);
                RecipeIcon = PixelArt.CreateLoadIcon(128, true);
                PanelTexture = PixelArt.CreatePanelTexture(128, false);
                EmissionTexture = PixelArt.CreatePanelTexture(128, true);
                PanelTexture.wrapMode = TextureWrapMode.Repeat;
                EmissionTexture.wrapMode = TextureWrapMode.Repeat;
                panelMaterial = CreateMaterial("_Color", new Color(0.34f, 0.39f, 0.42f, 1f), PanelTexture, false);
                emissionMaterial = CreateMaterial("_EmissionColor", new Color(0.12f, 0.85f, 1f, 1f), EmissionTexture, true);
                Log.Info("Generated original procedural load-bank icons and textures.");
            }
            catch (Exception ex)
            {
                Log.Warning("Procedural texture generation fell back to vanilla materials: " + ex.Message);
            }
        }

        private static Material CreateMaterial(string colorProperty, Color tint, Texture texture, bool emissive)
        {
            // DSP custom shaders vary by version. Standard is only a safe editor fallback; when a
            // template material exists, ApplyToDesc clones that instead and assigns known slots.
            var shader = Shader.Find(emissive ? "Legacy Shaders/Specular" : "Standard");
            if (shader == null) return null;
            var m = new Material(shader) { name = emissive ? "TVL_EnergyStrips" : "TVL_IndustrialPanels" };
            if (m.HasProperty(colorProperty)) m.SetColor(colorProperty, tint);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", texture);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", texture);
            if (emissive)
            {
                if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", texture);
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", tint * 1.7f);
                m.EnableKeyword("_EMISSION");
            }
            return m;
        }

        public static void ApplyToDesc(PrefabDesc desc)
        {
            if (desc == null) return;
            Generate();
            desc.isPowerConsumer = true;
            desc.workEnergyPerTick = PowerMath.WattsToJoulesPerTick(Plugin.Config.NormalizeDefault());
            desc.idleEnergyPerTick = desc.workEnergyPerTick;
            desc.isAssembler = false;
            desc.isLab = false;
            desc.isStorage = false;
            desc.isFractionator = false;
            desc.isStation = false;
            desc.isCollectStation = false;
            desc.isDispenser = false;
            desc.isPowerGen = false;
            desc.isPowerNode = false;
            desc.isAccumulator = false;
            desc.isPowerExchanger = false;
            desc.isEjector = false;
            desc.isSilo = false;
            desc.minerType = EMinerType.None;
            desc.isInserter = false;
            desc.isBelt = false;
            desc.isSplitter = false;
            desc.isMonitor = false;
            desc.isSpeaker = false;
            desc.isTank = false;
            desc.isTurret = false;
            desc.isBattleBase = false;
            desc.isFieldGenerator = false;
            desc.dragBuild = false;
            desc.dragBuildByGrid = false;
            desc.dragBuildByRect = false;
            desc.incCapacity = 0;
            desc.incItemId = null;

            // Power connection behavior is supplied by the consumer component. Do not retain
            // Tesla tower coverage from a power-node template.
            desc.powerCoverRadius = 0f;
            desc.powerConnectDistance = 0f;

            CloneAndTintMaterials(desc);
        }

        private static void CloneAndTintMaterials(PrefabDesc desc)
        {
            try
            {
                if (desc.materials != null)
                {
                    for (int i = 0; i < desc.materials.Length; i++)
                    {
                        if (desc.materials[i] == null) continue;
                        var m = new Material(desc.materials[i]) { name = "TVL_LoadBank_" + i };
                        Color metal = new Color(0.29f, 0.34f, 0.37f, 1f);
                        Color cyan = new Color(0.08f, 0.72f, 0.92f, 1f);
                        SetIfPresent(m, "_Color", i == desc.materials.Length - 1 ? cyan : metal);
                        SetIfPresent(m, "_BaseColor", i == desc.materials.Length - 1 ? cyan : metal);
                        if (i == desc.materials.Length - 1)
                        {
                            SetIfPresent(m, "_EmissionColor", cyan * 1.4f);
                            if (m.HasProperty("_EmissionMap") && EmissionTexture != null) m.SetTexture("_EmissionMap", EmissionTexture);
                        }
                        else if (PanelTexture != null && m.HasProperty("_MainTex"))
                        {
                            m.SetTexture("_MainTex", PanelTexture);
                        }
                        desc.materials[i] = m;
                    }
                }

                if (desc.lodMaterials != null)
                {
                    for (int lod = 0; lod < desc.lodMaterials.Length; lod++)
                    {
                        var source = desc.lodMaterials[lod];
                        if (source == null) continue;
                        var clones = new Material[source.Length];
                        for (int i = 0; i < source.Length; i++)
                        {
                            if (source[i] == null) continue;
                            clones[i] = new Material(source[i]) { name = "TVL_LoadBank_LOD" + lod + "_" + i };
                            Color c = i == source.Length - 1 ? new Color(0.08f, 0.72f, 0.92f, 1f) : new Color(0.29f, 0.34f, 0.37f, 1f);
                            SetIfPresent(clones[i], "_Color", c);
                            SetIfPresent(clones[i], "_BaseColor", c);
                            if (i == source.Length - 1) SetIfPresent(clones[i], "_EmissionColor", c * 1.4f);
                        }
                        desc.lodMaterials[lod] = clones;
                    }
                }
            }
            catch (Exception ex) { Log.Debug("Material tint partially skipped: " + ex.Message); }
        }

        private static void SetIfPresent(Material m, string property, Color value)
        {
            if (m.HasProperty(property)) m.SetColor(property, value);
        }

        public static void Animate(PlanetFactory factory)
        {
            if (factory == null || factory.entityAnimPool == null || factory.powerSystem == null) return;
            animationFrame++;
            if ((animationFrame & 3) != 0) return;
            // This lightweight pass only updates our own entities. The actual mesh animation is
            // driven by the native AnimData power field and emissive material below.
            for (int entityId = 1; entityId < factory.entityPool.Length; entityId++)
            {
                if (!LoadBankController.IsLoad(factory, entityId)) continue;
                float ratio = LoadBankController.SupplyRatio(factory, entityId, out _, out _);
                ref AnimData anim = ref factory.entityAnimPool[entityId];
                anim.power = ratio;
                anim.state = ratio > 0.01f ? 1u : 0u;
                anim.time += 0.0667f * Mathf.Max(0.15f, ratio);
                if (anim.time > 10000f) anim.time -= 10000f;
            }
        }
    }
}
