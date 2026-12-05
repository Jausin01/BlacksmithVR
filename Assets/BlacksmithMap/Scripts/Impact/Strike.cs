using UnityEngine;

namespace BlacksmithMap.Impact
{
    public enum StrikeSurface { Metal, Stone, Wood }

    public enum ToolKind { Hammer, Pickaxe, Axe }

    // One blow of a tool on a target.
    public struct Strike
    {
        public ToolKind tool;
        public Vector3 point;
        public Vector3 normal;   // out of the surface
        public float power;      // 0 = the weakest that counts, 1 = full swing
    }
}
