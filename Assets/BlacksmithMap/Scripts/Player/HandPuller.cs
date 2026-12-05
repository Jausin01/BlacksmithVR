using System.Collections.Generic;
using UnityEngine;

namespace BlacksmithMap.Player
{
    // Aim an empty hand at a loose object far away: it floats, and the grip pulls it over.
    // Runs after the belt and the near pickup, so they have priority.
    [DefaultExecutionOrder(50)]
    public class HandPuller : MonoBehaviour
    {
        const float Range = 5f;
        const float AimAngle = 14f, KeepAngle = 20f;   // degrees; a target is a little sticky
        const float GroundBelowHead = 1f;              // lower than this counts as on the ground
        const float Lift = 0.06f, LiftTime = 0.2f;
        const float FlightTime = 0.3f, Arc = 0.25f;

        class Pull
        {
            public Carryable target, flying;
            public Vector3 from, offset;   // offset from the middle of the object to its origin
            public float time;
        }

        readonly Dictionary<PlayerHand, Pull> pulls = new Dictionary<PlayerHand, Pull>();

        void Update()
        {
            foreach (var hand in PlayerHand.All)
            {
                if (!pulls.TryGetValue(hand, out var pull)) pulls[hand] = pull = new Pull();

                if (pull.flying) Fly(hand, pull);
                else Aim(hand, pull);
            }
        }

        void Aim(PlayerHand hand, Pull pull)
        {
            var found = hand.Held || hand.Carried ? null : Find(hand, pull);
            if (found != pull.target)
            {
                if (pull.target) pull.target.EndHover();
                pull.target = found;
                pull.time = 0f;
                if (found) hand.Input.Vibrate(0.35f, 0.05f);
            }
            if (!pull.target) return;

            pull.time += Time.deltaTime;
            pull.target.Hover(Lift * Mathf.Clamp01(pull.time / LiftTime));
            if (hand.GripDown) Launch(hand, pull);
        }

        // The loose object closest to where the hand points.
        Carryable Find(PlayerHand hand, Pull pull)
        {
            var head = Camera.main;
            if (!head) return null;

            Vector3 from = hand.transform.position;
            Vector3 aim = hand.Aim;
            Carryable best = null;
            float bestAngle = float.MaxValue;

            foreach (var item in Carryable.Carryables)
            {
                if (item.IsHeld || !item.ByHand || TakenByOther(item, pull)) continue;

                Vector3 middle = item.Middle;
                if (!item.PullFromAnywhere && middle.y > head.transform.position.y - GroundBelowHead) continue;
                if (Vector3.Distance(from, middle) > Range) continue;
                if (item.DistanceTo(from) <= item.Reach) return null;   // near enough to just take it

                float angle = Vector3.Angle(aim, middle - from);
                if (angle > (item == pull.target ? KeepAngle : AimAngle) || angle >= bestAngle) continue;
                if (Hidden(head.transform.position, item)) continue;

                best = item;
                bestAngle = angle;
            }
            return best;
        }

        bool TakenByOther(Carryable item, Pull mine)
        {
            foreach (var other in pulls.Values)
                if (other != mine && other.target == item) return true;
            return false;
        }

        // Behind a wall or a rock.
        static bool Hidden(Vector3 eye, Carryable item)
        {
            Vector3 point = item.Middle + Vector3.up * 0.05f;
            return Physics.Linecast(eye, point, out var hit, Physics.DefaultRaycastLayers,
                       QueryTriggerInteraction.Ignore) &&
                   !hit.collider.transform.IsChildOf(item.transform) &&
                   Vector3.Distance(hit.point, point) > 0.35f;
        }

        static void Launch(PlayerHand hand, Pull pull)
        {
            var item = pull.target;
            pull.target = null;
            item.EndHover();

            pull.flying = item;
            pull.offset = item.transform.position - item.Middle;
            pull.from = item.Middle;
            pull.time = 0f;
            item.PickUp(null);   // no physics on the way
            hand.Input.Vibrate(0.5f, 0.05f);
        }

        // Comes in an arc. If the grip is already open on arrival, the near pickup lets it go.
        static void Fly(PlayerHand hand, Pull pull)
        {
            pull.time += Time.deltaTime / FlightTime;
            float t = Mathf.Clamp01(pull.time);
            Vector3 middle = Vector3.Lerp(pull.from, hand.transform.position, t * t);
            middle.y += Mathf.Sin(t * Mathf.PI) * Arc;
            pull.flying.transform.position = middle + pull.offset * (1f - t);
            if (t < 1f) return;

            var item = pull.flying;
            pull.flying = null;
            if (hand.Held || hand.Carried)
            {
                item.Toss(Vector3.zero);
                return;
            }
            item.PickUp(hand.transform);
            hand.Carried = item;
            hand.Input.Vibrate(0.7f, 0.08f);
        }
    }
}
