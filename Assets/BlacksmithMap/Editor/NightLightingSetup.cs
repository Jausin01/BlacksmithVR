using BlacksmithMap.Days;
using BlacksmithMap.Forge;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Adds the night lighting: the switch of the baked light and two lamps that exist only at night,
    // one over the forge and one over the anvil. The baked lights are not touched, so nothing needs a new bake.
    public static class NightLightingSetup
    {
        [MenuItem("Blacksmith/Add Night Lighting")]
        static void Run()
        {
            var sky = Object.FindAnyObjectByType<SkyCycle>();
            if (!sky) { Debug.LogError("Night: no SkyCycle in the scene."); return; }

            if (!sky.GetComponent<LightmapNight>()) Undo.AddComponent<LightmapNight>(sky.gameObject);

            var fire = Object.FindAnyObjectByType<ForgeFire>();
            var anvil = Object.FindAnyObjectByType<AnvilForging>();
            if (fire) Lamp(fire.transform, new Vector3(0f, 0.7f, 0f), "NightLampForge", new Color(1f, 0.55f, 0.25f), 6f, 1.4f);
            else Debug.LogWarning("Night: no ForgeFire in the scene, add a NightLamp by hand.");
            if (anvil) Lamp(anvil.transform, new Vector3(0f, 1.1f, 0f), "NightLampAnvil", new Color(1f, 0.7f, 0.4f), 4.5f, 0.9f);
            else Debug.LogWarning("Night: no AnvilForging in the scene, add a NightLamp by hand.");

            EditorSceneManager.MarkSceneDirty(sky.gameObject.scene);
            Debug.Log("Night lighting added. Save the scene.");
        }

        static void Lamp(Transform parent, Vector3 local, string name, Color colour, float range, float intensity)
        {
            var existing = parent.Find(name);
            if (existing) return;

            var lampObject = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(lampObject, "Add night lamp");
            lampObject.transform.SetParent(parent, false);
            lampObject.transform.localPosition = local;

            var light = lampObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = colour;
            light.range = range;
            light.shadows = LightShadows.None;
            light.lightmapBakeType = LightmapBakeType.Realtime;   // never baked, so no new bake is needed
            light.enabled = false;

            var lamp = lampObject.AddComponent<NightLamp>();
            var so = new SerializedObject(lamp);
            so.FindProperty("intensity").floatValue = intensity;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
