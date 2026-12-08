using System.Collections.Generic;
using UnityEngine;

namespace BlacksmithMap.Collect
{
    // A work place where a material stays when let go, instead of going to the inventory.
    // Add a BoxCollider (Is Trigger) to the object and place it over the work surface.
    public class DropZone : MonoBehaviour
    {
        [SerializeField] BoxCollider box;

        static readonly List<DropZone> all = new List<DropZone>();

        public Bounds Area => box.bounds;

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public static bool Covers(Vector3 point)
        {
            foreach (var zone in all)
                if (zone.Area.Contains(point)) return true;
            return false;
        }
    }
}
