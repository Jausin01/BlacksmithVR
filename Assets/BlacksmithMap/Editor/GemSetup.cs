using BlacksmithMap.Collect;
using BlacksmithMap.Forge;
using BlacksmithMap.Orders;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Makes ruby and sapphire usable: set into a finished sword they raise its rarity or its pay.
    // Also adds requests that ask for a gem. Safe to run again.
    public static class GemSetup
    {
        const string ItemFolder = "Assets/BlacksmithMap/Data/Items";
        const string PatternFolder = "Assets/BlacksmithMap/Data/Patterns";

        [MenuItem("Blacksmith/Add Gem Setting")]
        static void Run()
        {
            Configure("Ruby", rarityBoost: 1, payBonus: 0f);
            Configure("Sapphire", rarityBoost: 0, payBonus: 0.4f);

            var orders = new System.Collections.Generic.List<Object>();
            Request(orders, "GemLongsword", "Noble Lady", "Iron", "Longsword", Rarity.Uncommon, 300);
            Request(orders, "GemRapier", "Duelist", "Silver", "Rapier", Rarity.Rare, 420);
            Request(orders, "GemKatana", "Collector", "Gold", "Katana", Rarity.Rare, 650);
            AssetDatabase.SaveAssets();

            var board = Object.FindAnyObjectByType<OrderBoard>();
            if (board) BladeSetup.AddAll(board, "pool", orders);
            else Debug.LogError("Gems: no OrderBoard in the scene, add the new requests to its pool by hand.");

            if (board) EditorSceneManager.MarkSceneDirty(board.gameObject.scene);
            Debug.Log("Gem setting added. Save the scene.");
        }

        static void Configure(string name, int rarityBoost, float payBonus)
        {
            var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>($"{ItemFolder}/{name}.asset");
            if (!item) { Debug.LogError($"Gems: {name} item not found in {ItemFolder}."); return; }

            item.isGem = true;
            item.rarityBoost = rarityBoost;
            item.payBonus = payBonus;
            EditorUtility.SetDirty(item);
        }

        static void Request(System.Collections.Generic.List<Object> list, string name, string customer, string metal,
            string pattern, Rarity rarity, int pay)
        {
            var shape = AssetDatabase.LoadAssetAtPath<ForgePattern>($"{PatternFolder}/{pattern}.asset");
            if (!shape) { Debug.LogWarning($"Gems: pattern {pattern} missing, skipped {name}."); return; }

            var order = BladeSetup.Order(name, customer, metal, shape, rarity, pay);
            if (!order) return;

            var so = new SerializedObject(order);
            so.FindProperty("wantsGem").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            list.Add(order);
        }
    }
}
