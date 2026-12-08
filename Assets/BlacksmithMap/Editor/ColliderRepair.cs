using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlacksmithMap.Editor
{
    // PhysX warns about collision triangles longer than 500 mesh units. Mesh colliders that have
    // them get a copy of the mesh with those triangles split. Only the collider changes.
    public static class ColliderRepair
    {
        const string Folder = "Assets/BlacksmithMap/Models";
        const float Longest = 450f;   // mesh units, under the PhysX limit

        public static void Apply()
        {
            var repaired = new Dictionary<Mesh, Mesh>();
            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var collider in root.GetComponentsInChildren<MeshCollider>(true))
                {
                    var mesh = collider.sharedMesh;
                    // A bounds that small cannot hold a long edge.
                    if (!mesh || mesh.bounds.size.magnitude <= Longest) continue;

                    if (!repaired.TryGetValue(mesh, out var copy))
                        repaired[mesh] = copy = Split(mesh, repaired.Count);
                    if (!copy) continue;

                    collider.sharedMesh = copy;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
                }
        }

        // Null when the mesh has no long edge.
        static Mesh Split(Mesh source, int number)
        {
            var vertices = new List<Vector3>(source.vertices);
            var pending = new Stack<Vector3Int>();
            var indices = source.triangles;
            for (int i = 0; i < indices.Length; i += 3)
                pending.Push(new Vector3Int(indices[i], indices[i + 1], indices[i + 2]));

            var triangles = new List<int>();
            bool changed = false;
            while (pending.Count > 0)
            {
                var t = pending.Pop();
                float ab = Vector3.Distance(vertices[t.x], vertices[t.y]);
                float bc = Vector3.Distance(vertices[t.y], vertices[t.z]);
                float ca = Vector3.Distance(vertices[t.z], vertices[t.x]);
                float max = Mathf.Max(ab, Mathf.Max(bc, ca));
                if (max <= Longest)
                {
                    triangles.Add(t.x);
                    triangles.Add(t.y);
                    triangles.Add(t.z);
                    continue;
                }

                // Turn the triangle so its longest edge is a-b, then cut it in the middle.
                int a = t.x, b = t.y, c = t.z;
                if (max == bc) { a = t.y; b = t.z; c = t.x; }
                else if (max == ca) { a = t.z; b = t.x; c = t.y; }

                int middle = vertices.Count;
                vertices.Add((vertices[a] + vertices[b]) * 0.5f);
                pending.Push(new Vector3Int(a, middle, c));
                pending.Push(new Vector3Int(middle, b, c));
                changed = true;
            }
            if (!changed) return null;

            var mesh = new Mesh { name = $"{source.name}_Collision{number}" };
            if (vertices.Count > ushort.MaxValue) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();

            string path = $"{Folder}/{mesh.name}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }
}
