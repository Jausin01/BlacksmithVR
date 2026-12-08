using BlacksmithMap.Collect;
using BlacksmithMap.Forge;
using BlacksmithMap.Orders;
using BlacksmithMap.Progress;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Adds Cobalt (blue, level 4) and Jade (green, level 5): the metals, bars, ores, tool levels, requests
    // and the ore rocks in the mine. Safe to run again: what exists is kept and rocks are only added once.
    public static class CobaltJadeSetup
    {
        static readonly NewMetalAssets.Spec Cobalt = new NewMetalAssets.Spec
        {
            name = "Cobalt", colour = "Blue", chunk = "PP_Gemstone_03_Blue",
            idealFrom = 980f, idealTo = 1100f, damagedAbove = 1250f, margin = 150f, beat = 0.6f, smelt = 26f,
            toolLevel = 4, axePrice = 400, hammerPrice = 450, pickaxePrice = 500, axePower = 3.5f, hammerPower = 2.1f
        };

        static readonly NewMetalAssets.Spec Jade = new NewMetalAssets.Spec
        {
            name = "Jade", colour = "Green", chunk = "PP_Gemstone_01_Green",
            idealFrom = 620f, idealTo = 740f, damagedAbove = 860f, margin = 120f, beat = 0.55f, smelt = 30f,
            toolLevel = 5, axePrice = 650, hammerPrice = 700, pickaxePrice = 800, axePower = 5f, hammerPower = 2.6f
        };

        [MenuItem("Blacksmith/Add Cobalt And Jade")]
        static void Run()
        {
            var cobalt = NewMetalAssets.Metal(Cobalt);
            var jade = NewMetalAssets.Metal(Jade);
            var cobaltOre = NewMetalAssets.Ore(Cobalt, cobalt);
            var jadeOre = NewMetalAssets.Ore(Jade, jade);
            var tiers = new System.Collections.Generic.List<Object>();
            tiers.AddRange(NewMetalAssets.Tiers(Cobalt));
            tiers.AddRange(NewMetalAssets.Tiers(Jade));

            var orders = Requests(cobalt, jade);
            AssetDatabase.SaveAssets();

            Wire(tiers, new Object[] { cobaltOre, jadeOre }, orders);
            PlaceRocks(cobaltOre, jadeOre);

            var scene = Object.FindAnyObjectByType<ToolProgress>();
            if (scene) EditorSceneManager.MarkSceneDirty(scene.gameObject.scene);
            Debug.Log("Cobalt and Jade added. Save the scene.");
        }

        static System.Collections.Generic.List<Object> Requests(MetalDefinition cobalt, MetalDefinition jade)
        {
            var list = new System.Collections.Generic.List<Object>();
            void Add(string name, string customer, MetalDefinition metal, string pattern, Rarity rarity, int pay)
            {
                var shape = AssetDatabase.LoadAssetAtPath<ForgePattern>($"Assets/BlacksmithMap/Data/Patterns/{pattern}.asset");
                if (!shape) { Debug.LogWarning($"Cobalt/Jade: pattern {pattern} missing, run Add New Blades first. Skipped {name}."); return; }
                var order = BladeSetup.Order(name, customer, metal.name, shape, rarity, pay);
                if (order) list.Add(order);
            }

            Add("CobaltLongsword", "Royal Knight", cobalt, "Longsword", Rarity.Uncommon, 380);
            Add("CobaltRapier", "Court Fencer", cobalt, "Rapier", Rarity.Rare, 520);
            Add("JadeKatana", "Temple Master", jade, "Katana", Rarity.Rare, 750);
            Add("JadeDagger", "Assassin", jade, "Dagger", Rarity.Epic, 600);
            Add("JadeGladius", "Emperor's Guard", jade, "Gladius", Rarity.Rare, 650);
            return list;
        }

        // Puts the new tool levels, ores and requests where the game looks for them.
        static void Wire(System.Collections.Generic.List<Object> tiers, Object[] ores, System.Collections.Generic.List<Object> orders)
        {
            var progress = Object.FindAnyObjectByType<ToolProgress>();
            if (progress) BladeSetup.AddAll(progress, "tiers", tiers);
            else Debug.LogError("Cobalt/Jade: no ToolProgress in the scene, add the new tool levels by hand.");

            var inventory = Object.FindAnyObjectByType<Inventory>();
            if (inventory) BladeSetup.AddAll(inventory, "items", ores);
            else Debug.LogError("Cobalt/Jade: no Inventory in the scene, add the new ores to its Items by hand.");

            var board = Object.FindAnyObjectByType<OrderBoard>();
            if (board) BladeSetup.AddAll(board, "pool", orders);
        }

        // Three rocks of each, far from the start. Jade takes the farthest ones.
        static void PlaceRocks(ItemDefinition cobaltOre, ItemDefinition jadeOre)
        {
            foreach (var node in Object.FindObjectsByType<OreNode>(FindObjectsInactive.Include))
            {
                if (node.Type != OreType.Cobalt && node.Type != OreType.Jade) continue;
                Debug.Log("Cobalt/Jade: the rocks are already in the scene, none added.");
                return;
            }

            var rig = Object.FindAnyObjectByType<XROrigin>();
            var bases = OreNodePlacer.FarthestVeins(rig ? rig.transform.position : Vector3.zero);
            int used = 0, placed = 0;
            for (int i = 0; i < 6 && used < bases.Count; i++, used++)
            {
                bool isJade = i < 3;
                bool ok = OreNodePlacer.Place(bases[used], isJade ? OreType.Jade : OreType.Cobalt,
                    isJade ? 5 : 4, isJade ? 8 : 6, isJade ? jadeOre : cobaltOre, isJade ? "Green" : "Blue", isJade ? i + 1 : i - 2);
                if (ok) placed++;
                else Debug.LogWarning($"Cobalt/Jade: no free spot near {bases[used].name}, move a rock there by hand.");
            }
            Debug.Log($"Cobalt/Jade: {placed} ore rocks placed.");
        }
    }
}
