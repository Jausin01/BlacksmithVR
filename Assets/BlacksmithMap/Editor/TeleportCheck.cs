using System.Collections.Generic;
using BlacksmithMap.Forge;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace BlacksmithMap.Editor
{
    // Finds out why the player cannot teleport somewhere. It drops a ray from above on a grid around the
    // forge, the way the teleport arc lands, and lists what is hit first: a floor that is not a
    // teleport area (nothing happens there), or an object standing in the way.
    public static class TeleportCheck
    {
        const float Half = 7f, Step = 0.5f, StartHeight = 4f;

        class Spot
        {
            public Collider collider;
            public int count;
            public Vector3 first;
        }

        [MenuItem("Blacksmith/Check Teleport Around Forge")]
        static void Run()
        {
            var fire = Object.FindAnyObjectByType<ForgeFire>();
            if (!fire) { Debug.LogError("Teleport check: no ForgeFire in the scene."); return; }

            var centre = fire.transform.position;
            var found = new Dictionary<Collider, Spot>();
            int cells = 0;

            for (float x = -Half; x <= Half; x += Step)
            for (float z = -Half; z <= Half; z += Step)
            {
                var from = new Vector3(centre.x + x, centre.y + StartHeight, centre.z + z);
                if (!Physics.Raycast(from, Vector3.down, out var hit, StartHeight + 3f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;

                cells++;
                if (!found.TryGetValue(hit.collider, out var spot))
                    found[hit.collider] = spot = new Spot { collider = hit.collider, first = hit.point };
                spot.count++;
            }

            int blocked = 0;
            foreach (var spot in found.Values)
            {
                var area = spot.collider.GetComponentInParent<TeleportationArea>();
                bool walkable = area && area.enabled;
                if (walkable) continue;

                blocked += spot.count;
                Debug.LogWarning($"Teleport check: '{Path(spot.collider.transform)}' is hit from above in {spot.count} spots " +
                    $"(first at {spot.first:0.0}, {spot.first.y:0.00} high) and is NOT a teleport area" +
                    (spot.collider.isTrigger ? " (trigger)" : "") + ".", spot.collider);
            }

            Debug.Log($"Teleport check around the forge: {cells} spots hit something, {blocked} of them are not a teleport area. " +
                "Click each warning to select the object.");
        }

        static string Path(Transform transform)
        {
            string path = transform.name;
            for (int i = 0; i < 4 && transform.parent; i++)
            {
                transform = transform.parent;
                path = transform.name + "/" + path;
            }
            return path;
        }
    }
}
