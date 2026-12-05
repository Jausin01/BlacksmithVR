using BlacksmithMap.Player;
using UnityEngine;

namespace BlacksmithMap.Forge
{
    // The tongs rest open and close with the trigger. Hold it to carry an ingot;
    // releasing it opens the jaws and drops the ingot.
    [RequireComponent(typeof(BeltTool))]
    public class TongsGrip : MonoBehaviour
    {
        const float Reach = 0.07f;   // from the jaws to the surface of the ingot
        const float LetGoAt = 0.4f;  // trigger value
        const float OpenAngle = 14f;

        public Vector3 jaws;         // in the space of the tool
        public TongsJaws model;

        BeltTool tool;
        Ingot held, near;
        float heldWidth;             // of the side the jaws are pressing

        void Awake()
        {
            tool = GetComponent<BeltTool>();
            tool.Used += Close;
            tool.Released += Open;   // letting go of the tongs drops the ingot
        }

        void OnDestroy()
        {
            tool.Used -= Close;
            tool.Released -= Open;
        }

        PlayerHand Hand => transform.parent ? transform.parent.GetComponent<PlayerHand>() : null;

        void Update()
        {
            var hand = Hand;
            if (held && (!hand || hand.Input.Trigger < LetGoAt)) Open();
            Animate(hand);

            // One pulse when an ingot comes within reach.
            if (!hand || held)
            {
                near = null;
                return;
            }

            var found = Closest();
            if (found && found != near) hand.Input.Vibrate(0.3f, 0.04f);
            near = found;
        }

        // Empty jaws follow the trigger; with an ingot they stop at its sides.
        void Animate(PlayerHand hand)
        {
            if (!model) return;

            float squeeze = hand ? hand.Input.Trigger : 0f;
            model.MoveTowards(held
                ? model.AngleFor(heldWidth)
                : Mathf.Lerp(OpenAngle, model.AngleFor(0f), squeeze));
        }

        void Close()
        {
            if (held) return;

            held = Closest();
            if (!held) return;

            heldWidth = held.Grab(transform, jaws);
            if (Hand) Hand.Input.Vibrate(0.5f, 0.06f);
        }

        void Open()
        {
            if (!held) return;
            held.Drop();
            held = null;
        }

        Ingot Closest()
        {
            Ingot best = null;
            float bestDistance = Reach;
            Vector3 point = transform.TransformPoint(jaws);
            foreach (var ingot in Ingot.All)
            {
                if (ingot.IsHeld) continue;

                float distance = ingot.DistanceTo(point);
                if (distance > bestDistance) continue;

                // The jaws can be inside two touching bars: prefer the nearest centre.
                if (best && distance == bestDistance &&
                    (ingot.Centre - point).sqrMagnitude > (best.Centre - point).sqrMagnitude) continue;

                best = ingot;
                bestDistance = distance;
            }
            return best;
        }
    }
}
