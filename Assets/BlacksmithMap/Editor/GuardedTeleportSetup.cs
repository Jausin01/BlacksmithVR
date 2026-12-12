using BlacksmithMap.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace BlacksmithMap.Editor
{
    // Swaps the scene's teleport provider for the guarded one. The settings stay: only the script changes.
    // Safe to run again: a provider that is already swapped is skipped.
    public static class GuardedTeleportSetup
    {
        [MenuItem("Blacksmith/Block Teleport Inside Objects")]
        static void Run()
        {
            var script = FindScript();
            if (!script) { Debug.LogError("Guarded teleport: script not found."); return; }

            int swapped = 0;
            foreach (var provider in Object.FindObjectsByType<TeleportationProvider>(FindObjectsInactive.Include))
            {
                if (provider.GetType() != typeof(TeleportationProvider)) continue;   // already swapped

                var so = new SerializedObject(provider);
                so.FindProperty("m_Script").objectReferenceValue = script;
                so.ApplyModifiedPropertiesWithoutUndo();
                swapped++;   // the old component is gone after this: do not touch it again
            }
            if (swapped > 0) EditorSceneManager.MarkAllScenesDirty();
            Debug.Log($"Guarded teleport: {swapped} provider(s) swapped. Save the scene.");
        }

        static MonoScript FindScript()
        {
            foreach (var guid in AssetDatabase.FindAssets("GuardedTeleportationProvider t:MonoScript"))
            {
                var script = AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(guid));
                if (script && script.GetClass() == typeof(GuardedTeleportationProvider)) return script;
            }
            return null;
        }
    }
}
