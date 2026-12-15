using System.Collections.Generic;
using BlacksmithMap.Collect;
using BlacksmithMap.Crafting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // The trees collided with their whole shape, leaves and low branches included, so the player was stopped
    // by foliage. This gives every tree a thin capsule round its trunk instead and turns the old colliders off
    // (nothing is deleted). Safe to run again: the capsule is made again from the model.
    public static class TreeColliderFix
    {
        const float MaxTrunkRadius = 0.4f;   // metres, in the world
        const float MinTrunkRadius = 0.08f;
        const float MaxHeight = 4f;          // the capsule covers the trunk up to here: enough to stop and to chop
        const float BaseSlice = 0.6f;        // the trunk is measured on this much of the lowest part

        [MenuItem("Blacksmith/Fix Tree Colliders")]
        static void Run()
        {
            int fixedTrees = 0;
            var done = new HashSet<GameObject>();

            foreach (var tree in Object.FindObjectsByType<ChoppableTree>(FindObjectsInactive.Include))
                if (Fix(tree.gameObject, done)) fixedTrees++;

            // Trees that are only scenery: any model with Tree in the name, outside the choppable ones.
            int restored = 0;
            foreach (var filter in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
            {
                if (!filter.sharedMesh || !filter.sharedMesh.name.Contains("Tree")) continue;
                if (filter.GetComponentInParent<ChoppableTree>()) continue;

                // A trunk or a log is not a tree: the carving stump is one, and a log has to rest on it.
                if (filter.sharedMesh.name.Contains("Trunk") || filter.GetComponentInParent<GripCarving>())
                {
                    if (Restore(filter.gameObject)) restored++;
                    continue;
                }
                if (Fix(filter.gameObject, done)) fixedTrees++;
            }

            if (fixedTrees > 0 || restored > 0) EditorSceneManager.MarkAllScenesDirty();
            Debug.Log($"Tree colliders: {fixedTrees} trees now have a trunk capsule, {restored} trunk(s) got their own collider back. Save the scene.");
        }

        // Undoes an earlier run on something that is not a tree: the capsule goes, the old colliders come back.
        static bool Restore(GameObject root)
        {
            var capsule = root.GetComponent<CapsuleCollider>();
            if (!capsule) return false;

            bool hadOthers = false;
            foreach (var other in root.GetComponentsInChildren<Collider>(true))
            {
                if (other == capsule) continue;
                Undo.RecordObject(other, "Restore collider");
                other.enabled = true;
                hadOthers = true;
            }
            if (!hadOthers) return false;   // the capsule was there before: not ours

            Undo.DestroyObjectImmediate(capsule);
            return true;
        }

        static bool Fix(GameObject root, HashSet<GameObject> done)
        {
            if (!done.Add(root)) return false;

            var points = new List<Vector3>();
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.sharedMesh) continue;
                foreach (var vertex in filter.sharedMesh.vertices)
                    points.Add(root.transform.InverseTransformPoint(filter.transform.TransformPoint(vertex)));
            }
            if (points.Count == 0) return false;

            float scale = Mathf.Max(0.0001f, Mathf.Max(root.transform.lossyScale.x, root.transform.lossyScale.z));
            float bottom = float.MaxValue, top = float.MinValue;
            foreach (var point in points)
            {
                bottom = Mathf.Min(bottom, point.y);
                top = Mathf.Max(top, point.y);
            }
            float slice = BaseSlice / Mathf.Max(0.0001f, root.transform.lossyScale.y);

            // The trunk: where the lowest part of the model is, and how far it reaches sideways.
            var low = new List<Vector3>();
            foreach (var point in points)
                if (point.y <= bottom + slice) low.Add(point);

            Vector3 centre = Vector3.zero;
            foreach (var point in low) centre += point;
            centre /= low.Count;

            var distances = new List<float>();
            foreach (var point in low) distances.Add(Vector2.Distance(new Vector2(point.x, point.z), new Vector2(centre.x, centre.z)));
            distances.Sort();
            float radius = Mathf.Clamp(distances[Mathf.Min(distances.Count - 1, (int)(distances.Count * 0.5f))] * 1.2f * scale,
                MinTrunkRadius, MaxTrunkRadius) / scale;

            float height = Mathf.Min((top - bottom), MaxHeight / Mathf.Max(0.0001f, root.transform.lossyScale.y));

            foreach (var old in root.GetComponentsInChildren<Collider>(true))
            {
                if (old is CapsuleCollider capsuleOld && old.gameObject == root) continue;   // ours, from an earlier run
                Undo.RecordObject(old, "Fix tree collider");
                old.enabled = false;
            }

            var capsule = root.GetComponent<CapsuleCollider>();
            if (capsule == null) capsule = Undo.AddComponent<CapsuleCollider>(root);   // '??' would skip Unity's null check
            capsule.enabled = true;
            capsule.direction = 1;
            capsule.radius = radius;
            capsule.height = Mathf.Max(height, radius * 2f);
            capsule.center = new Vector3(centre.x, bottom + capsule.height * 0.5f, centre.z);
            return true;
        }
    }
}
