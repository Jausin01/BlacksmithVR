using System.Collections.Generic;
using UnityEngine;

namespace BlacksmithMap.Forge
{
    // Low poly mesh that goes from a bar to a blade with a tang, as the metal is worked.
    public class ForgedShape
    {
        readonly Mesh mesh = new Mesh { name = "Workpiece" };
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<int> triangles = new List<int>();
        readonly Vector3 centre, bar, scale;
        readonly Vector2 uv;
        readonly int length, thickness, width;   // which local axis is which

        readonly ForgePattern style;

        public Mesh Mesh => mesh;

        // uv: one point of the colour palette, so the piece keeps the colour of its metal.
        public ForgedShape(Bounds local, Vector3 worldScale, Vector2 uv, ForgePattern style)
        {
            this.style = style;
            centre = local.center;
            scale = worldScale;
            this.uv = uv;

            Vector3 size = Vector3.Scale(local.size, worldScale);
            length = size.x > size.y && size.x > size.z ? 0 : size.y > size.z ? 1 : 2;
            int a = (length + 1) % 3, b = (length + 2) % 3;
            thickness = size[a] < size[b] ? a : b;
            width = thickness == a ? b : a;
            bar = new Vector3(size[length], size[thickness], size[width]);
        }

        // A point on the middle line of the tang, in metres from its end.
        public Vector3 SpinePoint(float fromTangEnd) => Point(fromTangEnd - style.Length * 0.5f, 0f, 0f);

        // Local rotation with forward towards the tip and up out of the flat side.
        public Quaternion SpineRotation => Quaternion.LookRotation(Axis(length), Axis(thickness));

        // The middle of the bar it was made from, in local space.
        public Vector3 Centre => centre;

        // For guards: forward towards the tip of the sword and up out of its flat side,
        // with the long axis of the guard across the blade.
        public Quaternion GuardRotation => style.FlatGuard
            ? Quaternion.LookRotation(Axis(thickness), Axis(width))
            : Quaternion.LookRotation(Axis(width), Axis(thickness));

        static Vector3 Axis(int index)
        {
            var axis = Vector3.zero;
            axis[index] = 1f;
            return axis;
        }

        // progress: 0 is the bar, 1 the finished blade.
        public void Build(float progress)
        {
            vertices.Clear();
            triangles.Clear();

            var sections = style.Sections;
            float total = Mathf.Lerp(bar.x, style.Length, progress);
            var rings = new Vector3[sections.Length][];
            var centres = new Vector3[sections.Length];
            for (int i = 0; i < sections.Length; i++)
            {
                var section = sections[i];
                float x = (section.At / style.Length - 0.5f) * total;
                float h = Mathf.Lerp(bar.y, section.Thickness, progress) * 0.5f;
                float w = Mathf.Lerp(bar.z, section.Width, progress) * 0.5f;
                float o = section.Offset * progress;
                rings[i] = new[]
                {
                    Point(x, -h, o - w), Point(x, h, o - w), Point(x, h, o + w), Point(x, -h, o + w)
                };
                centres[i] = Point(x, 0f, o);
            }

            for (int i = 0; i + 1 < rings.Length; i++)
            {
                Vector3 middle = (centres[i] + centres[i + 1]) * 0.5f;
                for (int side = 0; side < 4; side++)
                {
                    int next = (side + 1) % 4;
                    Face(rings[i][side], rings[i][next], rings[i + 1][next], rings[i + 1][side], middle);
                }
            }
            var first = rings[0];
            var last = rings[rings.Length - 1];
            Face(first[0], first[1], first[2], first[3], centres[1]);
            Face(last[0], last[1], last[2], last[3], centres[centres.Length - 2]);

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            var uvs = new Vector2[vertices.Count];
            for (int i = 0; i < uvs.Length; i++) uvs[i] = uv;
            mesh.uv = uvs;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        // From metres along the piece to its local space.
        Vector3 Point(float along, float up, float across)
        {
            Vector3 point = centre;
            point[length] += along / scale[length];
            point[thickness] += up / scale[thickness];
            point[width] += across / scale[width];
            return point;
        }

        // Own vertices for a flat look, wound so the face points away from "inside".
        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside)
        {
            bool outwards = Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c + d) * 0.25f - inside) > 0f;
            if (!outwards) (b, d) = (d, b);

            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            vertices.Add(d);
            triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
        }
    }
}
