using BlacksmithMap.Crafting;
using BlacksmithMap.Forge;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace BlacksmithMap.Player
{
    // The teleport of the toolkit, but it refuses while a hand is inside solid geometry: from in there the
    // pointer lands on the other side of the wall and the player could leave the map.
    public class GuardedTeleportationProvider : TeleportationProvider
    {
        // Small on purpose: the hand has to be really inside something, not just resting against a station.
        const float HandRadius = 0.025f;

        readonly Collider[] found = new Collider[16];

        public override bool QueueTeleportRequest(TeleportRequest teleportRequest)
        {
            foreach (var hand in PlayerHand.All)
            {
                if (!HandInside(hand)) continue;
                hand.Input.Vibrate(0.8f, 0.15f);   // it did not work
                return false;
            }
            return base.QueueTeleportRequest(teleportRequest);
        }

        static bool IsWorkStation(Collider other)
        {
            return other.GetComponentInParent<AnvilForging>() || other.GetComponentInParent<SwordAssembly>()
                || other.GetComponentInParent<QuenchTub>() || other.GetComponentInParent<Smelter>()
                || other.GetComponentInParent<GripCarving>() || other.GetComponentInParent<Workpiece>();
        }

        bool HandInside(PlayerHand hand)
        {
            var rig = hand.GetComponentInParent<XROrigin>();
            int count = Physics.OverlapSphereNonAlloc(hand.transform.position, HandRadius, found,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                var other = found[i];
                if (rig && other.transform.IsChildOf(rig.transform)) continue;   // the player's own body
                if (other.GetComponentInParent<Carryable>() || other.GetComponentInParent<BeltTool>()) continue;
                if (IsWorkStation(other)) continue;   // anvil, forge and friends are worked on with the hands touching them
                Debug.Log("[Teleport] Blocked by '" + other.name + "' (" + other.transform.root.name + ")", other);
                return true;
            }
            return false;
        }
    }
}
