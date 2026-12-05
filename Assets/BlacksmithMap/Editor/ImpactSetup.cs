using System.Collections.Generic;
using System.IO;
using BlacksmithMap.Impact;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Adds impact effects to the player, marks what can be struck in the open scene and
    // places a test rock beside the anvil.
    public static class ImpactSetup
    {
        const string AudioFolder = "Assets/BlacksmithMap/Audio";
        const string SparkMaterialPath = "Assets/BlacksmithMap/Materials/Sparks.mat";
        const string Prefabs = "Assets/PurePoly/Mining_Pack/Prefabs";
        const string TestRoot = "StrikeTests";

        public static void Apply(GameObject player)
        {
            var effects = player.AddComponent<ImpactEffects>();
            effects.metal = Clips("metal");
            effects.stone = Clips("stone");
            effects.wood = Clips("wood");
            effects.sparkMaterial = SparkMaterial();

            var old = GameObject.Find(TestRoot);
            if (old) Object.DestroyImmediate(old);

            Transform anvil = null;
            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (var child in root.GetComponentsInChildren<Transform>(true))
                    if (child.name.StartsWith("PP_Anvil") && child.GetComponentInChildren<Collider>())
                    {
                        Mark(child.gameObject, StrikeSurface.Metal);
                        anvil = child;
                    }

                foreach (var ore in root.GetComponentsInChildren<OreNode>(true))
                    MarkOre(ore.gameObject);
            }

            if (anvil) PlaceTests(anvil.position);
            else Debug.LogWarning("Player: no anvil in the scene, open BlacksmithMap before running the menu.");
        }

        static void Mark(GameObject target, StrikeSurface surface)
        {
            if (!target.TryGetComponent<StrikeTarget>(out var strike))
                strike = target.AddComponent<StrikeTarget>();
            strike.surface = surface;
        }

        static void MarkOre(GameObject ore)
        {
            Mark(ore, StrikeSurface.Stone);
            if (!ore.GetComponent<OreStrikeReceiver>()) ore.AddComponent<OreStrikeReceiver>();
        }

        // An iron rock for the pickaxe, on the ground near the anvil.
        static void PlaceTests(Vector3 anvil)
        {
            var root = new GameObject(TestRoot).transform;
            Vector3 ground = new Vector3(anvil.x, 0f, anvil.z);

            var rock = Place("PP_Rock_Veins_01_Iron", root, ground + new Vector3(-1.15f, 0f, 1.2f),
                Vector3.one * 0.45f);
            if (!rock) return;

            rock.AddComponent<OreNode>().Configure(OreType.Iron, 1);
            MarkOre(rock);
        }

        public static GameObject Place(string asset, Transform parent, Vector3 position, Vector3 scale)
        {
            foreach (var guid in AssetDatabase.FindAssets($"{asset} t:Prefab", new[] { Prefabs }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) != asset) continue;

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                instance.transform.position = position;
                instance.transform.localScale = scale;
                MapColliders.Apply(instance, MapColliders.Solid);
                return instance;
            }
            Debug.LogWarning($"Player: prefab not found: {asset}");
            return null;
        }

        // Loads surface_1.wav to surface_3.wav, as many as there are.
        static AudioClip[] Clips(string surface)
        {
            var clips = new List<AudioClip>();
            for (int i = 1; i <= 3; i++)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/{surface}_{i}.wav");
                if (clip) clips.Add(clip);
            }
            if (clips.Count == 0) Debug.LogWarning($"Player: no sounds found for {surface}.");
            return clips.ToArray();
        }

        static Material SparkMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(SparkMaterialPath);
            if (material) return material;

            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (!shader)
            {
                Debug.LogWarning("Player: particle shader not found, there will be no sparks.");
                return null;
            }

            material = new Material(shader);
            AssetDatabase.CreateAsset(material, SparkMaterialPath);
            return material;
        }
    }
}
