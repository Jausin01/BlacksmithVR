using System;
using UnityEngine;

namespace BlacksmithMap.Player
{
    // A tool that belongs to a slot on the body. Its origin is the grip point, +Z runs towards
    // the head and -Y is the side that strikes. It can be held, thrown, and always comes back.
    // It is invisible while it waits in its slot.
    public class BeltTool : MonoBehaviour
    {
        [SerializeField] float snapSpeed = 14f;
        [SerializeField] float throwSpeed = 1.2f;    // slower releases go straight back to the belt
        [SerializeField] float flightTime = 0.6f;
        [SerializeField] float returnTime = 0.3f;

        [Header("Shape (metres)")]
        public float headDistance = 0.28f;   // grip point to the far end
        public float buttDistance = 0.08f;   // grip point to the near end
        public float handleRadius = 0.02f;

        [Header("Pose while held")]
        public Vector3 heldAngles;           // rotation relative to the fist
        [Range(0, 1)] public float thumbCurl = 0.55f;
        [Range(0, 1)] public float indexCurl = 0.65f;
        [Range(0, 1)] public float fingerCurl = 0.65f;

        public event Action Taken;
        public event Action Released;
        public event Action Used;            // trigger pressed while held

        enum State { Attached, Flying, Returning }

        State state;
        Transform home;
        Quaternion attachedRotation = Quaternion.identity;
        Vector3 velocity, spinAxis, returnPosition;
        Quaternion returnRotation;
        float spinSpeed, timer;
        ToolAppearance appearance;

        public bool IsStowed { get; private set; }   // waiting in its slot, out of sight

        public void SetHome(Transform slot)
        {
            home = slot;
            transform.SetParent(slot, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            appearance = new ToolAppearance(transform);
            Stow();
        }

        public void Take(Transform hand)
        {
            bool fromSlot = IsStowed;
            IsStowed = false;
            Attach(hand, Quaternion.Euler(heldAngles));

            // A stowed tool appears already in the hand; a visible one glides into it.
            if (fromSlot)
            {
                transform.localPosition = Vector3.zero;
                transform.localRotation = attachedRotation;
                appearance.Appear();
            }
            Taken?.Invoke();
        }

        // velocity in metres per second, spin in degrees per second, both in world space.
        public void Release(Vector3 throwVelocity, Vector3 spin)
        {
            Released?.Invoke();
            if (throwVelocity.magnitude < throwSpeed)
            {
                Attach(home, Quaternion.identity);
                return;
            }

            transform.SetParent(null, true);
            state = State.Flying;
            velocity = throwVelocity;
            spinSpeed = spin.magnitude;
            spinAxis = spinSpeed > 0f ? spin / spinSpeed : Vector3.right;
            timer = 0f;
        }

        public void Use() => Used?.Invoke();

        // Call after the model of the tool was replaced.
        public void RefreshLook() => appearance?.Refresh();

        // Distance from a point to the closest part of the tool, so any part of it can be grabbed.
        public float DistanceTo(Vector3 point)
        {
            Vector3 butt = transform.position - transform.forward * buttDistance;
            Vector3 line = transform.forward * (buttDistance + headDistance);
            float t = Mathf.Clamp01(Vector3.Dot(point - butt, line) / line.sqrMagnitude);
            return Vector3.Distance(point, butt + line * t);
        }

        // Changes parent now and glides into place over the next frames.
        void Attach(Transform parent, Quaternion rotation)
        {
            transform.SetParent(parent, true);
            attachedRotation = rotation;
            state = State.Attached;
        }

        void Stow()
        {
            IsStowed = true;
            appearance.Hide();
        }

        void LateUpdate()
        {
            appearance?.Tick(Time.deltaTime);

            if (state == State.Flying) Fly();
            else if (state == State.Returning) ComeBack();
            else if (home) Settle();
        }

        void Settle()
        {
            float step = 1f - Mathf.Exp(-snapSpeed * Time.deltaTime);
            if (transform.localPosition.sqrMagnitude < 0.0004f) step = 1f;   // close enough: lock on

            transform.localPosition = Vector3.Lerp(transform.localPosition, Vector3.zero, step);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, attachedRotation, step);

            if (!IsStowed && transform.parent == home && transform.localPosition == Vector3.zero) Stow();
        }

        // No physics on purpose: the tool cannot get stuck or lost.
        void Fly()
        {
            velocity += Physics.gravity * Time.deltaTime;
            transform.position += velocity * Time.deltaTime;

            Vector3 middle = transform.position + transform.forward * (headDistance * 0.5f);
            transform.RotateAround(middle, spinAxis, spinSpeed * Time.deltaTime);

            timer += Time.deltaTime;
            if (timer < flightTime) return;

            state = State.Returning;
            returnPosition = transform.position;
            returnRotation = transform.rotation;
            timer = 0f;
        }

        // Flies to wherever the slot is now, so it also reaches a player who is walking.
        void ComeBack()
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / returnTime);
            transform.position = Vector3.Lerp(returnPosition, home.position, t * t);
            transform.rotation = Quaternion.Slerp(returnRotation, home.rotation, t);

            if (t >= 1f) Attach(home, Quaternion.identity);
        }
    }
}
