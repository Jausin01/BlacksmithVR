using System.IO;
using BlacksmithMap.Collect;
using BlacksmithMap.Impact;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Inventory on the player, models of the materials, and trees and ore rocks that drop them.
    public static class CollectionSetup
    {
        const string RootName = "Collection";
        const string Prefabs = "Assets/PurePoly/Mining_Pack/Prefabs";
        const string Materials = "Assets/BlacksmithMap/Materials";
        const string StoreSound = "Assets/BlacksmithMap/Audio/wood_1.wav";
        const float ChunkSize = 0.12f;

        // Same order as the ores in ItemKind.
        static readonly string[] Gemstones =
        {
            "PP_Gemstone_01_Iron", "PP_Gemstone_01_Copper", "PP_Gemstone_01_Silver",
            "PP_Gemstone_01_Gold", "PP_Gemstone_01_Red", "PP_Gemstone_01_Blue"
        };

        public static void Apply(GameObject player)
        {
            var old = GameObject.Find(RootName);
            if (old) Object.DestroyImmediate(old);

            var catalog = new GameObject(RootName).AddComponent<ItemCatalog>();
            catalog.inventory = player.AddComponent<Inventory>();
            catalog.templates = Templates(catalog.transform);

            var panel = player.AddComponent<InventoryPanel>();
            panel.catalog = catalog;
            panel.slotMaterial = Unlit("Panel", new Color(0.12f, 0.08f, 0.05f));

            var stump = Stump(catalog.transform);
            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (var node in root.GetComponentsInChildren<OreNode>(true))
                    SetUpRock(node, catalog);

                foreach (var child in root.GetComponentsInChildren<Transform>(true))
                    if (IsTree(child, out var wood))
                        SetUpTree(child.gameObject, wood, catalog, stump);
            }
        }

        static bool IsTree(Transform target, out ItemKind wood)
        {
            string name = target.name;
            wood = name.StartsWith("PP_Fir_Tree") ? ItemKind.PineWood
                : name.StartsWith("PP_Fantasy_Birch") ? ItemKind.BirchWood
                : ItemKind.OakWood;
            bool tree = name.StartsWith("PP_Fir_Tree") || name.StartsWith("PP_Fantasy_Birch") ||
                        name.StartsWith("PP_Tree_0");
            // The prefab instance itself, not a mesh inside it with the same name.
            return tree && !(target.parent && target.parent.name == name) &&
                   target.GetComponentInChildren<Collider>(true);
        }

        static void SetUpTree(GameObject tree, ItemKind wood, ItemCatalog catalog, GameObject stump)
        {
            if (!tree.TryGetComponent<StrikeTarget>(out var target)) target = tree.AddComponent<StrikeTarget>();
            target.surface = StrikeSurface.Wood;
            if (!tree.TryGetComponent<ChoppableTree>(out var chop)) chop = tree.AddComponent<ChoppableTree>();
            chop.wood = wood;
            chop.catalog = catalog;
            chop.stump = stump;
            PrefabUtility.RecordPrefabInstancePropertyModifications(target);
            PrefabUtility.RecordPrefabInstancePropertyModifications(chop);
        }

        static void SetUpRock(OreNode node, ItemCatalog catalog)
        {
            if (!node.TryGetComponent<MineDrops>(out var drops)) drops = node.gameObject.AddComponent<MineDrops>();
            drops.catalog = catalog;

            // PP_Rock_Veins_01_Iron becomes PP_Rock_Veins_01_Mined.
            string name = node.name;
            var mined = Prefab(name.Substring(0, name.LastIndexOf('_') + 1) + "Mined");
            var filter = mined ? mined.GetComponentInChildren<MeshFilter>(true) : null;
            if (filter) drops.minedMesh = filter.sharedMesh;
            else Debug.LogWarning($"Player: no mined model for {name}.");
            PrefabUtility.RecordPrefabInstancePropertyModifications(drops);
        }

        static Pickup[] Templates(Transform root)
        {
            var glow = AssetDatabase.LoadAssetAtPath<Material>($"{Materials}/Steam.mat");   // soft dot
            var sound = AssetDatabase.LoadAssetAtPath<AudioClip>(StoreSound);
            var templates = new Pickup[System.Enum.GetValues(typeof(ItemKind)).Length];

            for (int i = 0; i < templates.Length; i++)
            {
                var kind = (ItemKind)i;
                var view = new GameObject(ItemCatalog.ViewName).transform;
                if (i < Gemstones.Length) Chunk(view, Gemstones[i]);
                else Log(view, kind);

                templates[i] = Template(root, kind, view);
                if (i >= Gemstones.Length)
                    templates[i].gameObject.AddComponent<StrikeTarget>().surface = StrikeSurface.Wood;
                templates[i].glowMaterial = glow;
                templates[i].storeSound = sound;
            }
            return templates;
        }

        static void Chunk(Transform view, string prefabName)
        {
            var prefab = Prefab(prefabName);
            if (!prefab)
            {
                Debug.LogWarning($"Player: prefab not found: {prefabName}");
                return;
            }

            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, view);
            model.transform.localPosition = Vector3.zero;
            foreach (var collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled = false;

            var bounds = BoundsOf(view);
            float scale = ChunkSize / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z, 0.001f);
            model.transform.localScale *= scale;
            model.transform.localPosition -= bounds.center * scale;
        }

        // A short log: bark around it and lighter wood on the two ends.
        static void Log(Transform view, ItemKind kind)
        {
            var bark = kind == ItemKind.BirchWood ? Lit("BarkBirch", new Color(0.75f, 0.73f, 0.66f))
                : kind == ItemKind.PineWood ? Lit("BarkPine", new Color(0.22f, 0.1f, 0.06f))
                : Lit("BarkOak", new Color(0.3f, 0.19f, 0.09f));
            var inside = Lit("CutWood", new Color(0.72f, 0.52f, 0.28f));

            Cylinder(view, Vector3.zero, new Vector3(0.09f, 0.18f, 0.09f), bark);
            Cylinder(view, new Vector3(0f, 0f, 0.181f), new Vector3(0.072f, 0.002f, 0.072f), inside);
            Cylinder(view, new Vector3(0f, 0f, -0.181f), new Vector3(0.072f, 0.002f, 0.072f), inside);
        }

        static void Cylinder(Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
        }

        static Pickup Template(Transform root, ItemKind kind, Transform view)
        {
            var item = new GameObject(kind.ToString());
            var bounds = BoundsOf(view);
            item.transform.SetParent(root, false);
            view.SetParent(item.transform, false);

            var box = item.AddComponent<BoxCollider>();
            box.center = bounds.center;
            box.size = bounds.size;
            var body = item.AddComponent<Rigidbody>();
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            var pickup = item.AddComponent<Pickup>();
            pickup.kind = kind;
            item.SetActive(false);
            return pickup;
        }

        // Of a model that sits at the origin.
        static Bounds BoundsOf(Transform root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(Vector3.zero, Vector3.one * ChunkSize);

            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        static GameObject Stump(Transform root)
        {
            var prefab = Prefab("PP_Tree_Trunk_01");
            if (!prefab) return null;

            var stump = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
            stump.name = "StumpModel";
            stump.transform.localScale = new Vector3(1f, 0.6f, 1f);
            MapColliders.Apply(stump, MapColliders.Solid);
            stump.SetActive(false);
            return stump;
        }

        static GameObject Prefab(string name)
        {
            foreach (var guid in AssetDatabase.FindAssets($"{name} t:Prefab", new[] { Prefabs }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == name)
                    return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            return null;
        }

        static Material Lit(string name, Color colour) => Load(name, colour, "Universal Render Pipeline/Lit");

        static Material Unlit(string name, Color colour) => Load(name, colour, "Universal Render Pipeline/Unlit");

        static Material Load(string name, Color colour, string shader)
        {
            string path = $"{Materials}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;

            material = new Material(Shader.Find(shader)) { color = colour };
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.15f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
