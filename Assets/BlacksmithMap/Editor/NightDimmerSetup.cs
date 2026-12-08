using BlacksmithMap.Days;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Puts the night dimmer next to the sky, so the baked scenery gets dark at night.
    public static class NightDimmerSetup
    {
        [MenuItem("Blacksmith/Add Night Dimming")]
        static void Run()
        {
            var sky = Object.FindAnyObjectByType<SkyCycle>();
            if (!sky) { Debug.LogError("Night: no SkyCycle in the scene."); return; }

            var dimmer = sky.GetComponent<NightDimmer>();
            if (!dimmer) dimmer = Undo.AddComponent<NightDimmer>(sky.gameObject);

            var so = new SerializedObject(sky);
            so.FindProperty("dimmer").objectReferenceValue = dimmer;
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(sky.gameObject.scene);
            Debug.Log("Night dimming added. Save the scene.");
        }
    }
}
