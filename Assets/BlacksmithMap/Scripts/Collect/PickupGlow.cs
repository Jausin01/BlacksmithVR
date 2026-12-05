using UnityEngine;

namespace BlacksmithMap.Collect
{
    // A soft pulsing dot over something that can be picked up.
    public class PickupGlow
    {
        const float Size = 0.09f;
        const float Height = 0.1f;

        readonly Transform quad;

        public PickupGlow(Material material)
        {
            var root = new GameObject("PickupGlow");
            root.AddComponent<MeshFilter>().sharedMesh = Quad();
            var renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            quad = root.transform;
        }

        public void Show(Vector3 item, bool visible)
        {
            if (quad.gameObject.activeSelf != visible) quad.gameObject.SetActive(visible);
            if (!visible) return;

            var position = item + Vector3.up * Height;
            quad.position = position;
            quad.localScale = Vector3.one * (Size * (0.85f + 0.15f * Mathf.Sin(Time.time * 4f)));
            var camera = Camera.main;
            if (camera) quad.rotation = Quaternion.LookRotation(position - camera.transform.position);
        }

        public void Destroy()
        {
            if (quad) Object.Destroy(quad.gameObject);
        }

        static Mesh mesh;

        static Mesh Quad()
        {
            if (mesh) return mesh;

            var white = new Color(1f, 0.97f, 0.85f, 0.9f);
            mesh = new Mesh
            {
                name = "GlowQuad",
                vertices = new[]
                {
                    new Vector3(-0.5f, -0.5f), new Vector3(-0.5f, 0.5f),
                    new Vector3(0.5f, 0.5f), new Vector3(0.5f, -0.5f)
                },
                uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) },
                colors = new[] { white, white, white, white },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            return mesh;
        }
    }
}
