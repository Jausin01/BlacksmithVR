using System.Collections.Generic;
using BlacksmithMap.Collect;
using BlacksmithMap.Crafting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Removes colliders that nothing uses, from the open scene:
    //  - the old colliders of the trees, which Fix Tree Colliders only switched off (a trunk capsule took their place);
    //  - work-area triggers (AnvilArea, DropArea) that no component points to: copies left by setups that ran twice.
    // It reports what it removed in the Console. Everything can be undone with Ctrl+Z, and nothing is deleted from disk.
    public static class CleanUnusedColliders
    {
        static readonly string[] AreaNames = { "AnvilArea", "DropArea" };

        [MenuItem("Blacksmith/Clean Unused Colliders")]
        static void Run()
        {
            int oldTreeColliders = RemoveOldTreeColliders();
            int orphanAreas = RemoveOrphanAreas();

            if (oldTreeColliders + orphanAreas > 0) EditorSceneManager.MarkAllScenesDirty();
            Debug.Log($"Unused colliders removed: {oldTreeColliders} old tree colliders, {orphanAreas} unused work-area triggers. Save the scene.");
        }

        // ---- Trees

        static int RemoveOldTreeColliders()
        {
            var roots = new HashSet<GameObject>();
            foreach (var tree in Object.FindObjectsByType<ChoppableTree>(FindObjectsInactive.Include))
                roots.Add(tree.gameObject);

            // Scenery trees: the same rule Fix Tree Colliders used to find them.
            foreach (var filter in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
            {
                if (!filter.sharedMesh || !filter.sharedMesh.name.Contains("Tree") || filter.sharedMesh.name.Contains("Trunk")) continue;
                if (filter.GetComponentInParent<ChoppableTree>() || filter.GetComponentInParent<GripCarving>()) continue;
                roots.Add(filter.gameObject);
            }

            int removed = 0, failed = 0;
            foreach (var root in roots)
            {
                var capsule = root.GetComponent<CapsuleCollider>();
                if (!capsule || !capsule.enabled) continue;   // not fixed: its colliders are the only ones it has

                foreach (var collider in root.GetComponentsInChildren<Collider>(true))
                {
                    if (collider == capsule || collider.enabled) continue;
                    try
                    {
                        Undo.DestroyObjectImmediate(collider);
                        removed++;
                    }
                    catch (System.Exception error)
                    {
                        if (failed++ == 0) Debug.LogWarning($"Unused colliders: could not remove one from '{root.name}': {error.Message}");
                    }
                }
            }
            if (failed > 0) Debug.LogWarning($"Unused colliders: {failed} old tree colliders could not be removed and were left as they are.");
            return removed;
        }

        // ---- Work areas

        static int RemoveOrphanAreas()
        {
            var used = ReferencedColliders();

            int removed = 0;
            foreach (var box in Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Include))
            {
                var go = box.gameObject;
                if (System.Array.IndexOf(AreaNames, go.name) < 0 || !box.isTrigger || used.Contains(box)) continue;
                if (go.GetComponents<Component>().Length != 2 || go.transform.childCount > 0) continue;   // Transform and the box only

                Debug.Log($"Unused colliders: removed '{go.name}' under '{go.transform.parent.name}'.", go.transform.parent);
                Undo.DestroyObjectImmediate(go);
                removed++;
            }
            return removed;
        }

        // Every collider that a component of the scene points to with a field.
        static HashSet<Collider> ReferencedColliders()
        {
            var used = new HashSet<Collider>();
            foreach (var behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
            {
                if (!behaviour) continue;
                var property = new SerializedObject(behaviour).GetIterator();
                while (property.NextVisible(true))
                {
                    if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue is Collider collider)
                        used.Add(collider);
                }
            }
            return used;
        }
    }
}
