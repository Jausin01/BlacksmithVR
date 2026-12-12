using BlacksmithMap.Guide;
using System.Collections.Generic;
using BlacksmithMap.Collect;
using BlacksmithMap.Forge;
using BlacksmithMap.Player;
using UnityEngine;

namespace BlacksmithMap.Crafting
{
    // Ore dropped in the hopper is melted into bars, a few seconds each.
    [RequireComponent(typeof(DropZone))]
    public class Smelter : MonoBehaviour
    {
        [SerializeField] int orePerBar = 3;
        [SerializeField] float outputCelsius = 750f;    // comes out glowing
        [SerializeField] float clearRadius = 0.18f;     // the last bar must be taken before the next one
        [SerializeField] float puffEvery = 0.2f;
        const float ReadFrom = 3f;           // metres

        [Tooltip("Where the bar appears.")]
        public Transform outputPoint;
        [Tooltip("Where the smoke rises.")]
        public Transform chimneyPoint;
        [Tooltip("Where the text floats.")]
        public Transform signPoint;
        public Material smokeMaterial;
        public AudioClip done;
        public float timeFactor = 1f;        // an upgrade lowers it

        readonly Dictionary<MetalDefinition, int> ore = new Dictionary<MetalDefinition, int>();
        readonly Queue<MetalDefinition> queue = new Queue<MetalDefinition>();
        DropZone zone;
        ForgeReadout readout;
        SteamEmitter smoke;
        float progress, puffTimer;

        void Awake()
        {
            zone = GetComponent<DropZone>();
            readout = new ForgeReadout(transform);
            if (smokeMaterial) smoke = new SteamEmitter(transform, smokeMaterial);
        }

        void Update()
        {
            Absorb();
            Melt();
            ShowText();
        }

        // One piece of ore per frame.
        void Absorb()
        {
            foreach (var item in Carryable.Carryables)
            {
                if (!(item is Pickup pickup) || pickup.IsHeld || pickup.IsStored) continue;
                if (!zone.Area.Contains(pickup.transform.position)) continue;
                var metal = pickup.item ? pickup.item.melts : null;
                if (!metal) continue;   // gems are not melted

                Destroy(pickup.gameObject);
                pickup.gameObject.SetActive(false);   // out of the list at once
                if (done) AudioSource.PlayClipAtPoint(done, Output, 0.2f);

                ore.TryGetValue(metal, out int loaded);
                if (++loaded >= orePerBar)
                {
                    loaded = 0;
                    queue.Enqueue(metal);
                }
                ore[metal] = loaded;
                return;
            }
        }

        Vector3 Output => outputPoint.position;
        Vector3 Chimney => chimneyPoint.position;
        Vector3 Sign => signPoint.position;

        void Melt()
        {
            if (queue.Count == 0) return;

            var metal = queue.Peek();
            if (progress < 1f)
            {
                progress += Time.deltaTime / (metal.smeltSeconds * timeFactor);
                puffTimer += Time.deltaTime;
                if (smoke != null && puffTimer >= puffEvery)
                {
                    puffTimer = 0f;
                    smoke.Puff(Chimney);
                }
                return;
            }
            if (OutputTaken()) return;

            Pour(metal);
            queue.Dequeue();
            progress = 0f;
        }

        bool OutputTaken()
        {
            foreach (var ingot in Ingot.All)
                if (!ingot.IsHeld && Vector3.Distance(ingot.Bounds.center, Output) < clearRadius) return true;
            return false;
        }

        void Pour(MetalDefinition metal)
        {
            var template = metal.barPrefab;
            if (!template) return;

            var bar = Instantiate(template, Output + Vector3.up * 0.05f, template.transform.rotation);
            bar.gameObject.SetActive(true);
            bar.GetComponent<MetalHeat>().SetTemperature(outputCelsius);
            bar.Toss(Vector3.zero);
            if (done) AudioSource.PlayClipAtPoint(done, Output);
            TutorialSignals.Raise(TutorialEvent.BarPoured);
        }

        void ShowText()
        {
            var camera = Camera.main;
            if (!camera || Vector3.Distance(camera.transform.position, Sign) > ReadFrom)
            {
                readout.Hide();
                return;
            }

            string text = "Smelter";
            if (queue.Count > 0)
            {
                var metal = queue.Peek();
                int left = Mathf.CeilToInt((1f - progress) * metal.smeltSeconds * timeFactor);
                text += progress < 1f
                    ? $"\nMelting {metal.name} {Mathf.FloorToInt(progress * 100f)}%  ({left}s)"
                    : "\nTake the bar";
                if (queue.Count > 1) text += $"  +{queue.Count - 1}";
            }

            bool loaded = false;
            foreach (var pair in ore)
            {
                if (pair.Value == 0) continue;
                text += $"\n{pair.Key.name} ore {pair.Value}/{orePerBar}";
                loaded = true;
            }
            if (!loaded && queue.Count == 0) text += $"\nDrop {orePerBar} ore of a metal";

            readout.Show(Sign, text);
        }
    }
}
