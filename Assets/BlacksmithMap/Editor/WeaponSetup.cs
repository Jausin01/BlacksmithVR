using System.Collections.Generic;
using BlacksmithMap.Crafting;
using BlacksmithMap.Forge;
using BlacksmithMap.Orders;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Adds the hafted weapons: war axe, mace, spear, halberd and war hammer. Their heads are forged on the
    // anvil like blades; the handle is a wooden shaft carved on the stump. Safe to run again.
    public static class WeaponSetup
    {
        const string Root = "Assets/BlacksmithMap";

        [MenuItem("Blacksmith/Add Hafted Weapons")]
        static void Run()
        {
            var heads = new Dictionary<string, ForgePattern>
            {
                ["War Axe"] = Head("War Axe", "axe", 12, BladeSetup.Blade(
                    (0.113f, 0.040f, 0.040f, 0f), (0.15f, 0.060f, 0.030f, 0.01f), (0.19f, 0.180f, 0.012f, 0.06f),
                    (0.23f, 0.150f, 0.010f, 0.05f), (0.26f, 0.030f, 0.020f, 0f))),
                ["Mace"] = Head("Mace", "mace", 10, BladeSetup.Blade(
                    (0.113f, 0.040f, 0.040f, 0f), (0.16f, 0.080f, 0.080f, 0f), (0.22f, 0.090f, 0.090f, 0f),
                    (0.27f, 0.080f, 0.080f, 0f), (0.31f, 0.030f, 0.030f, 0f), (0.33f, 0.006f, 0.006f, 0f))),
                ["Spear"] = Head("Spear", "spear", 9, BladeSetup.Blade(
                    (0.113f, 0.022f, 0.020f, 0f), (0.16f, 0.036f, 0.016f, 0f), (0.28f, 0.040f, 0.012f, 0f),
                    (0.36f, 0.006f, 0.006f, 0f))),
                ["Halberd"] = Head("Halberd", "halberd", 16, BladeSetup.Blade(
                    (0.113f, 0.030f, 0.030f, 0f), (0.17f, 0.040f, 0.020f, 0f), (0.21f, 0.200f, 0.012f, 0.07f),
                    (0.27f, 0.170f, 0.010f, 0.06f), (0.31f, 0.044f, 0.016f, 0f), (0.42f, 0.030f, 0.014f, 0f),
                    (0.50f, 0.006f, 0.006f, 0f))),
                ["War Hammer"] = Head("War Hammer", "hammer", 11, BladeSetup.Blade(
                    (0.113f, 0.040f, 0.040f, 0f), (0.16f, 0.080f, 0.080f, 0f), (0.21f, 0.080f, 0.080f, 0f),
                    (0.23f, 0.025f, 0.025f, 0f), (0.33f, 0.006f, 0.006f, 0f)))
            };

            var orders = new List<OrderDefinition>
            {
                BladeSetup.Order("GuardAxe", "City Guard", "Iron", heads["War Axe"], Rarity.Common, 90),
                BladeSetup.Order("ChurchMace", "Battle Cleric", "Silver", heads["Mace"], Rarity.Uncommon, 170),
                BladeSetup.Order("HunterSpear", "Boar Hunter", "Copper", heads["Spear"], Rarity.Common, 60),
                BladeSetup.Order("CaptainHalberd", "Gate Captain", "Gold", heads["Halberd"], Rarity.Rare, 380),
                BladeSetup.Order("SmithHammer", "Siege Mason", "Iron", heads["War Hammer"], Rarity.Uncommon, 110),
                BladeSetup.Order("CobaltHalberd", "Royal Guard", "Cobalt", heads["Halberd"], Rarity.Uncommon, 480),
                BladeSetup.Order("JadeSpear", "Temple Warden", "Jade", heads["Spear"], Rarity.Rare, 650)
            };
            AssetDatabase.SaveAssets();

            var shafts = new List<Object>
            {
                Shaft("Short haft", "ShortHaft", 0.7f, 0.034f),
                Shaft("Long shaft", "LongShaft", 1.5f, 0.032f)
            };

            Wire(heads.Values, shafts, orders);
        }

        // A forge pattern for a weapon head, marked so the sword assembly asks for a shaft.
        static ForgePattern Head(string name, string weapon, int hits, PatternSection[] sections)
        {
            var pattern = BladeSetup.Pattern(name, hits, sections);
            var so = new SerializedObject(pattern);
            so.FindProperty("hafted").boolValue = true;
            so.FindProperty("weapon").stringValue = weapon;
            so.ApplyModifiedPropertiesWithoutUndo();
            return pattern;
        }

        // A copy of a grip with the body replaced by a long round wooden shaft. Its origin is the top end,
        // where the head sits, and it runs backwards from there.
        static SwordPart Shaft(string style, string file, float length, float thickness)
        {
            string path = $"{Root}/Prefabs/Parts/Shaft_{file}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing) return existing.GetComponent<SwordPart>();

            var wood = AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Materials/PartOak.mat")
                       ?? AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Materials/PartWood.mat");
            var root = PrefabUtility.LoadPrefabContents($"{Root}/Prefabs/Parts/Grip_Leather.prefab");
            for (int i = root.transform.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(root.transform.GetChild(i).gameObject);

            var body = new GameObject("Shaft");
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0f, -length * 0.5f);
            body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);   // the cylinder runs along z
            body.transform.localScale = new Vector3(thickness, length * 0.5f, thickness);
            body.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
            body.AddComponent<MeshRenderer>().sharedMaterial = wood;

            var box = root.GetComponent<BoxCollider>();
            box.center = new Vector3(0f, 0f, -length * 0.5f);
            box.size = new Vector3(thickness, thickness, length);

            var part = root.GetComponent<SwordPart>();
            part.kind = PartKind.Shaft;
            part.style = style;
            root.name = $"Shaft_{file}";
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            return saved.GetComponent<SwordPart>();
        }

        // Puts the heads on the anvil, the shafts on the stump and the requests on the board.
        static void Wire(IEnumerable<ForgePattern> heads, List<Object> shafts, List<OrderDefinition> orders)
        {
            var anvil = Object.FindAnyObjectByType<AnvilForging>();
            if (anvil) BladeSetup.AddAll(anvil, "patterns", heads);
            else Debug.LogError("Weapons: no AnvilForging in the scene, add the new heads to its patterns by hand.");

            var stump = Object.FindAnyObjectByType<GripCarving>();
            if (stump) BladeSetup.AddAll(stump, "grips", shafts);
            else Debug.LogError("Weapons: no GripCarving in the scene, add the shafts to its Grips by hand.");

            var board = Object.FindAnyObjectByType<OrderBoard>();
            if (board) BladeSetup.AddAll(board, "pool", orders);
            else Debug.LogError("Weapons: no OrderBoard in the scene, add the new requests to its pool by hand.");

            if (anvil) EditorSceneManager.MarkSceneDirty(anvil.gameObject.scene);
            Debug.Log("Weapons: 5 heads, 2 shafts and 7 requests added. Save the scene.");
        }
    }
}
