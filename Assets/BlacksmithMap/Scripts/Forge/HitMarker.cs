using UnityEngine;

namespace BlacksmithMap.Forge
{
    // Shows where and when to hit: a small ring on the metal and a bigger one closing on it.
    public class HitMarker
    {
        const float Radius = 0.028f;
        const float StartRadius = 0.1f;
        const float Line = 0.006f;
        const int Segments = 32;

        readonly Transform root, target, closing;
        readonly Material material;

        public HitMarker(Transform parent, Material source)
        {
            root = new GameObject("HitMarker").transform;
            root.SetParent(parent, false);
            material = new Material(source);
            var mesh = Ring(1f, 1f - Line / Radius);
            target = Part("Target", mesh);
            closing = Part("Closing", Ring(1f, 0.93f));
            Hide();
        }

        public Vector3 Position => root.position;

        public void Hide() => root.gameObject.SetActive(false);

        // approach: 0 right after a beat, 1 on the beat.
        public void Show(Vector3 position, float approach, Color colour)
        {
            root.gameObject.SetActive(true);
            root.SetPositionAndRotation(position, Quaternion.identity);
            target.localScale = Vector3.one * Radius;
            closing.localScale = Vector3.one * Mathf.Lerp(StartRadius, Radius, approach);
            material.color = colour;
        }

        Transform Part(string name, Mesh mesh)
        {
            var part = new GameObject(name).transform;
            part.SetParent(root, false);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            return part;
        }

        // Flat ring facing up.
        static Mesh Ring(float outer, float inner)
        {
            var vertices = new Vector3[Segments * 2];
            var triangles = new int[Segments * 6];
            for (int i = 0; i < Segments; i++)
            {
                float angle = i * Mathf.PI * 2f / Segments;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                vertices[i * 2] = direction * inner;
                vertices[i * 2 + 1] = direction * outer;

                int a = i * 2, b = (i + 1) % Segments * 2, t = i * 6;
                triangles[t] = a;     triangles[t + 1] = b + 1; triangles[t + 2] = a + 1;
                triangles[t + 3] = a; triangles[t + 4] = b;     triangles[t + 5] = b + 1;
            }
            return new Mesh { name = "Ring", vertices = vertices, triangles = triangles };
        }
    }
}
