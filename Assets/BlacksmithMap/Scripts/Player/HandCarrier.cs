using System.Collections.Generic;
using UnityEngine;

namespace BlacksmithMap.Player
{
    // Empty hands pick up loose objects: hold the grip to carry, release to drop.
    public class HandCarrier : MonoBehaviour
    {
        readonly Dictionary<PlayerHand, Carryable> touching = new Dictionary<PlayerHand, Carryable>();

        void Update()
        {
            foreach (var hand in PlayerHand.All)
            {
                if (hand.Carried)
                {
                    if (!hand.Gripping) Release(hand);
                    continue;
                }
                if (hand.Held) continue;

                var near = Closest(hand.transform.position);
                touching.TryGetValue(hand, out var last);
                if (near && near != last) hand.Input.Vibrate(0.3f, 0.04f);
                touching[hand] = near;

                if (!near || !hand.GripDown) continue;
                near.PickUp(hand.transform);
                hand.Carried = near;
                hand.Input.Vibrate(0.6f, 0.08f);
            }
        }

        static void Release(PlayerHand hand)
        {
            hand.Carried.Drop();
            hand.Carried = null;
        }

        static Carryable Closest(Vector3 point)
        {
            Carryable best = null;
            float bestScore = 1f;   // below 1 is within reach
            foreach (var item in Carryable.Carryables)
            {
                if (item.IsHeld || !item.ByHand) continue;

                float score = item.DistanceTo(point) / item.Reach;
                if (score > bestScore) continue;
                best = item;
                bestScore = score;
            }
            return best;
        }
    }
}
