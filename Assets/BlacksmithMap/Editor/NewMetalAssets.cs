using System.Linq;
using BlacksmithMap.Collect;
using BlacksmithMap.Forge;
using BlacksmithMap.Impact;
using BlacksmithMap.Progress;
using UnityEditor;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Everything one new metal needs as assets: the metal, its bar, its ore and the three tool levels.
    public static class NewMetalAssets
    {
        public class Spec
        {
            public string name;                 // Cobalt
            public string colour;               // the pack colour: Blue
            public string chunk;                // the gem prefab used as a piece of ore
            public float idealFrom, idealTo, damagedAbove, margin, beat, smelt;
            public int toolLevel;
            public int axePrice, hammerPrice, pickaxePrice;
            public float axePower, hammerPower;
        }

        const string Root = "Assets/BlacksmithMap";
        const string PackMeshes = "Assets/PurePoly/Mining_Pack/Meshes";
        const string PackPrefabs = "Assets/PurePoly/Mining_Pack/Prefabs";

        public static MetalDefinition Metal(Spec spec)
        {
            string path = $"{Root}/Data/Metals/{spec.name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<MetalDefinition>(path);
            if (existing) { Repair(spec, existing); return existing; }

            var metal = ScriptableObject.CreateInstance<MetalDefinition>();
            metal.idealFrom = spec.idealFrom;
            metal.idealTo = spec.idealTo;
            metal.damagedAbove = spec.damagedAbove;
            metal.workableMargin = spec.margin;
            metal.beat = spec.beat;
            metal.smeltSeconds = spec.smelt;
            metal.barPrefab = Bar(spec);
            AssetDatabase.CreateAsset(metal, path);
            Repair(spec, metal);
            return metal;
        }

        // The bar was copied from gold, so it still names the gold metal and the gold colour.
        // Point it at its own metal and at the colour of its own mesh (the uv of the palette).
        static void Repair(Spec spec, MetalDefinition metal)
        {
            string path = $"{Root}/Prefabs/Bars/{spec.name}Bar.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            var work = root.GetComponent<Workpiece>();
            var filter = root.GetComponentInChildren<MeshFilter>(true);
            if (work && filter && filter.sharedMesh && filter.sharedMesh.uv.Length > 0)
            {
                var uv = filter.sharedMesh.uv;
                var sum = Vector2.zero;
                foreach (var point in uv) sum += point;
                work.colourPoint = sum / uv.Length;
                work.metal = metal;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            else Debug.LogError($"Metals: could not set the colour of {spec.name}Bar.");
            PrefabUtility.UnloadPrefabContents(root);
        }

        // A copy of the gold bar with the mesh of the new colour: the palette colour comes with the mesh.
        static Ingot Bar(Spec spec)
        {
            string path = $"{Root}/Prefabs/Bars/{spec.name}Bar.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing) return existing.GetComponent<Ingot>();

            var mesh = AssetDatabase.LoadAllAssetsAtPath($"{PackMeshes}/PP_Bar_{spec.colour}_01.fbx").OfType<Mesh>().FirstOrDefault();
            if (!mesh) Debug.LogError($"Metals: no bar mesh for {spec.colour} in the pack.");

            var root = PrefabUtility.LoadPrefabContents($"{Root}/Prefabs/Bars/GoldBar.prefab");
            if (mesh)
            {
                foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true)) filter.sharedMesh = mesh;
                foreach (var shape in root.GetComponentsInChildren<MeshCollider>(true)) shape.sharedMesh = mesh;
            }
            root.name = $"{spec.name}Bar";
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            return saved.GetComponent<Ingot>();
        }

        // The ore item, and the piece that lies in the world: a copy of the gold ore with a new model.
        public static ItemDefinition Ore(Spec spec, MetalDefinition metal)
        {
            string itemPath = $"{Root}/Data/Items/{spec.name}Ore.asset";
            var existing = AssetDatabase.LoadAssetAtPath<ItemDefinition>(itemPath);
            if (existing) return existing;

            var item = ScriptableObject.CreateInstance<ItemDefinition>();
            item.displayName = $"{spec.name} ore";
            item.melts = metal;
            AssetDatabase.CreateAsset(item, itemPath);

            var chunk = AssetDatabase.LoadAssetAtPath<GameObject>($"{PackPrefabs}/Ores and Crystals/{spec.chunk}.prefab");
            if (!chunk) { Debug.LogError($"Metals: {spec.chunk} not found in the pack."); return item; }

            var root = PrefabUtility.LoadPrefabContents($"{Root}/Prefabs/Items/GoldOre.prefab");
            var old = root.transform.Find(ItemCatalog.ViewName);
            var view = (GameObject)PrefabUtility.InstantiatePrefab(chunk, root.transform);
            view.name = ItemCatalog.ViewName;
            view.transform.SetSiblingIndex(old.GetSiblingIndex());
            view.transform.SetLocalPositionAndRotation(old.localPosition, old.localRotation);
            view.transform.localScale = old.localScale;
            foreach (var collider in view.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
            Object.DestroyImmediate(old.gameObject);

            root.GetComponent<Pickup>().item = item;
            root.name = $"{spec.name}Ore";
            var saved = PrefabUtility.SaveAsPrefabAsset(root, $"{Root}/Prefabs/Items/{spec.name}Ore.prefab");
            PrefabUtility.UnloadPrefabContents(root);

            item.prefab = saved.GetComponent<Pickup>();
            EditorUtility.SetDirty(item);
            return item;
        }

        // The axe, hammer and pickaxe of the new level, in the colour of the metal.
        public static ToolTier[] Tiers(Spec spec)
        {
            return new[]
            {
                Tier(spec, ToolKind.Axe, "PP_Axe_New_01", spec.axePrice, spec.axePower),
                Tier(spec, ToolKind.Hammer, "PP_Hammer_New_01", spec.hammerPrice, spec.hammerPower),
                Tier(spec, ToolKind.Pickaxe, "PP_Pickaxe_New_06", spec.pickaxePrice, 1f)
            };
        }

        static ToolTier Tier(Spec spec, ToolKind kind, string model, int price, float power)
        {
            string path = $"{Root}/Data/Tiers/{spec.name}{kind}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<ToolTier>(path);
            if (existing) return existing;

            var tier = ScriptableObject.CreateInstance<ToolTier>();
            tier.kind = kind;
            tier.level = spec.toolLevel;
            tier.price = price;
            tier.power = power;
            tier.model = AssetDatabase.LoadAssetAtPath<GameObject>($"{PackPrefabs}/Tools/{model}_{spec.colour}.prefab");
            if (!tier.model) Debug.LogError($"Metals: {model}_{spec.colour} not found in the pack.");

            var so = new SerializedObject(tier);
            so.FindProperty("title").stringValue = $"{spec.name} {kind.ToString().ToLower()}";
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(tier, path);
            return tier;
        }
    }
}
