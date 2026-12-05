using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Menu entry that prepares the open map scene for the bake. It does not start the bake.
    public static class MapBakeSetup
    {
        const string Folder = "Assets/BlacksmithMap/Lighting";
        const string SettingsPath = Folder + "/MapLighting.lighting";

        [MenuItem("Blacksmith/Prepare Lighting")]
        public static void Prepare()
        {
            var map = GameObject.Find("Map");
            if (!map)
            {
                Debug.LogError("Map: open BlacksmithMap.unity first.");
                return;
            }

            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/BlacksmithMap", "Lighting");

            MapSky.Apply();
            Lightmapping.lightingSettings = LoadOrCreateSettings();
            MapBakeRenderers.Configure(map.transform);
            int probes = MapLightProbes.Build(map.transform);

            var scene = map.scene;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"Lighting ready: {probes} light probes. Now use Window > Rendering > Lighting > Generate Lighting.");
        }

        // Same as the Generate Lighting button of the Lighting window.
        [MenuItem("Blacksmith/Bake Lighting")]
        static void Bake()
        {
            if (Lightmapping.isRunning) Debug.Log("Map: a bake is already running.");
            else Lightmapping.BakeAsync();
        }

        // Low values for a fast first bake on Quest. Raise the resolution later if shadows look blurry.
        static LightingSettings LoadOrCreateSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(SettingsPath);
            if (settings) return settings;   // keeps manual tuning

            settings = new LightingSettings
            {
                bakedGI = true,
                realtimeGI = false,
                lightmapper = LightingSettings.Lightmapper.ProgressiveGPU,
                directionalityMode = LightmapsMode.NonDirectional,
                lightmapResolution = 4f,
                lightmapMaxSize = 1024,
                directSampleCount = 32,
                indirectSampleCount = 256,
                environmentSampleCount = 256,
                maxBounces = 2,
                ao = true,
                aoMaxDistance = 1f
            };
            AssetDatabase.CreateAsset(settings, SettingsPath);
            return settings;
        }
    }
}
