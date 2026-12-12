using BlacksmithMap.Guide;
using System.Collections.Generic;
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
        const float GemGap = 0.004f;
        const float GuardAt = ForgePattern.TangLength, GripAt = 0.05f;   // metres from the tang end
        const float ShaftAt = ForgePattern.TangLength;                  // a shaft ends where the head begins

        public AudioClip click;

        Workpiece work;
        bool restoring;   // a saved game is being put back: no click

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
            work.Socket(0f, out var position, out _);

            foreach (var item in Carryable.Carryables)
            {
                if (!item.IsHeld || !(item is Pickup gem) || !gem.item || !gem.item.isGem) continue;
                if (!Near(gem.transform.position, position)) continue;

                SetGem(gem);
                return;   // the list changed
            }
        }

        void SetGem(Pickup gem)
        {
            LeaveHand(gem);
            work.Gem = gem.item;
            var piece = gem.gameObject;
            DestroyImmediate(gem);
            piece.transform.localScale *= gemScale;

            work.Socket(0f, out var end, out var rotation);
            piece.transform.rotation = rotation;   // so its size along the sword can be measured
            Attach(piece, GemPosition(piece, end, rotation * Vector3.forward), rotation);
        }

        // The gem sits right behind the last part of the sword, touching it and not inside it.
        Vector3 GemPosition(GameObject gem, Vector3 end, Vector3 forward)
        {
            float back = 0f;   // how far the sword reaches behind the end of the tang (negative)
            foreach (var renderer in GetComponentsInChildren<Renderer>())
                foreach (var corner in Corners(renderer.bounds))
                    back = Mathf.Min(back, Vector3.Dot(corner - end, forward));

            // Half the gem's length along the sword.
            float half = 0f;
            foreach (var renderer in gem.GetComponentsInChildren<Renderer>())
            {
                var extents = renderer.bounds.extents;
                half = Mathf.Max(half, Mathf.Abs(forward.x) * extents.x + Mathf.Abs(forward.y) * extents.y +
                                       Mathf.Abs(forward.z) * extents.z);
            }

            // The gem's own middle may not be its pivot: use the offset between them.
            var centre = Vector3.zero;
            var gemRenderers = gem.GetComponentsInChildren<Renderer>();
            if (gemRenderers.Length > 0) centre = gemRenderers[0].bounds.center - gem.transform.position;

            return end + forward * (back - half - GemGap) - centre;
        }

        static IEnumerable<Vector3> Corners(Bounds bounds)
        {
            for (int i = 0; i < 8; i++)
                yield return bounds.center + Vector3.Scale(bounds.extents,
                    new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
        }

        bool Near(Vector3 part, Vector3 socket) => Vector3.Distance(part, socket) <= snapDistance;

        // The part stops being a loose object and becomes a piece of the sword.
        void Fit(SwordPart part, Vector3 position, Quaternion rotation)
        {
            LeaveHand(part);

            // What the save needs to build the same part again.
            var record = new Workpiece.PartRecord
            {
                kind = (int)part.kind, style = part.style, wood = part.wood ? part.wood.name : null
            };
            if (part.kind == PartKind.Guard) { work.HasGuard = true; work.GuardRecord = record; }
            else { work.HasGrip = true; work.GripRecord = record; }

            if (!restoring) TutorialSignals.Raise(part.kind == PartKind.Guard ? TutorialEvent.GuardFitted : TutorialEvent.GripFitted);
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
            TutorialSignals.Raise(TutorialEvent.GuardFitted);

            var record = new Workpiece.PartRecord
            {
                forged = true, kind = (int)PartKind.Guard, style = guard.Style.name, metal = guard.Metal.name
            };
            var piece = Absorb(guard, position, rotation);
            record.position = piece.localPosition;
            record.rotation = piece.localRotation;
            record.scale = piece.localScale;
            work.GuardRecord = record;
        }

        // The forged guard stops being a bar and becomes a piece of the sword.
        Transform Absorb(Workpiece guard, Vector3 position, Quaternion rotation)
        {
            // Components that require others go first. MetalHeat stays, to keep cooling.
            var piece = guard.gameObject;
            if (piece.TryGetComponent<SwordAssembly>(out var assembly)) DestroyImmediate(assembly);
            var ingot = guard.Ingot;
            DestroyImmediate(guard);
            DestroyImmediate(ingot);
            if (piece.TryGetComponent<StrikeTarget>(out var target)) DestroyImmediate(target);
            Attach(piece, position, rotation);
            return piece.transform;
        }

        // ---- Loading a saved game: the same parts come back without the player carrying them.

        // A part made from a prefab: a guard, a grip or a shaft.
        public void RestorePart(SwordPart prefab, ItemDefinition wood)
        {
            restoring = true;
            var part = Instantiate(prefab, transform.position, transform.rotation);
            part.gameObject.SetActive(true);
            part.wood = wood;

            float at = part.kind == PartKind.Guard ? GuardAt : part.kind == PartKind.Shaft ? ShaftAt : GripAt;
            work.Socket(at, out var position, out var rotation);
            Fit(part, position, rotation);
            restoring = false;
        }

        // A guard that was forged: a finished bar of its own, put where the record says on the sword.
        public void RestoreForgedGuard(Workpiece guard, Workpiece.PartRecord record)
        {
            restoring = true;
            work.HasGuard = true;
            var piece = Absorb(guard, transform.TransformPoint(record.position), transform.rotation * record.rotation);
            piece.localScale = record.scale;
            work.GuardRecord = record;
            restoring = false;
        }

        public void RestoreGem(Pickup gem)
        {
            restoring = true;
            SetGem(gem);
            restoring = false;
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
            if (click && !restoring) AudioSource.PlayClipAtPoint(click, position);
        }
    }
}
