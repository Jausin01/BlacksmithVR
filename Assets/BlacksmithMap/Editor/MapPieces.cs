using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Places the pack prefabs and the GLB with the custom meshes.
    public class MapPieces
    {
        const string PrefabRoot = "Assets/PurePoly/Mining_Pack/Prefabs";
        const float BoundsTolerance = 0.05f;

        readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();

        public MapPieces()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabRoot }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                prefabs[Path.GetFileNameWithoutExtension(path)] = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
        }

        public GameObject Place(Piece piece, Transform parent)
        {
            if (!prefabs.TryGetValue(piece.asset, out var prefab))
            {
                Debug.LogWarning($"Map: prefab not found: {piece.asset}");
                return null;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.SetPositionAndRotation(
                MapLayout.ToVector(piece.position), MapLayout.ToRotation(piece.rotation));
            instance.transform.localScale = MapLayout.ToVector(piece.scale);
            MapColliders.Apply(instance, piece.group);
            return instance;
        }

        // Compares every prefab with the mesh used in Blender. A mismatch means a wrong axis or scale.
        public int CountBoundsMismatches(AssetBounds[] expected)
        {
            int mismatches = 0;
            foreach (var asset in expected)
            {
                if (!prefabs.TryGetValue(asset.asset, out var prefab)) continue;

                var probe = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
                var renderers = probe.GetComponentsInChildren<MeshRenderer>();
                if (renderers.Length > 0)
                {
                    var bounds = renderers[0].bounds;
                    foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);

                    if (Vector3.Distance(bounds.min, MapLayout.ToVector(asset.min)) > BoundsTolerance ||
                        Vector3.Distance(bounds.max, MapLayout.ToVector(asset.max)) > BoundsTolerance)
                    {
                        Debug.LogWarning($"Map: bounds differ from Blender: {asset.asset} {bounds.min} {bounds.max}");
                        mismatches++;
                    }
                }
                Object.DestroyImmediate(probe);
            }
            return mismatches;
        }

        // GLB node names start with the collider group, for example "walk__0012".
        public static GameObject PlaceCustom(string path, Transform parent)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!model)
            {
                Debug.LogError($"Map: could not load {path}");
                return null;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            foreach (var node in instance.GetComponentsInChildren<Transform>(true))
            {
                int split = node.name.IndexOf("__", System.StringComparison.Ordinal);
                if (split <= 0 || IsInsideGroupNode(node, instance.transform)) continue;
                MapColliders.Apply(node.gameObject, node.name.Substring(0, split));
            }
            return instance;
        }

        // Primitive children repeat the node name; their parent already handled them.
        static bool IsInsideGroupNode(Transform node, Transform root)
        {
            for (var parent = node.parent; parent && parent != root; parent = parent.parent)
                if (parent.name.Contains("__")) return true;
            return false;
        }
    }
}
