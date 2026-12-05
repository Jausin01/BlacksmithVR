using System.Collections.Generic;
using BlacksmithMap.Player;
using UnityEngine;

namespace BlacksmithMap.Forge
{
    // A metal bar that the tongs can carry. Once it is a finished blade, hands can too.
    public class Ingot : Carryable
    {
        const float PastJaws = 0.06f;      // how far its near end reaches back, held by one end
        const float BehindJaws = 0.03f;    // when held across

        static readonly List<Ingot> all = new List<Ingot>();
        public static IReadOnlyList<Ingot> All => all;

        Renderer view;
        Workpiece work;

        public Vector3 Centre => transform.TransformPoint(box.center);
        public Bounds Bounds => view.bounds;   // world space, also valid while carried
        public override bool ByHand => work && work.IsFinished;

        protected override void Awake()
        {
            base.Awake();
            view = GetComponentInChildren<Renderer>();
            work = GetComponent<Workpiece>();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            all.Add(this);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            all.Remove(this);
        }

        // Direction of its long side in the world, as long as the piece itself.
        public Vector3 Spine
        {
            get
            {
                Vector3 size = Vector3.Scale(box.size, transform.lossyScale);
                int longest = LongestSide(size);
                return transform.TransformDirection(Axis(longest)) * size[longest];
            }
        }

        static int LongestSide(Vector3 size) => size.x > size.y && size.x > size.z ? 0 : size.y > size.z ? 1 : 2;

        // Turns to the nearest way the jaws can clamp it, by one end or across.
        // jaws is in the space of the tongs. Returns the width between the jaws.
        public float Grab(Transform tongs, Vector3 jaws)
        {
            PickUp(tongs);

            Vector3 size = Vector3.Scale(box.size, transform.lossyScale);
            int longest = LongestSide(size);
            int a = (longest + 1) % 3, b = (longest + 2) % 3;

            Vector3 length = InTongs(tongs, longest);
            bool byTheEnd = Mathf.Abs(length.z) >= Mathf.Abs(length.x);
            Vector3 newLength = byTheEnd
                ? Vector3.forward * Mathf.Sign(length.z)
                : Vector3.right * Mathf.Sign(length.x);

            // The jaws close along Y: clamp the side that already faces them most.
            int pressed = Mathf.Abs(InTongs(tongs, a).y) >= Mathf.Abs(InTongs(tongs, b).y) ? a : b;
            Vector3 newPressed = Vector3.up * Mathf.Sign(InTongs(tongs, pressed).y);

            transform.rotation = tongs.rotation * Quaternion.LookRotation(newLength, newPressed) *
                                 Quaternion.Inverse(Quaternion.LookRotation(Axis(longest), Axis(pressed)));

            float ahead = Mathf.Max(0f, size[longest] * 0.5f - PastJaws);
            Vector3 place = jaws + Vector3.forward * (byTheEnd ? ahead : -BehindJaws);
            transform.position += tongs.TransformPoint(place) - Centre;
            return size[pressed];
        }

        // One of its own axes, seen from the tongs.
        Vector3 InTongs(Transform tongs, int axis) =>
            tongs.InverseTransformDirection(transform.TransformDirection(Axis(axis)));

        static Vector3 Axis(int index)
        {
            var axis = Vector3.zero;
            axis[index] = 1f;
            return axis;
        }

        // A carried piece only collides where it can be hammered.
        public void SetSolid(bool solid)
        {
            if (IsHeld) box.enabled = solid;
        }
    }
}
