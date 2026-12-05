using BlacksmithMap.Impact;
using BlacksmithMap.Player;
using UnityEngine;

namespace BlacksmithMap.Forge
{
    // Fits parts on a finished blade: bring the guard to the tang, then the grip.
    [RequireComponent(typeof(Workpiece))]
    public class SwordAssembly : MonoBehaviour
    {
        const float SnapDistance = 0.09f;
        const float GuardAt = ForgePattern.TangLength, GripAt = 0.05f;   // metres from the tang end

        public AudioClip click;

        Workpiece work;

        void Awake() => work = GetComponent<Workpiece>();

        void Update()
        {
            if (!work.IsFinished || work.HasGrip || work.Style.IsGuard) return;

            var needed = work.HasGuard ? PartKind.Grip : PartKind.Guard;
            work.Socket(needed == PartKind.Guard ? GuardAt : GripAt, out var position, out var rotation);

            foreach (var item in Carryable.Carryables)
            {
                if (!item.IsHeld || item == work.Ingot) continue;

                if (item is SwordPart part && part.kind == needed && Near(part.transform.position, position))
                {
                    Fit(part, position, rotation);
                    return;   // the list changed
                }
                if (needed == PartKind.Guard && item is Ingot bar && Near(bar.Centre, position) &&
                    bar.TryGetComponent<Workpiece>(out var guard) && guard.IsFinished && guard.Style.IsGuard)
                {
                    FitForged(guard, position, rotation);
                    return;
                }
            }
        }

        static bool Near(Vector3 part, Vector3 socket) => Vector3.Distance(part, socket) <= SnapDistance;

        // The part stops being a loose object and becomes a piece of the sword.
        void Fit(SwordPart part, Vector3 position, Quaternion rotation)
        {
            LeaveHand(part);

            if (part.kind == PartKind.Guard) work.HasGuard = true;
            else work.HasGrip = true;

            var piece = part.gameObject;
            DestroyImmediate(part);                                  // first: it requires the others
            Attach(piece, position, rotation);
        }

        // A guard forged on the anvil, held by hand or by the tongs.
        void FitForged(Workpiece guard, Vector3 socket, Quaternion sword)
        {
            guard.GuardPose(socket, sword, out var position, out var rotation);
            LeaveHand(guard.Ingot);
            work.HasGuard = true;

            // Components that require others go first. MetalHeat stays, to keep cooling.
            var piece = guard.gameObject;
            if (piece.TryGetComponent<SwordAssembly>(out var assembly)) DestroyImmediate(assembly);
            var ingot = guard.Ingot;
            DestroyImmediate(guard);
            DestroyImmediate(ingot);
            if (piece.TryGetComponent<StrikeTarget>(out var target)) DestroyImmediate(target);
            Attach(piece, position, rotation);
        }

        static void LeaveHand(Carryable item)
        {
            var hand = item.GetComponentInParent<PlayerHand>();
            if (!hand) return;

            if (hand.Carried == item) hand.Carried = null;
            hand.Input.Vibrate(0.8f, 0.1f);
        }

        void Attach(GameObject piece, Vector3 position, Quaternion rotation)
        {
            DestroyImmediate(piece.GetComponent<Rigidbody>());
            DestroyImmediate(piece.GetComponent<BoxCollider>());

            piece.transform.SetPositionAndRotation(position, rotation);
            piece.transform.SetParent(transform, true);
            if (click) AudioSource.PlayClipAtPoint(click, position);
        }
    }
}
