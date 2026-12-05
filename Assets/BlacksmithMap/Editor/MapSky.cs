using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlacksmithMap.Editor
{
    // Sky and sun. Uses Unity's built-in procedural skybox, so no extra asset is needed.
    public static class MapSky
    {
        const string MaterialPath = "Assets/BlacksmithMap/Lighting/MapSky.mat";

        public static void Apply()
        {
            RenderSettings.skybox = LoadOrCreateMaterial();
            RenderSettings.ambientMode = AmbientMode.Skybox;   // the mine ceiling occludes it in the bake
            RenderSettings.ambientIntensity = 1f;
            ConfigureSun();
            DynamicGI.UpdateEnvironment();
        }

        static Material LoadOrCreateMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material) return material;   // keeps manual tuning

            material = new Material(Shader.Find("Skybox/Procedural"));
            material.SetFloat("_SunSize", 0.04f);
            material.SetFloat("_AtmosphereThickness", 0.8f);
            material.SetColor("_SkyTint", new Color(0.45f, 0.6f, 0.8f));
            material.SetColor("_GroundColor", new Color(0.55f, 0.52f, 0.45f));
            material.SetFloat("_Exposure", 1.1f);
            AssetDatabase.CreateAsset(material, MaterialPath);
            return material;
        }

        // Baked sun: no realtime shadow cost on Quest. A day/night cycle would need another setup.
        static void ConfigureSun()
        {
            var found = GameObject.Find("Directional Light");
            if (!found || !found.TryGetComponent<Light>(out var sun)) return;

            sun.lightmapBakeType = LightmapBakeType.Baked;
            sun.shadows = LightShadows.Soft;
            sun.color = new Color(1f, 0.93f, 0.8f);
            sun.intensity = 1.1f;
            RenderSettings.sun = sun;
            EditorUtility.SetDirty(sun);
        }
    }
}
