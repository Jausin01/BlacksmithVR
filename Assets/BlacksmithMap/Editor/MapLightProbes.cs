using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace BlacksmithMap.Editor
{
    // Fills the walkable area with light probes, used by small props, hands and items.
    public static class MapLightProbes
    {
        const string RootName = "LightProbes";
        const float Spacing = 4f;
        const float RayStart = 2.5f;   // below the mine ceiling
        const float Clearance = 0.15f;
        static readonly float[] Heights = { 0.4f, 2f };

        public static int Build(Transform map)
        {
            var old = map.Find(RootName);
            if (old) Object.DestroyImmediate(old.gameObject);

            Physics.SyncTransforms();
            var positions = Sample(WalkBounds(map));

            var group = new GameObject(RootName).AddComponent<LightProbeGroup>();
            group.transform.SetParent(map);
            group.probePositions = positions.ToArray();
            return positions.Count;
        }

        static Bounds WalkBounds(Transform map)
        {
            var bounds = new Bounds();
            bool first = true;
            foreach (var area in map.GetComponentsInChildren<TeleportationArea>())
                foreach (var collider in area.GetComponentsInChildren<Collider>())
                {
                    if (first) bounds = collider.bounds;
                    else bounds.Encapsulate(collider.bounds);
                    first = false;
                }
            return bounds;
        }

        static List<Vector3> Sample(Bounds bounds)
        {
            var positions = new List<Vector3>();
            for (float x = bounds.min.x; x <= bounds.max.x; x += Spacing)
                for (float z = bounds.min.z; z <= bounds.max.z; z += Spacing)
                {
                    var origin = new Vector3(x, RayStart, z);
                    if (!Physics.Raycast(origin, Vector3.down, out var hit, 20f, ~0, QueryTriggerInteraction.Ignore) ||
                        !hit.collider.GetComponentInParent<TeleportationArea>())
                        continue;

                    foreach (float height in Heights)
                    {
                        var point = hit.point + Vector3.up * height;
                        if (!Physics.CheckSphere(point, Clearance, ~0, QueryTriggerInteraction.Ignore))
                            positions.Add(point);
                    }
                }
            return positions;
        }
    }
}
