using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace BlacksmithMap.Editor
{
    // Applies the collider rule of a group to an object and its children.
    public static class MapColliders
    {
        public const string Walk = "walk";
        public const string Solid = "solid";
        public const string Decor = "decor";

        public static void Apply(GameObject target, string group)
        {
            if (group == Decor)
            {
                foreach (var existing in target.GetComponentsInChildren<Collider>(true))
                    existing.enabled = false;
                return;
            }

            foreach (var filter in target.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.TryGetComponent<Collider>(out _))
                    filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            }

            if (group == Walk)
                AddTeleportArea(target);
        }

        public static void AddTeleportArea(GameObject target)
        {
            var area = target.AddComponent<TeleportationArea>();
            int teleportMask = InteractionLayerMask.GetMask("Teleport");
            if (teleportMask != 0)
                area.interactionLayers = teleportMask;
        }
    }
}
