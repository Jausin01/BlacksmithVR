using System.Collections.Generic;
using UnityEngine;

namespace BlacksmithMap.Player
{
    // Aim an empty hand at a loose object far away: it floats, and the grip pulls it over.
    // Works like the distance grab of the Meta Interaction SDK: the target is chosen inside a wide cone
    // around where the hand points, helped by where the head looks, and it stays chosen until the hand
    // moves well away from it. Runs after the belt and the near pickup, so they have priority.
    [DefaultExecutionOrder(50)]
    public class HandPuller : MonoBehaviour
    {
        [SerializeField] float range = 5f;
        [Header("Choosing a target (degrees)")]
        [Tooltip("How far from where the hand points an object can be to get chosen.")]
        [SerializeField, Range(5f, 60f)] float handCone = 30f;
        [Tooltip("Once chosen, it stays chosen until the hand points this far away. Wider than the cone above.")]
        [SerializeField, Range(5f, 70f)] float keepCone = 42f;
        [Tooltip("The object must also be this close to where the head looks. Makes the floor easy to reach.")]
        [SerializeField, Range(10f, 90f)] float headCone = 50f;
        [Tooltip("0 picks what the hand points at. 1 picks what the head looks at.")]
        [SerializeField, Range(0f, 1f)] float gazeHelp = 0.3f;
        [Tooltip("A new object must stay the best one this long before it is chosen. Stops flicker in a pile.")]
        [SerializeField, Min(0f)] float selectDelay = 0.08f;
        [SerializeField] float groundBelowHead = 1f;              // lower than this counts as on the ground
        [Header("Marker")]
        [Tooltip("A small marker shown over the object the hand has chosen. Leave empty for none.")]
        [SerializeField] Transform markerPrefab;
        [SerializeField, Min(0f)] float markerHeight = 0.12f, markerSpin = 120f;
        [Tooltip("Size of the marker per metre of distance, so it looks the same size far and near.")]
        [SerializeField, Min(0.001f)] float markerSize = 0.02f;
        [Header("Pull")]
        [SerializeField] float lift = 0.06f, liftTime = 0.2f;
        [SerializeField] float flightTime = 0.3f, arcHeight = 0.25f;

        class Pull
        {
            public Transform marker;
            public Carryable target, candidate, flying;
            public float candidateTime;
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
                ShowMarker(hand, pull);
            }
        }

        // A spinning marker over the chosen object, kept the same size on screen.
        void ShowMarker(PlayerHand hand, Pull pull)
        {
            if (!markerPrefab) return;
            if (!pull.marker) pull.marker = Instantiate(markerPrefab);

            bool show = pull.target && !pull.flying;
            pull.marker.gameObject.SetActive(show);
            if (!show) return;

            Vector3 above = pull.target.Middle + Vector3.up * (markerHeight + lift);
            pull.marker.position = above;
            pull.marker.Rotate(Vector3.up, markerSpin * Time.deltaTime, Space.World);
            pull.marker.localScale = Vector3.one * (markerSize * Vector3.Distance(hand.transform.position, above));
        }

        void Aim(PlayerHand hand, Pull pull)
        {
            var found = hand.Held || hand.Carried ? null : Find(hand, pull);
            if (found != pull.target)
            {
                if (found != pull.candidate)
                {
                    pull.candidate = found;
                    pull.candidateTime = 0f;
                }
                pull.candidateTime += Time.deltaTime;
                if (!found || pull.candidateTime >= selectDelay) Select(hand, pull, found);
            }
            else pull.candidate = null;
            if (!pull.target) return;

            pull.time += Time.deltaTime;
            pull.target.Hover(lift * Mathf.Clamp01(pull.time / liftTime));
            if (hand.GripDown) Launch(hand, pull);
        }

        void Select(PlayerHand hand, Pull pull, Carryable found)
        {
            if (pull.target) pull.target.EndHover();
            pull.target = found;
            pull.candidate = null;
            pull.time = 0f;
            if (found) hand.Input.Vibrate(0.35f, 0.05f);
        }

        // The loose object best centred between where the hand points and where the head looks.
        Carryable Find(PlayerHand hand, Pull pull)
        {
            var head = Camera.main;
            if (!head) return null;

            Vector3 from = hand.transform.position;
            Vector3 aim = hand.Aim;
            Vector3 eye = head.transform.position;
            Vector3 gaze = head.transform.forward;
            Carryable best = null;
            float bestScore = float.MaxValue;

            foreach (var item in Carryable.Carryables)
            {
                if (item.IsHeld || !item.ByHand || TakenByOther(item, pull)) continue;

                Vector3 middle = item.Middle;
                if (!item.PullFromAnywhere && middle.y > head.transform.position.y - groundBelowHead) continue;
                if (Vector3.Distance(from, middle) > range) continue;
                if (item.DistanceTo(from) <= item.Reach) return null;   // near enough to just take it

                bool chosen = item == pull.target;
                float handAngle = Vector3.Angle(aim, middle - from);
                float headAngle = Vector3.Angle(gaze, middle - eye);
                if (handAngle > (chosen ? keepCone : handCone)) continue;
                if (headAngle > (chosen ? headCone * 1.2f : headCone)) continue;

                float score = Mathf.Lerp(handAngle, headAngle, gazeHelp);
                if (chosen) score -= 8f;   // the one already chosen has to be clearly beaten
                if (score >= bestScore || Hidden(eye, item)) continue;

                best = item;
                bestScore = score;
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
        void Fly(PlayerHand hand, Pull pull)
        {
            pull.time += Time.deltaTime / flightTime;
            float t = Mathf.Clamp01(pull.time);
            Vector3 middle = Vector3.Lerp(pull.from, hand.transform.position, t * t);
            middle.y += Mathf.Sin(t * Mathf.PI) * arcHeight;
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
