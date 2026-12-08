using System.Collections.Generic;
using UnityEngine;

namespace BlacksmithMap.Player
{
    // A loose object that can be carried. It waits still where it was placed, falls where it
    // is dropped and goes back to its place if it gets lost.
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public class Carryable : MonoBehaviour
    {
        const float LostBelow = 3f;   // metres under its place
        const float LostAway = 30f;

        static readonly List<Carryable> carryables = new List<Carryable>();
        public static IReadOnlyList<Carryable> Carryables => carryables;

        protected Rigidbody body;
        protected BoxCollider box;
        Transform homeParent;
        Vector3 homePosition;
        Dictionary<Transform, Vector3> rest;   // children places before hovering
        Quaternion homeRotation;

        public bool IsHeld { get; private set; }
        public virtual bool ByHand => true;   // an empty hand can take it
        public virtual float Reach => 0.08f;  // from the hand to its surface

        protected virtual void Awake()
        {
            body = GetComponent<Rigidbody>();
            box = GetComponent<BoxCollider>();
            body.isKinematic = true;
            body.maxDepenetrationVelocity = 0.5f;   // never shoots out of what it was pushed into

            homeParent = transform.parent;
            homePosition = transform.position;
            homeRotation = transform.rotation;
        }

        protected virtual void OnEnable() => carryables.Add(this);
        protected virtual void OnDisable() => carryables.Remove(this);

        public virtual bool PullFromAnywhere => false;   // otherwise only from the ground
        public Vector3 Middle => box.bounds.center;      // only valid while not carried

        // The looks float and shake while a hand aims at it; the physics stays where it is.
        public void Hover(float lift)
        {
            if (rest == null)
            {
                rest = new Dictionary<Transform, Vector3>();
                foreach (Transform child in transform) rest[child] = child.localPosition;
            }

            Vector3 offset = Vector3.up * lift + Random.insideUnitSphere * (lift * 0.08f);
            foreach (var child in rest)
                if (child.Key) child.Key.localPosition = child.Value + transform.InverseTransformVector(offset);
        }

        public void EndHover()
        {
            if (rest == null) return;
            foreach (var child in rest)
                if (child.Key) child.Key.localPosition = child.Value;
            rest = null;
        }

        public float DistanceTo(Vector3 point) => Vector3.Distance(point, box.ClosestPoint(point));

        public virtual void PickUp(Transform holder)
        {
            EndHover();
            IsHeld = true;
            body.interpolation = RigidbodyInterpolation.None;
            body.isKinematic = true;
            box.enabled = false;                    // must not push things while carried
            transform.SetParent(holder, true);
        }

        // Where it comes back to if it falls out of the world.
        protected void SetHome() => homePosition = transform.position;

        // Moves its place somewhere else, for things that are put back or pinned elsewhere.
        protected void SetHome(Vector3 position, Quaternion rotation)
        {
            homePosition = position;
            homeRotation = rotation;
        }

        // Lets it go with a push, as something that has just broken off.
        public void Toss(Vector3 velocity)
        {
            Fall();
            body.linearVelocity = velocity;
        }

        public virtual void Drop() => Fall();

        void Fall()
        {
            IsHeld = false;
            transform.SetParent(homeParent, true);
            box.enabled = true;
            body.isKinematic = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
        }

        void FixedUpdate()
        {
            if (IsHeld || body.isKinematic) return;
            if (body.position.y > homePosition.y - LostBelow &&
                Vector3.Distance(body.position, homePosition) < LostAway) return;

            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.None;
            transform.SetPositionAndRotation(homePosition, homeRotation);
        }
    }
}
