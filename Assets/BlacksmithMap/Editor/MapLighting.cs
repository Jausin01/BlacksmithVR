using UnityEditor;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Creates the lights. Point lights are set to Baked; bake before judging the mine.
    public static class MapLighting
    {
        public const string RootName = "Lights";
        const float IntensityPerWatt = 1f / 45f;   // starting values, tune after the first bake

        public static void Build(LightRecord[] records, Transform parent, Transform gate)
        {
            var root = new GameObject(RootName).transform;
            root.SetParent(parent);

            foreach (var record in records)
            {
                if (record.sun) ConfigureSun(record);
                else CreatePoint(record, record.gate ? gate : root);
            }
        }

        static void ConfigureSun(LightRecord record)
        {
            var found = GameObject.Find("Directional Light");   // from the default new scene
            if (!found || !found.TryGetComponent<Light>(out var sun)) return;

            sun.transform.rotation = Quaternion.LookRotation(MapLayout.ToVector(record.direction));
            sun.color = ToColor(record.color);
            sun.intensity = 1f;
        }

        static void CreatePoint(LightRecord record, Transform parent)
        {
            var light = new GameObject("PointLight").AddComponent<Light>();
            light.transform.SetParent(parent);
            light.transform.position = MapLayout.ToVector(record.position);
            light.type = LightType.Point;
            light.color = ToColor(record.color);
            light.intensity = record.energy * IntensityPerWatt;
            light.range = 4f + Mathf.Sqrt(record.energy) * 0.8f;
            light.shadows = LightShadows.None;
            // The gate lamp disappears with the gate, so it cannot be baked.
            light.lightmapBakeType = record.gate ? LightmapBakeType.Realtime : LightmapBakeType.Baked;
        }

        static Color ToColor(float[] linear) => new Color(linear[0], linear[1], linear[2]).gamma;

        [MenuItem("Blacksmith/Toggle Light Preview")]
        static void TogglePreview()
        {
            var root = GameObject.Find("Map/" + RootName);
            if (!root) return;

            foreach (var light in root.GetComponentsInChildren<Light>(true))
            {
                light.lightmapBakeType = light.lightmapBakeType == LightmapBakeType.Baked
                    ? LightmapBakeType.Realtime
                    : LightmapBakeType.Baked;
                EditorUtility.SetDirty(light);
            }
        }
    }
}
