using BlacksmithMap.Forge;
using UnityEngine;

namespace BlacksmithMap.Rails
{
    // The mine cart that rides the whole map. Stand in it and press A (X on the left controller) to
    // get on. Push a thumbstick the way you look to go; the cart stops at every stop, and slows
    // down at a fork so you can push left or right. A gets you off while it is stopped.
    public class RailCart : MonoBehaviour
    {
        enum State { Stopped, Riding }

        [Tooltip("Found in the scene when empty.")]
        [SerializeField] RailNetwork network;
        [SerializeField] string startStop = "casa";
        [Tooltip("A head inside this box can get on the cart.")]
        [SerializeField] BoxCollider boardArea;

        [Header("Motion")]
        [SerializeField, Min(1f)] float maxSpeed = 6f;     // metres per second
        [SerializeField, Min(0.5f)] float acceleration = 2.5f;
        [SerializeField, Min(0.5f)] float braking = 3f;
        [SerializeField, Min(0.1f)] float creepSpeed = 0.7f;   // the slowest it rolls while stopping
        [Tooltip("How far before a fork the cart starts to slow down.")]
        [SerializeField, Min(1f)] float forkWarning = 14f;
        [SerializeField, Min(0.5f)] float forkSpeed = 3f;

        [Header("Look")]
        [Tooltip("The cart origin above the rail, from the cart placed in the map.")]
        [SerializeField] float heightAboveRail = 0.395f;
        [Tooltip("Turns the model so the rails run along its X axis.")]
        [SerializeField] float modelYaw = -90f;
        [SerializeField, Min(1f)] float turnSharpness = 8f;

        [Header("Rider")]
        [Tooltip("Where the player stands, above the cart origin.")]
        [SerializeField] float floorHeight = 0f;
        [SerializeField, Min(0.5f)] float getOffDistance = 1.4f;

        const float PushAt = 0.6f, NeutralAt = 0.3f;

        readonly RiderInput input = new RiderInput();
        RailTracker tracker;
        CartRider rider;
        ForgeReadout prompt;
        State state = State.Stopped;
        float speed;
        bool armed;                 // the stick must come back to the middle before it counts again
        Link? chosen;               // the branch picked for the next fork
        float chosenSide;           // -1 left, +1 right, 0 none (as the player sees it)

        void Awake()
        {
            rider = new CartRider(transform);
            prompt = new ForgeReadout(transform);
        }

        void Start()
        {
            if (!network) network = FindAnyObjectByType<RailNetwork>();
            if (!network) return;

            tracker = new RailTracker(network);
            var stop = network.FindStop(startStop);
            if (stop == null && network.Stops.Count > 0) stop = network.Stops[0];
            if (stop == null) return;

            tracker.PlaceAt(stop);
            UpdatePose(0f, true);
        }

        void Update()
        {
            if (tracker == null) return;

            input.Tick();
            bool inside = rider.Aboard || rider.IsInside(boardArea);

            if (state == State.Stopped) WaitAtStop(inside);
            else Drive(Time.deltaTime);

            UpdatePose(Time.deltaTime, false);
            UpdatePrompt(inside);
        }

        // At a stop the player gets on or off, and pushes the stick to leave.
        void WaitAtStop(bool inside)
        {
            if (input.Stick.sqrMagnitude < NeutralAt * NeutralAt) armed = true;

            if (!rider.Aboard)
            {
                if (inside && input.ButtonDown) rider.Board(floorHeight);
                return;
            }
            if (input.ButtonDown)
            {
                rider.GetOff(getOffDistance);
                return;
            }

            if (!armed || input.Stick.magnitude < PushAt || Mathf.Abs(input.Stick.y) < Mathf.Abs(input.Stick.x)) return;

            // Pushing forward goes the way the player is looking.
            int forward = Vector3.Dot(rider.HeadForward, tracker.Track) >= 0f ? 1 : -1;
            int direction = input.Stick.y > 0f ? forward : -forward;
            if (!tracker.CanGo(direction)) return;

            tracker.Direction = direction;
            chosen = null;
            chosenSide = 0f;
            speed = 0f;
            state = State.Riding;
        }

        void Drive(float deltaTime)
        {
            var stop = tracker.NextStop(out float stopLeft);
            float endLeft = tracker.RemainingToEnd;
            bool toStop = stop != null && stopLeft < endLeft;
            float left = toStop ? stopLeft : endLeft;

            var options = toStop ? null : tracker.Options();
            bool fork = options != null && options.Count > 1;
            bool deadEnd = options != null && options.Count == 0;
            if (fork) ReadChoice(options);

            float target = maxSpeed;
            if (fork && left < forkWarning) target = Mathf.Min(target, forkSpeed);

            // Slows down to stop exactly where it has to: at a stop, at the end, or at a fork nobody chose at.
            if (toStop || deadEnd || (fork && !chosen.HasValue))
                target = Mathf.Max(creepSpeed, Mathf.Min(target, Mathf.Sqrt(2f * braking * Mathf.Max(left, 0f))));

            speed = Mathf.MoveTowards(speed, target, (target > speed ? acceleration : braking) * deltaTime);
            float step = speed * deltaTime;
            if (step < left)
            {
                tracker.Move(step);
                return;
            }

            if (toStop)
            {
                tracker.Snap(stop);
                Halt();
            }
            else if (deadEnd)
            {
                tracker.Move(left);
                Halt();
            }
            else if (fork && !chosen.HasValue)
            {
                tracker.Move(left);   // waits at the fork until a side is chosen
                speed = 0f;
            }
            else
            {
                tracker.Take(fork ? chosen.Value : options[0]);
                chosen = null;
                chosenSide = 0f;
            }
        }

        // Left or right as the player sees it, so it still makes sense when looking backwards.
        void ReadChoice(System.Collections.Generic.List<Link> options)
        {
            Vector3 travel = tracker.Heading;
            float mirror = Vector3.Dot(rider.HeadForward, travel) < 0f ? -1f : 1f;
            float push = input.Stick.x * mirror;
            if (Mathf.Abs(input.Stick.x) < PushAt || Mathf.Abs(input.Stick.x) < Mathf.Abs(input.Stick.y)) return;

            Link? best = null;
            float bestSide = push > 0f ? float.MinValue : float.MaxValue;
            foreach (var link in options)
            {
                float side = Vector3.Cross(travel, link.Heading).y * mirror;   // positive: to the right
                if (push > 0f ? side > bestSide : side < bestSide)
                {
                    bestSide = side;
                    best = link;
                }
            }
            chosen = best;
            chosenSide = push > 0f ? 1f : -1f;
        }

        void Halt()
        {
            state = State.Stopped;
            speed = 0f;
            armed = false;
            chosen = null;
            chosenSide = 0f;
        }

        void UpdatePose(float deltaTime, bool snap)
        {
            transform.position = tracker.Position + Vector3.up * heightAboveRail;

            var wanted = Quaternion.LookRotation(tracker.Heading, Vector3.up) * Quaternion.Euler(0f, modelYaw, 0f);
            float step = snap ? 1f : 1f - Mathf.Exp(-turnSharpness * deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, wanted, step);
        }

        void UpdatePrompt(bool inside)
        {
            string text = null;
            if (!rider.Aboard)
            {
                if (state == State.Stopped && inside) text = "Ride  (A)";
            }
            else if (state == State.Stopped)
            {
                text = "Push a stick to go\nA to get off";
            }
            else if (tracker.NextStop(out float stopLeft) == null || stopLeft > tracker.RemainingToEnd)
            {
                var options = tracker.Options();
                if (options.Count > 1 && tracker.RemainingToEnd < forkWarning * 1.5f)
                    text = $"{(chosenSide < 0f ? "[ < Left ]" : "< Left")}      {(chosenSide > 0f ? "[ Right > ]" : "Right >")}";
            }

            if (text == null) prompt.Hide();
            else prompt.Show(transform.position + Vector3.up * 1.2f, text);
        }
    }
}
