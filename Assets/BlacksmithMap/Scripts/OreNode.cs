using UnityEngine;
using UnityEngine.Events;

namespace BlacksmithMap
{
    // New ores go at the end: the scene stores these as numbers.
    public enum OreType { Iron, Copper, Silver, Gold, Ruby, Sapphire, Cobalt, Jade }

    // One mineable rock. The pickaxe script calls TryHit on impact.
    public class OreNode : MonoBehaviour
    {
        [SerializeField] OreType oreType;
        [SerializeField, Min(1)] int requiredPickaxeLevel = 1;
        [SerializeField, Min(1)] int hitsToBreak = 4;

        public UnityEvent onHit;       // chips and sound
        public UnityEvent onBlocked;   // sparks and dull clank: pickaxe too weak
        public UnityEvent onBroken;    // spawn the ore here

        int hits;

        public bool IsMined { get; private set; }
        public OreType Type => oreType;
        public int RequiredPickaxeLevel => requiredPickaxeLevel;

        // Used by the map builder.
        public void Configure(OreType type, int level)
        {
            oreType = type;
            requiredPickaxeLevel = level;
        }

        // A new day: the rock has its ore again.
        public void Restore()
        {
            hits = 0;
            IsMined = false;
        }

        // Returns true when the hit counted.
        public bool TryHit(int pickaxeLevel)
        {
            if (IsMined) return false;

            if (pickaxeLevel < requiredPickaxeLevel)
            {
                onBlocked?.Invoke();
                return false;
            }

            onHit?.Invoke();
            if (++hits >= hitsToBreak)
            {
                hits = 0;
                IsMined = true;      // the rock stays, without its ore
                onBroken?.Invoke();
            }
            return true;
        }
    }
}
