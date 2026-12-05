using System.Collections.Generic;
using BlacksmithMap.Forge;
using BlacksmithMap.Impact;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Makes the forge of the open scene work: the embers show the heat and the bellows pump.
    public static class ForgeSetup
    {
        const string ForgeName = "Forge";
        const string EmberMesh = "Forja_brasa";
        const string EmberMaterialPath = "Assets/BlacksmithMap/Materials/Embers.mat";
        const string WhooshPath = "Assets/BlacksmithMap/Audio/bellows.wav";
        static readonly Vector3 BellowsHandle = new Vector3(0.27f, 0.11f, 0f);   // PP_Bellows_02

        public static void Apply(GameObject player)
        {
            var old = GameObject.Find(ForgeName);
            if (old && old.GetComponent<ForgeFire>()) Object.DestroyImmediate(old);

            var embers = new List<Renderer>();
            Transform bellows = null;
            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                    if (filter.sharedMesh && filter.sharedMesh.name.StartsWith(EmberMesh) &&
                        filter.TryGetComponent<Renderer>(out var renderer))
                        embers.Add(renderer);

                foreach (var child in root.GetComponentsInChildren<Transform>(true))
                    if (child.name.StartsWith("PP_Bellows_02"))
                        bellows = child;
            }

            if (embers.Count == 0 || !bellows)
            {
                Debug.LogWarning("Player: the new forge is not in this scene, run Blacksmith > Build Map Scene.");
                return;
            }

            var fire = CreateFire(embers, player);
            SetUpBellows(bellows, fire);
            IngotSetup.Apply(player, fire);
            QuenchSetup.Apply(fire);
            CraftingSetup.Apply(fire);
            AssemblySetup.Apply(player);
        }

        static ForgeFire CreateFire(List<Renderer> embers, GameObject player)
        {
            var material = EmberMaterial();
            foreach (var ember in embers)
            {
                ember.sharedMaterial = material;
                MakeDynamic(ember.gameObject);
                PrefabUtility.RecordPrefabInstancePropertyModifications(ember);
            }

            var forge = new GameObject(ForgeName);
            var bounds = embers[0].bounds;
            forge.transform.position = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);

            var fire = forge.AddComponent<ForgeFire>();
            var glow = forge.AddComponent<ForgeGlow>();
            glow.embers = embers.ToArray();
            fire.bed = CreateCoalBed(forge.transform, embers);
            if (player.TryGetComponent<ImpactEffects>(out var effects)) glow.sparkMaterial = effects.sparkMaterial;
            return fire;
        }

        // The heating area, plus a solid floor so ingots rest on top of the coals.
        static Bounds CreateCoalBed(Transform forge, List<Renderer> embers)
        {
            var coals = embers[0].bounds;
            foreach (var ember in embers) coals.Encapsulate(ember.bounds);

            var floor = new GameObject("CoalBed").AddComponent<BoxCollider>();
            floor.transform.SetParent(forge, false);
            floor.transform.position = new Vector3(coals.center.x, coals.min.y + 0.045f, coals.center.z);
            floor.size = new Vector3(coals.size.x + 0.1f, 0.05f, coals.size.z + 0.1f);

            coals.Expand(new Vector3(0.24f, 0f, 0.24f));
            return coals;
        }

        static void SetUpBellows(Transform bellows, ForgeFire fire)
        {
            foreach (var part in bellows.GetComponentsInChildren<Transform>(true))
                MakeDynamic(part.gameObject);

            if (!bellows.TryGetComponent<ForgeBellows>(out var pump))
                pump = bellows.gameObject.AddComponent<ForgeBellows>();

            pump.fire = fire;
            pump.handle = BellowsHandle;
            pump.whoosh = AssetDatabase.LoadAssetAtPath<AudioClip>(WhooshPath);
            PrefabUtility.RecordPrefabInstancePropertyModifications(pump);
        }

        // Things that move or change colour cannot be batched or baked.
        static void MakeDynamic(GameObject target)
        {
            GameObjectUtility.SetStaticEditorFlags(target, 0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }

        // Unlit, so the embers glow by themselves.
        static Material EmberMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(EmberMaterialPath);
            if (material) return material;

            material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.color = new Color(1f, 0.3f, 0.02f);
            AssetDatabase.CreateAsset(material, EmberMaterialPath);
            return material;
        }
    }
}
