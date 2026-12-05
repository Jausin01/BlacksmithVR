using Unity.XR.CoreUtils;
using UnityEngine;

namespace BlacksmithMap.Player
{
    // Keeps the head outside solid geometry by pushing the whole rig back, like a real wall.
    // The view is never faded or blurred. Runs after head tracking has moved the camera.
    [DefaultExecutionOrder(1000)]
    public class HeadBlocker : MonoBehaviour
    {
        const float Radius = 0.18f;        // how close the eyes can get to a surface
        const float Skin = 0.01f;
        const float TeleportJump = 0.6f;   // a bigger step in one frame is a teleport or recenter
        const int SlidePasses = 3;

        readonly RaycastHit[] hits = new RaycastHit[16];
        XROrigin rig;
        Vector3 safe;                      // last head position that was outside geometry
        bool hasSafe;

        void Awake() => rig = GetComponent<XROrigin>();

        void LateUpdate()
        {
            Vector3 head = rig.Camera.transform.position;
            if (!hasSafe || (head - safe).sqrMagnitude > TeleportJump * TeleportJump)
            {
                safe = head;
                hasSafe = true;
                return;
            }

            Vector3 allowed = Resolve(safe, head);
            Vector3 push = allowed - head;
            push.y = 0f;                   // never move the floor up or down
            safe = allowed;

            if (push.sqrMagnitude < 1e-8f) return;
            rig.transform.position += push;
            Physics.SyncTransforms();      // so the CharacterController sees the new position
        }

        // Moves from the safe point towards the head, sliding along whatever is in the way.
        Vector3 Resolve(Vector3 from, Vector3 to)
        {
            bool backfaces = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;   // one sided meshes must block from both sides

            for (int pass = 0; pass < SlidePasses; pass++)
            {
                Vector3 move = to - from;
                float length = move.magnitude;
                if (length < 1e-5f) break;

                Vector3 direction = move / length;
                if (!FindBlock(from, direction, length, out float free, out Vector3 normal))
                {
                    from = to;
                    break;
                }

                from += direction * free;
                to = from + Vector3.ProjectOnPlane(move - direction * free, normal);
            }

            Physics.queriesHitBackfaces = backfaces;
            return from;
        }

        // The sphere gives the head its size; the ray still works when the sphere already touches a wall.
        bool FindBlock(Vector3 from, Vector3 direction, float length, out float free, out Vector3 normal)
        {
            free = float.MaxValue;
            normal = Vector3.zero;

            int count = Physics.SphereCastNonAlloc(from, Radius, direction, hits, length + Skin,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Nearest(count, Skin, ref free, ref normal);

            count = Physics.RaycastNonAlloc(from, direction, hits, length + Radius,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Nearest(count, Radius, ref free, ref normal);

            return free < float.MaxValue;
        }

        void Nearest(int count, float margin, ref float free, ref Vector3 normal)
        {
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.distance <= 0f || hit.collider.transform.IsChildOf(rig.transform)) continue;

                float distance = Mathf.Max(hit.distance - margin, 0f);
                if (distance >= free) continue;
                free = distance;
                normal = hit.normal;
            }
        }
    }
}
