using System;
using System.Collections.Generic;
using CommonAPI.Systems;
using CommonAPI.Systems.ModLocalization;
using UnityEngine;
using TatVerticalLogistics.Machine;
using xiaoye97;

namespace TatVerticalLogistics
{
    public static class ContentRegistry
    {
        public const string ItemNameKey = "TVL_LoadBank_Name";
        public const string ItemDescKey = "TVL_LoadBank_Desc";
        public const string RecipeDescKey = "TVL_LoadBank_RecipeDesc";
        public const string TechNameKey = "TVL_LoadBank_TechName";
        public const string TechDescKey = "TVL_LoadBank_TechDesc";

        public static int RuntimeItemId;
        public static int RuntimeModelId;
        public static int RuntimeRecipeId;
        public static int RuntimeTechId;
        public static bool Ready;
        private static bool registrationAttempted;
        private static readonly HashSet<int> reservedItemIds = new HashSet<int>();
        private static readonly HashSet<int> reservedModelIds = new HashSet<int>();
        private static readonly HashSet<int> reservedRecipeIds = new HashSet<int>();
        private static ModelProto registeredModel;
        private static ItemProto registeredItem;
        private static RecipeProto registeredRecipe;

        // Reserved request range; LDBTool may remap these through user configuration.
        private const int RequestedItemId = 6188;
        private const int RequestedModelId = 818;
        private const int RequestedRecipeId = 6188;
        private const int RequestedTechId = 1918;

        public static void Register()
        {
            if (registrationAttempted) return;
            try
            {
                LoadBankAppearance.Generate();
                RegisterLocalization();
                RegisterItemAndModel();
                RegisterRecipeAndTechnology();
                registrationAttempted = true;
                Log.Info("Load bank content registration requested (item " + RuntimeItemId + ", model " + RuntimeModelId + ").");
            }
            catch (Exception ex)
            {
                Log.Error("Failed to register load bank. Belt routing remains available. " + ex);
            }
        }

        private static void RegisterLocalization()
        {
            try
            {
                LocalizationModule.RegisterTranslation(ItemNameKey,
                    "Vertical Load Bank", "垂直负载电网模拟器", "");
                LocalizationModule.RegisterTranslation(ItemDescKey,
                    "A pure electrical load with no manufacturing output. Adjust demand per building from 0 W to the configured maximum. Animated power cells and cooling fins react to the connected grid.\n\nDefault range: 0 W–1 TW. Settings are saved per entity and can be copied with the vanilla building copy/paste keys.",
                    "没有任何产出的纯电力负载。可逐台在 0 W 至配置上限之间调整用电功率，动画能量条与散热结构会随供电状态运行。\n\n默认范围：0 W–1 TW。每台设置独立保存，并支持原版建筑复制/粘贴。", "");
                LocalizationModule.RegisterTranslation(RecipeDescKey,
                    "Fabricate the vertical load bank.", "制造垂直负载电网模拟器。", "");
                LocalizationModule.RegisterTranslation(TechNameKey,
                    "Controlled Electrical Load", "可控电力负载", "");
                LocalizationModule.RegisterTranslation(TechDescKey,
                    "Unlocks the Vertical Load Bank, a configurable pure consumer for testing grids and dissipating surplus power.",
                    "解锁垂直负载电网模拟器：可配置的纯耗电建筑，用于测试电网或消耗富余电力。", "");
            }
            catch (Exception ex) { Log.Warning("Localization registration warning: " + ex.Message); }
        }

        private static void RegisterItemAndModel()
        {
            // 2209 is the energy exchanger: a compact powered industrial block with no belt ports.
            // 2206 is an accumulator and 2205 is a solar panel; fall back only if IDs are remapped.
            ItemProto template = LDB.items.Select(2209) ?? LDB.items.Select(2206) ?? LDB.items.Select(2205) ?? LDB.items.Select(2201);
            if (template == null) throw new InvalidOperationException("No suitable vanilla power-equipment template found.");
            ModelProto templateModel = LDB.models.Select(template.ModelIndex) ?? throw new InvalidOperationException("Template model missing.");

            int itemId = FindFreeItemId(RequestedItemId);
            int modelId = FindFreeModelId(RequestedModelId);
            int templateCategory = template.BuildIndex / 100;
            if (templateCategory < 1 || templateCategory > 12) templateCategory = 1;
            int gridIndex = FindFreeGridIndex(template.ID);
            int buildIndex = FindFreeBuildIndex(templateCategory);
            reservedItemIds.Add(itemId);
            reservedModelIds.Add(modelId);

            registeredItem = ProtoRegistry.RegisterItem(itemId, ItemNameKey, ItemDescKey,
                "assets/tat-vertical-logistics/load-bank", gridIndex, 50, EItemType.Production,
                ProtoRegistry.GetDefaultIconDesc(new UnityEngine.Color(0.28f, 0.38f, 0.42f), new UnityEngine.Color(0.08f, 0.55f, 0.68f)));
            RuntimeItemId = registeredItem.ID;

            var descFields = template.DescFields != null
                ? (int[])template.DescFields.Clone()
                : new[] { 1 };
            registeredModel = ProtoRegistry.RegisterModel(modelId, registeredItem, templateModel.PrefabPath,
                null, descFields, buildIndex, 0, Array.Empty<int>());
            RuntimeModelId = registeredModel.ID;

            LDBTool.SetBuildBar(registeredItem.BuildIndex / 100, FindFreeBuildBarSlot(registeredItem.BuildIndex / 100), RuntimeItemId);
            ApplyIcons();
        }

        private static void RegisterRecipeAndTechnology()
        {
            int recipeId = FindFreeRecipeId(RequestedRecipeId);
            reservedRecipeIds.Add(recipeId);
            registeredRecipe = ProtoRegistry.RegisterRecipe(recipeId, ERecipeType.Assemble, 60,
                new[] { 1101, 1103, 1202 }, new[] { 10, 6, 4 }, new[] { RuntimeItemId }, new[] { 1 },
                RecipeDescKey, 0, registeredItem.GridIndex, ItemNameKey, "");
            RuntimeRecipeId = registeredRecipe.ID;
            // The load bank is a sandbox/testing utility: its recipe is directly available in the
            // replicator and is intentionally not attached to a new or conflicting technology.
            registeredRecipe.Handcraft = true;
            registeredRecipe.preTech = null;
            RuntimeTechId = 0;
            ApplyIcons();
        }

        public static void FinishLoading()
        {
            if (Ready || registeredItem == null || registeredModel == null) return;
            try
            {
                var desc = registeredModel.prefabDesc;
                if (desc == null && registeredItem != null) desc = registeredItem.prefabDesc;
                if (desc == null)
                {
                    Log.Debug("Load bank PrefabDesc not loaded yet; waiting for the next finalization callback.");
                    return;
                }
                LoadBankAppearance.ApplyToDesc(desc);
                if (registeredModel.prefabDesc != null && registeredItem.prefabDesc != null &&
                    !ReferenceEquals(registeredModel.prefabDesc, registeredItem.prefabDesc))
                {
                    LoadBankAppearance.ApplyToDesc(registeredItem.prefabDesc);
                }
                if (registeredItem.prefabDesc == null) registeredItem.prefabDesc = desc;
                registeredItem.ModelIndex = registeredModel.ID;
                registeredItem.IsEntity = true;
                registeredItem.CanBuild = true;
                registeredItem.BuildMode = 1;
                if (registeredItem.DescFields == null || registeredItem.DescFields.Length == 0)
                    registeredItem.DescFields = new[] { 1 };
                if (registeredRecipe != null)
                {
                    registeredRecipe.Results = new[] { registeredItem.ID };
                    registeredRecipe.ResultCounts = new[] { 1 };
                    registeredRecipe.IconPath = string.Empty;
                }
                ApplyIcons();
                Ready = true;
                Plugin.ContentReady = true;
                Plugin.Power.Configure(Plugin.Config.NormalizeDefault(), Plugin.Config.MaxPowerWatts.Value);
                Log.Info("Vertical Load Bank ready: item=" + RuntimeItemId + " model=" + RuntimeModelId +
                         " recipe=" + RuntimeRecipeId + " tech=" + RuntimeTechId +
                         " work=" + (desc != null ? desc.workEnergyPerTick : 0) + " J/tick.");
            }
            catch (Exception ex)
            {
                Log.Error("Load bank finalization failed; no incomplete content will be treated as ready. " + ex);
                Ready = false;
            }
        }

        private static void ApplyIcons()
        {
            try
            {
                if (registeredItem != null)
                {
                    registeredItem.IconPath = string.Empty;
                    AccessToolsFields.ItemIcon(registeredItem, LoadBankAppearance.Icon);
                }
                if (registeredRecipe != null)
                {
                    registeredRecipe.IconPath = string.Empty;
                    AccessToolsFields.RecipeIcon(registeredRecipe, LoadBankAppearance.RecipeIcon);
                }
                if (registeredModel != null) registeredModel.OverrideIconSprite(LoadBankAppearance.Icon);
            }
            catch (Exception ex) { Log.Warning("Icon injection warning: " + ex.Message); }
        }

        private static int FindFreeItemId(int preferred)
        {
            var used = CollectPendingIds<ItemProto>();
            used.UnionWith(reservedItemIds);
            for (int id = preferred; id < ItemProto.kMaxProtoId - 1; id++)
                if (LDB.items.Select(id) == null && !used.Contains(id)) return id;
            throw new InvalidOperationException("No free item ID.");
        }
        private static int FindFreeRecipeId(int preferred)
        {
            var used = CollectPendingIds<RecipeProto>();
            used.UnionWith(reservedRecipeIds);
            for (int id = preferred; id < 12000; id++)
                if (LDB.recipes.Select(id) == null && !used.Contains(id)) return id;
            throw new InvalidOperationException("No free recipe ID.");
        }
        private static int FindFreeModelId(int preferred)
        {
            var used = CollectPendingIds<ModelProto>();
            used.UnionWith(reservedModelIds);
            int limit = ModelProto.MAX_ARRAY_SIZE - 8;
            for (int id = preferred; id < limit; id++)
                if (LDB.models.Select(id) == null && !used.Contains(id)) return id;
            for (int id = 500; id < limit; id++)
                if (LDB.models.Select(id) == null && !used.Contains(id)) return id;
            throw new InvalidOperationException("No free model ID below ModelProto.MAX_ARRAY_SIZE.");
        }

        private static HashSet<int> CollectPendingIds<T>() where T : Proto
        {
            var ids = new HashSet<int>();
            try
            {
                var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
                var total = typeof(LDBTool).GetField("TotalDict", flags)?.GetValue(null) as System.Collections.IList;
                if (total == null) return ids;
                foreach (var group in total)
                {
                    if (!(group is System.Collections.IList list)) continue;
                    foreach (var obj in list) if (obj is T proto) ids.Add(proto.ID);
                }
            }
            catch (Exception ex) { Log.Debug("Pending proto ID scan skipped: " + ex.Message); }
            return ids;
        }

        private static int FindFreeGridIndex(int templateItemId)
        {
            var template = LDB.items.Select(templateItemId);
            int preferred = template?.GridIndex ?? 2808;
            var occupied = new HashSet<int>();
            foreach (var item in LDB.items.dataArray) if (item != null) occupied.Add(item.GridIndex);
            for (int delta = 0; delta < 80; delta++)
            {
                int candidate = preferred + (delta % 2 == 0 ? delta : -delta);
                if (candidate > 2000 && !occupied.Contains(candidate)) return candidate;
            }
            return preferred + 20;
        }

        private static int FindFreeBuildIndex(int category)
        {
            var occupied = new HashSet<int>();
            foreach (var item in LDB.items.dataArray) if (item != null) occupied.Add(item.BuildIndex);
            for (int slot = 1; slot <= 12; slot++)
            {
                int candidate = category * 100 + slot;
                if (!occupied.Contains(candidate)) return candidate;
            }
            return category * 100 + 12;
        }

        private static int FindFreeBuildBarSlot(int category)
        {
            var occupied = new HashSet<int>();
            foreach (var item in LDB.items.dataArray)
                if (item != null && item.BuildIndex / 100 == category) occupied.Add(item.BuildIndex % 100);
            for (int i = 1; i <= 12; i++) if (!occupied.Contains(i)) return i;
            return 10;
        }
    }

    internal static class AccessToolsFields
    {
        public static void ItemIcon(ItemProto proto, UnityEngine.Sprite sprite)
        {
            var f = HarmonyLib.AccessTools.Field(typeof(ItemProto), "_iconSprite");
            f?.SetValue(proto, sprite);
        }
        public static void RecipeIcon(RecipeProto proto, UnityEngine.Sprite sprite)
        {
            var f = HarmonyLib.AccessTools.Field(typeof(RecipeProto), "_iconSprite");
            f?.SetValue(proto, sprite);
        }
    }
}
