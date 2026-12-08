using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BlacksmithMap.Collect;
using UnityEditor;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Puts new ore rocks in the mine by copying existing ore rocks: a free spot near a rock far from the start,
    // the model of the new colour, and the new ore. Nothing that exists is changed.
    public static class OreNodePlacer
    {
        const string PackPrefabs = "Assets/PurePoly/Mining_Pack/Prefabs";

        // Copies the base rock and turns the copy into an ore of the new type. False when there was no free spot.
        public static bool Place(OreNode baseNode, OreType type, int level, int hits, ItemDefinition drop, string colour, int number)
        {
            if (!FindSpot(baseNode, out var position, out var yaw)) return false;

            var copy = Object.Instantiate(baseNode.gameObject, baseNode.transform.parent);
            Undo.RegisterCreatedObjectUndo(copy, "Add ore rock");
            copy.name = $"{type}Ore_{number}";
            copy.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            copy.transform.localScale = baseNode.transform.localScale;

            SwapModel(baseNode.gameObject, copy, colour);

            var node = new SerializedObject(copy.GetComponent<OreNode>());
            node.FindProperty("oreType").enumValueIndex = (int)type;
            node.FindProperty("requiredPickaxeLevel").intValue = level;
            node.FindProperty("hitsToBreak").intValue = hits;
            node.ApplyModifiedPropertiesWithoutUndo();

            if (copy.TryGetComponent<MineDrops>(out var drops))
            {
                var so = new SerializedObject(drops);
                so.FindProperty("drop").objectReferenceValue = drop;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return true;
        }

        // Rocks with veins, the farthest from the player's start first.
        public static List<OreNode> FarthestVeins(Vector3 from)
        {
            return Object.FindObjectsByType<OreNode>(FindObjectsInactive.Include)
                .Where(node => node.name.Contains("Veins"))
                .OrderByDescending(node => (node.transform.position - from).sqrMagnitude)
                .ToList();
        }

        static bool FindSpot(OreNode from, out Vector3 spot, out float yaw)
        {
            Physics.SyncTransforms();
            var origin = from.transform.position;
            float offset = 0f;
            if (Physics.Raycast(origin + Vector3.up * 1.5f, Vector3.down, out var ground, 4f, ~0, QueryTriggerInteraction.Ignore))
                offset = origin.y - ground.point.y;   // how far the rock origin sits below the ground

            foreach (float distance in new[] { 4f, 6f, 8f })
            {
                for (int step = 0; step < 8; step++)
                {
                    var direction = Quaternion.Euler(0f, step * 45f + 20f, 0f) * Vector3.forward;
                    var point = origin + direction * distance;
                    if (!Physics.Raycast(point + Vector3.up * 1.5f, Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (hit.normal.y < 0.9f) continue;
                    if (Physics.CheckSphere(hit.point + Vector3.up * 1.5f, 1f, ~0, QueryTriggerInteraction.Ignore)) continue;

                    spot = new Vector3(hit.point.x, hit.point.y + offset, hit.point.z);
                    yaw = Random.Range(0f, 360f);
                    return true;
                }
            }
            spot = default;
            yaw = 0f;
            return false;
        }

        // The same rock shape in the colour of the new ore: its prefab name ends with the colour.
        static void SwapModel(GameObject original, GameObject copy, string colour)
        {
            var source = PrefabUtility.GetCorrespondingObjectFromSource(original) ?? original;
            string wanted = Regex.Replace(source.name, "_(Iron|Copper|Silver|Gold|Red|Blue|Green)$", "_" + colour);
            var prefab = AssetDatabase.FindAssets($"{wanted} t:Prefab", new[] { PackPrefabs })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<GameObject>)
                .FirstOrDefault(asset => asset && asset.name == wanted);
            if (!prefab) { Debug.LogWarning($"Ore: no prefab named {wanted}, the copy keeps the old colour."); return; }

            var from = prefab.GetComponentInChildren<MeshFilter>();
            var filter = copy.GetComponentInChildren<MeshFilter>();
            if (!from || !filter) return;

            filter.sharedMesh = from.sharedMesh;
            filter.GetComponent<Renderer>().sharedMaterials = from.GetComponent<Renderer>().sharedMaterials;
            if (filter.TryGetComponent<MeshCollider>(out var shape)) shape.sharedMesh = from.sharedMesh;
        }
    }
}
