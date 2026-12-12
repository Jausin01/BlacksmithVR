using BlacksmithMap.Guide;
using System.Collections.Generic;
using BlacksmithMap.Forge;
using BlacksmithMap.Style;
using UnityEngine;

namespace BlacksmithMap.Orders
{
    // Put a finished sword in the box: if it fits the request that was accepted, it is taken and paid.
    // The accepted paper rests beside the box.
    public class DeliveryBox : MonoBehaviour
    {
        [SerializeField] OrderBoard board;
        [Tooltip("Trigger box over the tray: a sword whose middle is inside counts as delivered.")]
        [SerializeField] BoxCollider area;
        [Tooltip("Where the accepted request paper is laid. Move it to where it should rest.")]
        [SerializeField] Transform paperSpot;
        [SerializeField] AudioClip paidSound;
        [SerializeField, Min(0.5f)] float messageSeconds = 3f;

        readonly List<Ingot> candidates = new List<Ingot>();
        readonly HashSet<Ingot> refused = new HashSet<Ingot>();   // swords that already made the wrong sound
        ForgeReadout readout;
        string message;
        float messageUntil;

        void Awake() => readout = new ForgeReadout(transform);

        void Start() => board.SetPaperSpot(paperSpot);

        void Update()
        {
            Collect();
            refused.RemoveWhere(sword => !sword || !candidates.Contains(sword));
            string waiting = null;

            foreach (var ingot in candidates)
            {
                var sword = ingot.GetComponent<Workpiece>();
                if (board.TryDeliver(sword, out int reward))
                {
                    if (paidSound) AudioSource.PlayClipAtPoint(paidSound, ingot.transform.position);
                    TutorialSignals.Raise(TutorialEvent.Delivered);
                    message = $"Delivered!  +{reward} coins tomorrow";
                    messageUntil = Time.time + messageSeconds;
                    Destroy(ingot.gameObject);
                    ingot.gameObject.SetActive(false);   // out of the lists at once
                }
                else
                {
                    if (refused.Add(ingot)) UiSounds.Wrong();   // once per sword, not every frame
                    waiting = board.HasActive
                        ? $"This does not fit your request\n{sword.Rarity} {sword.Metal.name} {sword.Style.Name}"
                        : "Take a request from the board first";
                }
            }

            var top = area.bounds;
            var above = new Vector3(top.center.x, top.max.y, top.center.z);
            if (waiting != null) readout.Show(above, waiting);
            else if (Time.time < messageUntil) readout.Show(above, message);
            else readout.Hide();
        }

        // Shows where the accepted paper will lie while the box is selected.
        void OnDrawGizmosSelected()
        {
            if (!paperSpot) return;
            Gizmos.color = Color.yellow;
            Gizmos.matrix = Matrix4x4.TRS(paperSpot.position, paperSpot.rotation, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(0.26f, 0.34f, 0.004f));
        }

        // Finished swords resting in the box, not in a hand.
        void Collect()
        {
            candidates.Clear();
            foreach (var ingot in Ingot.All)
            {
                if (ingot.IsHeld || !ingot.TryGetComponent<Workpiece>(out var sword)) continue;
                if (!sword.IsFinished || !sword.HasGrip || sword.Style.IsGuard) continue;
                if (area.bounds.Contains(ingot.Bounds.center)) candidates.Add(ingot);
            }
        }
    }
}
