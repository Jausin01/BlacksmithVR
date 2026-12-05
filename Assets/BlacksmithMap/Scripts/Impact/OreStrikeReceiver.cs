using UnityEngine;

namespace BlacksmithMap.Impact
{
    // Passes pickaxe blows on to an ore node.
    [RequireComponent(typeof(OreNode), typeof(StrikeTarget))]
    public class OreStrikeReceiver : MonoBehaviour
    {
        const int PickaxeLevel = 1;   // until tool upgrades exist

        OreNode node;
        StrikeTarget target;

        void Awake()
        {
            node = GetComponent<OreNode>();
            target = GetComponent<StrikeTarget>();
            target.Struck += OnStruck;
        }

        void OnDestroy() => target.Struck -= OnStruck;

        void OnStruck(Strike strike)
        {
            if (strike.tool == ToolKind.Pickaxe) node.TryHit(PickaxeLevel);
        }
    }
}
