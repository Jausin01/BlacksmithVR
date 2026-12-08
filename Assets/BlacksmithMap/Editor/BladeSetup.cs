using System.Collections.Generic;
using BlacksmithMap.Forge;
using BlacksmithMap.Orders;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Adds the new blades (dagger, rapier, longsword, katana, scimitar, gladius) and the requests for them.
    // The patterns go to the anvil list and the requests to the order board. Safe to run again: what exists is kept.
    public static class BladeSetup
    {
        const string PatternFolder = "Assets/BlacksmithMap/Data/Patterns";
        const string OrderFolder = "Assets/BlacksmithMap/Data/Orders";
        const string MetalFolder = "Assets/BlacksmithMap/Data/Metals";

        // Every blade starts with the same tang, so any guard and grip fit.
        internal static PatternSection[] Blade(params (float at, float width, float thickness, float offset)[] body)
        {
            var sections = new List<PatternSection>
            {
                new PatternSection(0f, 0.018f, 0.012f),
                new PatternSection(0.107f, 0.018f, 0.012f)
            };
            foreach (var s in body) sections.Add(new PatternSection(s.at, s.width, s.thickness, s.offset));
            return sections.ToArray();
        }

        [MenuItem("Blacksmith/Add New Blades")]
        static void Run()
        {
            var patterns = new Dictionary<string, ForgePattern>
            {
                ["Dagger"] = Pattern("Dagger", 8, Blade((0.113f, 0.040f, 0.016f, 0f), (0.20f, 0.038f, 0.014f, 0f), (0.29f, 0.006f, 0.006f, 0f))),
                ["Rapier"] = Pattern("Rapier", 14, Blade((0.113f, 0.022f, 0.016f, 0f), (0.30f, 0.021f, 0.015f, 0f), (0.58f, 0.019f, 0.013f, 0f), (0.80f, 0.004f, 0.005f, 0f))),
                ["Longsword"] = Pattern("Longsword", 16, Blade((0.113f, 0.050f, 0.020f, 0f), (0.40f, 0.048f, 0.018f, 0f), (0.66f, 0.040f, 0.015f, 0f), (0.80f, 0.006f, 0.006f, 0f))),
                ["Katana"] = Pattern("Katana", 15, Blade((0.113f, 0.034f, 0.016f, 0f), (0.32f, 0.034f, 0.015f, 0.008f), (0.52f, 0.032f, 0.014f, 0.026f), (0.66f, 0.030f, 0.012f, 0.048f), (0.71f, 0.005f, 0.006f, 0.062f))),
                ["Scimitar"] = Pattern("Scimitar", 13, Blade((0.113f, 0.050f, 0.020f, 0f), (0.28f, 0.060f, 0.019f, 0.012f), (0.44f, 0.078f, 0.017f, 0.034f), (0.56f, 0.062f, 0.014f, 0.058f), (0.61f, 0.008f, 0.007f, 0.072f))),
                ["Gladius"] = Pattern("Gladius", 11, Blade((0.113f, 0.050f, 0.020f, 0f), (0.20f, 0.056f, 0.020f, 0f), (0.40f, 0.050f, 0.017f, 0f), (0.48f, 0.008f, 0.007f, 0f)))
            };

            var orders = new List<OrderDefinition>
            {
                Order("ThiefDagger", "Street Thief", "Iron", patterns["Dagger"], Rarity.Common, 30),
                Order("RogueDagger", "Rogue", "Silver", patterns["Dagger"], Rarity.Uncommon, 110),
                Order("DandyRapier", "Dandy", "Iron", patterns["Rapier"], Rarity.Common, 70),
                Order("FencerRapier", "Fencing Master", "Silver", patterns["Rapier"], Rarity.Rare, 220),
                Order("ErrantLongsword", "Knight Errant", "Iron", patterns["Longsword"], Rarity.Uncommon, 100),
                Order("WarlordLongsword", "Warlord", "Gold", patterns["Longsword"], Rarity.Rare, 400),
                Order("RoninKatana", "Wandering Ronin", "Silver", patterns["Katana"], Rarity.Uncommon, 190),
                Order("ShogunKatana", "Shogun", "Gold", patterns["Katana"], Rarity.Epic, 600),
                Order("TraderScimitar", "Desert Trader", "Copper", patterns["Scimitar"], Rarity.Common, 65),
                Order("CorsairScimitar", "Corsair", "Iron", patterns["Scimitar"], Rarity.Uncommon, 95),
                Order("GladiatorGladius", "Gladiator", "Iron", patterns["Gladius"], Rarity.Common, 50),
                Order("LegionGladius", "Legion Officer", "Copper", patterns["Gladius"], Rarity.Uncommon, 100)
            };
            AssetDatabase.SaveAssets();

            var anvil = Object.FindAnyObjectByType<AnvilForging>();
            if (anvil) AddAll(anvil, "patterns", patterns.Values);
            else Debug.LogError("Blades: no AnvilForging in the scene, add the new patterns to its list by hand.");

            var board = Object.FindAnyObjectByType<OrderBoard>();
            if (board) AddAll(board, "pool", orders);
            else Debug.LogError("Blades: no OrderBoard in the scene, add the new requests to its pool by hand.");

            if (anvil) EditorSceneManager.MarkSceneDirty(anvil.gameObject.scene);
            Debug.Log("Blades: 6 new blades and 12 new requests added. Save the scene.");
        }

        internal static ForgePattern Pattern(string name, int hits, PatternSection[] sections)
        {
            string path = $"{PatternFolder}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<ForgePattern>(path);
            if (existing) return existing;

            var pattern = ScriptableObject.CreateInstance<ForgePattern>();
            pattern.hits = hits;
            pattern.sections = sections;
            AssetDatabase.CreateAsset(pattern, path);
            return pattern;
        }

        internal static OrderDefinition Order(string name, string customer, string metal, ForgePattern pattern, Rarity rarity, int pay)
        {
            string path = $"{OrderFolder}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<OrderDefinition>(path);
            if (existing) return existing;

            var order = ScriptableObject.CreateInstance<OrderDefinition>();
            order.customer = customer;
            order.metal = AssetDatabase.LoadAssetAtPath<MetalDefinition>($"{MetalFolder}/{metal}.asset");
            order.pattern = pattern;
            order.minRarity = rarity;
            order.payment = pay;
            AssetDatabase.CreateAsset(order, path);
            return order;
        }

        // Appends the assets to an array field that does not have them yet.
        internal static void AddAll(Object owner, string field, IEnumerable<Object> assets)
        {
            var so = new SerializedObject(owner);
            var list = so.FindProperty(field);
            foreach (var asset in assets)
            {
                bool has = false;
                for (int i = 0; i < list.arraySize && !has; i++)
                    has = list.GetArrayElementAtIndex(i).objectReferenceValue == asset;
                if (has) continue;

                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = asset;
            }
            so.ApplyModifiedProperties();
        }
    }
}
