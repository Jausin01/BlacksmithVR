using System.Collections.Generic;
using UnityEngine;

namespace BlacksmithMap.Collect
{
    // A work place where a material stays when let go, instead of going to the inventory.
    public class DropZone : MonoBehaviour
    {
        public Bounds area;   // world space

        static readonly List<DropZone> all = new List<DropZone>();

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public static bool Covers(Vector3 point)
        {
            foreach (var zone in all)
                if (zone.area.Contains(point)) return true;
            return false;
        }
    }
}
