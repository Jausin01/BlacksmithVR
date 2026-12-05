using System.Collections.Generic;
using BlacksmithMap.Forge;
using BlacksmithMap.Player;
using UnityEditor;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Rebuilds the tongs model as two halves that pivot on the rivet, so they can open.
    // The meshes are baked in tool space because the model is scaled unevenly,
    // which would skew a half that rotates inside it.
    public static class TongsSetup
    {
        const string MeshPath = "Assets/BlacksmithMap/Models/TongsHalf";
        const float RivetFraction = 0.6f;   // from the handle end, measured on PP_Forging_Tongs_02

        public static void Apply(BeltTool tongs)
        {
            var root = tongs.transform;
            Vector3 jaws = ToolFactory.FarEnd(tongs);   // measured before the model is replaced

            var filters = root.GetComponentsInChildren<MeshFilter>(true);
            var grip = tongs.gameObject.AddComponent<TongsGrip>();
            grip.jaws = jaws;

            if (filters.Length != 2)
            {
                Debug.LogWarning("Player: the tongs model does not have two halves, it will not open.");
                return;
            }

            float length = tongs.buttDistance + tongs.headDistance;
            var rivet = new Vector3(0f, 0f, -tongs.buttDistance + length * RivetFraction);
            var meshes = new[] { Bake(root, filters[0], rivet), Bake(root, filters[1], rivet) };

            int upper = JawSide(meshes[0]) > JawSide(meshes[1]) ? 0 : 1;
            var model = tongs.gameObject.AddComponent<TongsJaws>();
            model.length = tongs.headDistance - rivet.z;
            model.tipGap = TipGap(meshes, model.length);
            model.upper = Half(root, "JawUpper", rivet, meshes[upper], filters[upper], 0);
            model.lower = Half(root, "JawLower", rivet, meshes[1 - upper], filters[1 - upper], 1);
            grip.model = model;

            Object.DestroyImmediate(root.Find("Model").gameObject);
        }

        // Copy of a half with its origin on the rivet, in the axes of the tool.
        static Mesh Bake(Transform root, MeshFilter filter, Vector3 rivet)
        {
            var source = filter.sharedMesh;
            var matrix = root.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            var normalMatrix = matrix.inverse.transpose;

            var vertices = source.vertices;
            var normals = source.normals;
            for (int i = 0; i < vertices.Length; i++) vertices[i] = matrix.MultiplyPoint3x4(vertices[i]) - rivet;
            for (int i = 0; i < normals.Length; i++) normals[i] = normalMatrix.MultiplyVector(normals[i]).normalized;

            var mesh = new Mesh { name = "TongsHalf", vertices = vertices, normals = normals, uv = source.uv };
            mesh.subMeshCount = source.subMeshCount;
            for (int sub = 0; sub < source.subMeshCount; sub++)
            {
                var triangles = source.GetTriangles(sub);
                if (matrix.determinant < 0f) System.Array.Reverse(triangles);   // mirrored: keep faces outwards
                mesh.SetTriangles(triangles, sub);
            }
            mesh.RecalculateBounds();
            return mesh;
        }

        // Average height of the part ahead of the rivet.
        static float JawSide(Mesh mesh)
        {
            float sum = 0f;
            int count = 0;
            foreach (var point in mesh.vertices)
                if (point.z > 0.05f) { sum += point.y; count++; }
            return count > 0 ? sum / count : 0f;
        }

        static float TipGap(Mesh[] halves, float length)
        {
            var nearest = new List<float>();
            foreach (var mesh in halves)
            {
                float inner = float.MaxValue;
                foreach (var point in mesh.vertices)
                    if (point.z > length - 0.025f) inner = Mathf.Min(inner, Mathf.Abs(point.y));
                if (inner < float.MaxValue) nearest.Add(inner);
            }
            return nearest.Count == 2 ? nearest[0] + nearest[1] : 0.05f;
        }

        // Saved as an asset so the mesh is kept with the scene.
        static Transform Half(Transform root, string name, Vector3 rivet, Mesh mesh, MeshFilter source, int index)
        {
            AssetDatabase.CreateAsset(mesh, $"{MeshPath}{index}.asset");

            var half = new GameObject(name).transform;
            half.SetParent(root, false);
            half.localPosition = rivet;
            half.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            half.gameObject.AddComponent<MeshRenderer>().sharedMaterials =
                source.GetComponent<MeshRenderer>().sharedMaterials;
            return half;
        }
    }
}
