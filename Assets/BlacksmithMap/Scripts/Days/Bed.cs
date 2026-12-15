using BlacksmithMap.Guide;
using System.Collections;
using BlacksmithMap.Forge;
using BlacksmithMap.Orders;
using BlacksmithMap.Player;
using BlacksmithMap.Saving;
using UnityEngine;

namespace BlacksmithMap.Days
{
    // Grip with an empty hand over the bed to sleep: the screen fades to black, a funny message shows,
    // the new day starts, a rooster crows and the player stands up in front of the bed.
    public class Bed : MonoBehaviour
    {
        [Tooltip("A hand inside this box can use the bed.")]
        [SerializeField] BoxCollider area;
        [Tooltip("Where the player stands when waking up, looking the way its blue arrow points.")]
        [SerializeField] Transform wakePoint;
        [SerializeField] SleepScreen screen;
        [SerializeField] AudioClip rooster;
        [SerializeField] string hint = "Sleep  (grip)";

        [Header("Timing (seconds)")]
        [SerializeField, Min(0.1f)] float fadeSeconds = 1f;
        [SerializeField, Min(0.5f)] float messageSeconds = 3.5f;
        [Tooltip("How long of the message time the saving mark is shown before the game says it is saved.")]
        [SerializeField, Min(0.2f)] float savingSeconds = 1.6f;
        [Tooltip("How long the rooster crows before the screen comes back.")]
        [SerializeField, Min(0f)] float roosterSeconds = 1.2f;

        [Header("Messages")]
        [SerializeField, TextArea] string[] messages =
        {
            "You dreamt of a hammer that never missed.",
            "You slept like a log. A very well chopped log.",
            "Somewhere, an anvil is waiting for you.",
            "The forge snored all night. So did you.",
            "You dreamt the iron was friendly. It was not.",
            "A sword told you a secret. You forgot it already.",
            "The coals dreamt of you, too.",
            "You dreamt of perfectly even hammer blows."
        };

        ForgeReadout readout;
        Wallet wallet;
        bool sleeping;

        public Transform WakePoint => wakePoint;

        void Awake()
        {
            readout = new ForgeReadout(transform);
            wallet = FindAnyObjectByType<Wallet>();
            if (screen) screen.gameObject.SetActive(false);
        }

        void Update()
        {
            if (sleeping) return;

            bool near = false;
            foreach (var hand in PlayerHand.All)
            {
                if (hand.Held || hand.Carried || !Inside(hand.transform.position)) continue;
                near = true;
                if (hand.GripDown)
                {
                    StartCoroutine(Sleep());
                    return;
                }
            }

            if (near) readout.Show(area.bounds.center + Vector3.up * area.bounds.extents.y, hint);
            else readout.Hide();
        }

        bool Inside(Vector3 point)
        {
            Vector3 local = area.transform.InverseTransformPoint(point) - area.center;
            Vector3 half = area.size * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
        }

        IEnumerator Sleep()
        {
            sleeping = true;
            readout.Hide();
            screen.Attach(Camera.main.transform);
            yield return screen.FadeTo(1f, fadeSeconds);

            int paid = wallet ? wallet.Pending : 0;
            DayCycle.StartNewDay();   // trees and rocks come back, the pay arrives
            TutorialSignals.Raise(TutorialEvent.Slept);
            PlayerTeleport.To(wakePoint);
            bool saved = SaveSystem.Save();

            string text = Wording(paid);
            screen.ShowMessage(text);
            if (saved)
            {
                screen.ShowSaving();
                float marked = Mathf.Min(savingSeconds, messageSeconds);
                yield return new WaitForSeconds(marked);
                screen.HideSaving();
                screen.ShowMessage(text + "\n<size=60%>Game saved</size>");
                yield return new WaitForSeconds(messageSeconds - marked);
            }
            else yield return new WaitForSeconds(messageSeconds);

            screen.HideMessage();
            if (rooster) AudioSource.PlayClipAtPoint(rooster, Camera.main.transform.position);
            yield return new WaitForSeconds(roosterSeconds);

            yield return screen.FadeTo(0f, fadeSeconds);
            screen.Detach();
            sleeping = false;
        }

        string Wording(int paid)
        {
            string line = messages.Length > 0 ? messages[Random.Range(0, messages.Length)] : "Zzz...";
            string text = $"{line}\n\n<size=70%>Day {DayCycle.Number}</size>";
            if (paid > 0) text += $"\n<size=70%>+{paid} coins</size>";
            return text;
        }

        // Shows the zone and the place where the player wakes up while the bed is selected.
        void OnDrawGizmosSelected()
        {
            if (area)
            {
                Gizmos.color = Color.cyan;
                Gizmos.matrix = area.transform.localToWorldMatrix;
                Gizmos.DrawWireCube(area.center, area.size);
            }
            if (!wakePoint) return;
            Gizmos.matrix = Matrix4x4.identity;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(wakePoint.position + Vector3.up * 0.9f, 0.2f);
            Gizmos.DrawRay(wakePoint.position + Vector3.up * 0.9f, wakePoint.forward * 0.6f);
        }
    }
}
