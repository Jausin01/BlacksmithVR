using BlacksmithMap.Forge;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Finds the water of the tub beside the forge and makes it quench hot metal.
    public static class QuenchSetup
    {
        const string WaterMaterial = "F_agua";   // name given in the Blender model
        const string HissPath = "Assets/BlacksmithMap/Audio/quench.wav";
        const string MaterialPath = "Assets/BlacksmithMap/Materials/Steam.mat";
        const string ShaderPath = "Assets/BlacksmithMap/Shaders/Steam.shader";
        const float AroundForge = 6f;

        public static void Apply(ForgeFire fire)
        {
            var water = FindWater(fire.transform.position);
            if (!water)
            {
                Debug.LogWarning("Player: tub water not found near the forge.");
                return;
            }

            var bounds = water.bounds;
            var tub = new GameObject("QuenchTub").AddComponent<QuenchTub>();
            tub.transform.SetParent(fire.transform, false);   // replaced together with the forge
            tub.transform.position = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
            tub.radius = bounds.extents.x;
            tub.hiss = AssetDatabase.LoadAssetAtPath<AudioClip>(HissPath);
            if (!tub.hiss) Debug.LogWarning($"Player: sound not found: {HissPath}");
            tub.steamMaterial = SteamMaterial();
        }

        static Renderer FindWater(Vector3 forge)
        {
            Renderer best = null;
            float bestDistance = AroundForge;
            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var material = renderer.sharedMaterial;
                    if (!material || !material.name.StartsWith(WaterMaterial)) continue;

                    float distance = Vector3.Distance(renderer.bounds.center, forge);
                    if (distance > bestDistance) continue;

                    best = renderer;
                    bestDistance = distance;
                }
            return best;
        }

        // Saved as an asset so the shader is included in the build.
        static Material SteamMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material) return material;

            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (!shader)
            {
                Debug.LogWarning($"Player: shader not found: {ShaderPath}");
                return null;
            }

            material = new Material(shader);
            AssetDatabase.CreateAsset(material, MaterialPath);
            return material;
        }
    }
}
