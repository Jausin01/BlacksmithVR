using System;
using BlacksmithMap.Player;
using UnityEngine;

namespace BlacksmithMap.Impact
{
    // A part of a tool that can hit: where it is and which way it must be moving.
    [Serializable]
    public struct StrikeFace
    {
        public Vector3 point;       // in the space of the tool
        public Vector3 direction;
    }

    // Detects blows while the tool is held. Only a fast swing with a striking face counts.
    // Runs after the tool has been placed in the hand.
    [DefaultExecutionOrder(100)]
    public class ToolStriker : MonoBehaviour
    {
        const float MinSpeed = 0.9f, FullSpeed = 3.5f;   // metres per second
        const float Radius = 0.025f;
        const float BackOff = 0.04f;                     // start the sweep a little earlier
        const float Alignment = 0.35f;                   // how straight the blow must be
        const float RearmDistance = 0.06f;               // lift this far before the next blow
        const float SettleTime = 0.2f;                   // ignore the motion of taking the tool

        public ToolKind kind;
        public StrikeFace[] faces;
        public Transform model;

        readonly RaycastHit[] hits = new RaycastHit[8];
        Vector3[] last;                // face positions in tracking space, so walking does not count
        ToolRecoil recoil;
        PlayerHand hand;
        Vector3 hitPoint, hitNormal;
        int hitFace = -1;              // -1 when ready for the next blow
        float held;

        void Awake()
        {
            last = new Vector3[faces.Length];
            recoil = new ToolRecoil(transform, model);
        }

        void LateUpdate()
        {
            var holder = transform.parent ? transform.parent.GetComponent<PlayerHand>() : null;
            if (holder != hand)
            {
                hand = holder;
                held = 0f;
                hitFace = -1;
                recoil.Release();
            }
            if (!hand || Time.deltaTime <= 0f) return;

            var space = hand.transform.parent;
            held += Time.deltaTime;

            for (int i = 0; i < faces.Length; i++)
            {
                Vector3 now = transform.TransformPoint(faces[i].point);
                Vector3 movement = now - space.TransformPoint(last[i]);
                last[i] = space.InverseTransformPoint(now);

                if (held < SettleTime) continue;
                if (hitFace == i) Rearm(now);
                else if (hitFace < 0) TryStrike(i, now, movement);
            }
            recoil.Tick(Time.deltaTime);
        }

        void Rearm(Vector3 now)
        {
            if (Vector3.Dot(now - hitPoint, hitNormal) > RearmDistance || Vector3.Distance(now, hitPoint) > 0.25f)
                hitFace = -1;
        }

        void TryStrike(int index, Vector3 now, Vector3 movement)
        {
            float distance = movement.magnitude;
            float speed = distance / Time.deltaTime;
            if (speed < MinSpeed) return;

            Vector3 direction = movement / distance;
            if (Vector3.Dot(direction, transform.TransformDirection(faces[index].direction)) < Alignment) return;

            if (!Sweep(now - movement - direction * BackOff, direction, distance + BackOff,
                    out var hit, out var target)) return;

            hitFace = index;
            hitPoint = hit.point;
            hitNormal = hit.normal;

            float power = Mathf.InverseLerp(MinSpeed, FullSpeed, speed);
            target.Receive(new Strike { tool = kind, point = hit.point, normal = hit.normal, power = power });
            hand.Input.Vibrate(Mathf.Lerp(0.35f, 1f, power), Mathf.Lerp(0.04f, 0.12f, power));
            recoil.Hit(faces[index].point, hit.point, hit.normal);
        }

        // Nearest target along the path of the face. Other colliders are ignored.
        bool Sweep(Vector3 start, Vector3 direction, float length, out RaycastHit best, out StrikeTarget target)
        {
            best = default;
            target = null;
            int count = Physics.SphereCastNonAlloc(start, Radius, direction, hits, length,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.distance <= 0f || Vector3.Dot(direction, -hit.normal) < Alignment) continue;
                if (target && hit.distance >= best.distance) continue;

                var found = hit.collider.GetComponentInParent<StrikeTarget>();
                if (!found) continue;

                best = hit;
                target = found;
            }
            return target;
        }
    }
}
