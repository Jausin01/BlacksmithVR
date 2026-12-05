using System.Collections.Generic;
using BlacksmithMap.Impact;
using BlacksmithMap.Player;
using UnityEditor;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // How to turn one model into a tool.
    public class ToolSpec
    {
        public string name;
        public string path;
        public float length;                // metres
        public float gripFraction = 0.2f;   // grip point, measured from the near end
        public bool headIsNarrow;           // tongs: the jaws are narrower than the handles
        public string headPart;             // or: name of a child that sits at the head end
        public float maxThickness = 0.036f; // thicker handles are slimmed to fit the fist
        public float widthScale = 1f;       // narrows the wide side (tongs)
    }

    // Builds a BeltTool: scaled, with its origin on the grip point, +Z towards the head and
    // -Y on the side that strikes. Everything is measured from the mesh.
    public static class ToolFactory
    {
        public static BeltTool Create(ToolSpec spec)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(spec.path);
            if (!prefab)
            {
                Debug.LogWarning($"Player: tool model not found: {spec.path}");
                return null;
            }

            var root = new GameObject(spec.name);
            var holder = new GameObject("Model").transform;
            holder.SetParent(root.transform, false);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder);
            model.transform.localPosition = Vector3.zero;

            // The tool follows the hand, so it must not collide with anything yet.
            foreach (var collider in model.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;
            foreach (var part in model.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(part.gameObject, 0);

            var points = Vertices(root.transform, root.transform);
            var bounds = BoundsOf(points);

            int handle = LongestAxis(bounds.size);
            int a = (handle + 1) % 3, b = (handle + 2) % 3;
            float slice = bounds.size[handle] * 0.2f;
            var low = BoundsOf(points.FindAll(p => p[handle] <= bounds.min[handle] + slice));
            var high = BoundsOf(points.FindAll(p => p[handle] >= bounds.max[handle] - slice));

            bool headIsHigh = HeadIsHigh(spec, root.transform, bounds, handle, low, high);
            var head = headIsHigh ? high : low;
            var butt = headIsHigh ? low : high;

            Vector3 along = Axis(handle) * (headIsHigh ? 1f : -1f);
            int side = head.size[a] > head.size[b] ? a : b;

            Vector3 grip = butt.center;
            float end = headIsHigh ? bounds.min[handle] : bounds.max[handle];
            grip[handle] = end + along[handle] * bounds.size[handle] * spec.gripFraction;

            // The blade or spike reaches further from the handle on the striking side.
            Vector3 strike = Axis(side) * (head.center[side] >= grip[side] ? 1f : -1f);

            float scale = spec.length / bounds.size[handle];
            var turn = Quaternion.Inverse(Quaternion.LookRotation(along, -strike));

            float thickness = Mathf.Max(butt.size[a], butt.size[b]) * scale;
            float slim = spec.maxThickness > 0f ? Mathf.Min(1f, spec.maxThickness / thickness) : 1f;
            Vector3 size = Vector3.one * (scale * slim);
            size[handle] = scale;
            size[side] = scale * Mathf.Max(slim, 0.8f) * spec.widthScale;   // keeps the head readable

            holder.localScale = size;
            holder.localRotation = turn;
            holder.localPosition = -(turn * Vector3.Scale(grip, size));

            var tool = root.AddComponent<BeltTool>();
            tool.buttDistance = spec.length * spec.gripFraction;
            tool.headDistance = spec.length * (1f - spec.gripFraction);
            tool.handleRadius = spec.maxThickness > 0f ? Mathf.Min(thickness, spec.maxThickness) * 0.5f : 0.03f;
            return tool;
        }

        // Lets the tool hit things. The striking points are the far ends of the head, measured
        // from the mesh: -Y always, and +Y too when the head is double sided.
        public static void AddStriker(BeltTool tool, ToolKind kind)
        {
            if (!tool) return;

            var root = tool.transform;
            float headStart = tool.headDistance - (tool.headDistance + tool.buttDistance) * 0.25f;
            var head = Vertices(root, root).FindAll(p => p.z > headStart);
            if (head.Count == 0) return;

            var bounds = BoundsOf(head);
            var faces = new List<StrikeFace> { Face(head, -1f, -bounds.min.y) };
            if (bounds.max.y > -bounds.min.y * 0.75f) faces.Add(Face(head, 1f, bounds.max.y));

            var striker = tool.gameObject.AddComponent<ToolStriker>();
            striker.kind = kind;
            striker.faces = faces.ToArray();
            striker.model = root.Find("Model");
        }

        // Middle of the head end, in the space of the tool (the jaws of the tongs).
        public static Vector3 FarEnd(BeltTool tool)
        {
            var points = Vertices(tool.transform, tool.transform);
            float end = BoundsOf(points).max.z;
            var tip = points.FindAll(p => p.z > end - 0.04f);
            var middle = BoundsOf(tip).center;
            middle.z = end - 0.02f;
            return middle;
        }

        // Middle of the vertices that reach furthest to one side.
        static StrikeFace Face(List<Vector3> head, float side, float reach)
        {
            var tip = head.FindAll(p => p.y * side > reach - 0.025f);
            var sum = Vector3.zero;
            foreach (var point in tip) sum += point;
            var middle = sum / tip.Count;
            middle.y = reach * side;
            return new StrikeFace { point = middle, direction = new Vector3(0f, side, 0f) };
        }

        // By default the head is the wider end.
        static bool HeadIsHigh(ToolSpec spec, Transform root, Bounds all, int handle, Bounds low, Bounds high)
        {
            if (!string.IsNullOrEmpty(spec.headPart))
            {
                foreach (var part in root.GetComponentsInChildren<Transform>(true))
                    if (part.name.Contains(spec.headPart))
                        return BoundsOf(Vertices(root, part)).center[handle] > all.center[handle];
                Debug.LogWarning($"Player: part '{spec.headPart}' not found in {spec.name}.");
            }

            int a = (handle + 1) % 3, b = (handle + 2) % 3;
            bool wider = Mathf.Max(high.size[a], high.size[b]) > Mathf.Max(low.size[a], low.size[b]);
            return spec.headIsNarrow ? !wider : wider;
        }

        // Mesh vertices under "from", in the space of the tool root.
        static List<Vector3> Vertices(Transform root, Transform from)
        {
            var points = new List<Vector3>();
            foreach (var filter in from.GetComponentsInChildren<MeshFilter>(true))
                foreach (var vertex in filter.sharedMesh.vertices)
                    points.Add(root.InverseTransformPoint(filter.transform.TransformPoint(vertex)));
            return points;
        }

        static Bounds BoundsOf(List<Vector3> points)
        {
            var bounds = new Bounds(points[0], Vector3.zero);
            foreach (var point in points) bounds.Encapsulate(point);
            return bounds;
        }

        static int LongestAxis(Vector3 size) =>
            size.x > size.y && size.x > size.z ? 0 : size.y > size.z ? 1 : 2;

        static Vector3 Axis(int index)
        {
            var axis = Vector3.zero;
            axis[index] = 1f;
            return axis;
        }
    }
}
