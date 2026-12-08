using BlacksmithMap.Collect;
using BlacksmithMap.Impact;
using BlacksmithMap.Player;
using UnityEngine;

namespace BlacksmithMap.Forge
{
    // Fits parts on a finished blade: bring the guard to the tang, then the grip.
    [RequireComponent(typeof(Workpiece))]
    public class SwordAssembly : MonoBehaviour
    {
        [SerializeField] float snapDistance = 0.09f;
        [Tooltip("Size of a gem once set in the pommel, compared to the loose one.")]
        [SerializeField, Range(0.1f, 1f)] float gemScale = 0.4f;
        const float GuardAt = ForgePattern.TangLength, GripAt = 0.05f;   // metres from the tang end
        const float ShaftAt = ForgePattern.TangLength;                  // a shaft ends where the head begins

        public AudioClip click;

        Workpiece work;

        void Awake() => work = GetComponent<Workpiece>();

        void Update()
        {
            if (!work.IsFinished || work.Style.IsGuard) return;
            if (work.HasGrip) { TryGem(); return; }

            bool hafted = work.Style.Hafted;
            var needed = hafted ? PartKind.Shaft : work.HasGuard ? PartKind.Grip : PartKind.Guard;
            work.Socket(hafted ? ShaftAt : needed == PartKind.Guard ? GuardAt : GripAt, out var position, out var rotation);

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

        // A gem held at the pommel of a complete sword is set in it, one gem per sword.
        void TryGem()
        {
            if (work.Gem || work.Style.Hafted) return;   // gems go in the pommel of a sword
            work.Socket(0f, out var position, out var rotation);

            foreach (var item in Carryable.Carryables)
            {
                if (!item.IsHeld || !(item is Pickup gem) || !gem.item || !gem.item.isGem) continue;
                if (!Near(gem.transform.position, position)) continue;

                LeaveHand(gem);
                work.Gem = gem.item;
                var piece = gem.gameObject;
                DestroyImmediate(gem);
                piece.transform.localScale *= gemScale;
                Attach(piece, position, rotation);
                return;   // the list changed
            }
        }

        bool Near(Vector3 part, Vector3 socket) => Vector3.Distance(part, socket) <= snapDistance;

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
