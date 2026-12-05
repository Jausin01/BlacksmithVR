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
        const int OrePerBar = 3;
        const float OutputCelsius = 750f;    // comes out glowing
        const float ClearRadius = 0.18f;     // the last bar must be taken before the next one
        const float PuffEvery = 0.2f;
        const float ReadFrom = 3f;           // metres

        // Same order as MetalKind: copper, iron, silver, gold.
        static readonly float[] Seconds = { 8f, 14f, 18f, 22f };

        public Ingot[] templates;            // one bar per MetalKind, inactive in the scene
        public Vector3 output, chimney, sign;   // world space
        public Material smokeMaterial;
        public AudioClip done;
        public float timeFactor = 1f;        // an upgrade lowers it

        readonly int[] ore = new int[4];
        readonly Queue<MetalKind> queue = new Queue<MetalKind>();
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
                if (!zone.area.Contains(pickup.transform.position)) continue;
                if (!TryMetal(pickup.kind, out var metal)) continue;

                Destroy(pickup.gameObject);
                pickup.gameObject.SetActive(false);   // out of the list at once
                if (done) AudioSource.PlayClipAtPoint(done, output, 0.2f);

                if (++ore[(int)metal] >= OrePerBar)
                {
                    ore[(int)metal] = 0;
                    queue.Enqueue(metal);
                }
                return;
            }
        }

        // Gems are not melted.
        static bool TryMetal(ItemKind kind, out MetalKind metal)
        {
            switch (kind)
            {
                case ItemKind.CopperOre: metal = MetalKind.Copper; return true;
                case ItemKind.IronOre: metal = MetalKind.Iron; return true;
                case ItemKind.SilverOre: metal = MetalKind.Silver; return true;
                case ItemKind.GoldOre: metal = MetalKind.Gold; return true;
                default: metal = default; return false;
            }
        }

        void Melt()
        {
            if (queue.Count == 0) return;

            var metal = queue.Peek();
            if (progress < 1f)
            {
                progress += Time.deltaTime / (Seconds[(int)metal] * timeFactor);
                puffTimer += Time.deltaTime;
                if (smoke != null && puffTimer >= PuffEvery)
                {
                    puffTimer = 0f;
                    smoke.Puff(chimney);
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
                if (!ingot.IsHeld && Vector3.Distance(ingot.Bounds.center, output) < ClearRadius) return true;
            return false;
        }

        void Pour(MetalKind metal)
        {
            var template = templates[(int)metal];
            if (!template) return;

            var bar = Instantiate(template, output + Vector3.up * 0.05f, template.transform.rotation);
            bar.gameObject.SetActive(true);
            bar.GetComponent<MetalHeat>().SetTemperature(OutputCelsius);
            bar.Toss(Vector3.zero);
            if (done) AudioSource.PlayClipAtPoint(done, output);
        }

        void ShowText()
        {
            var camera = Camera.main;
            if (!camera || Vector3.Distance(camera.transform.position, sign) > ReadFrom)
            {
                readout.Hide();
                return;
            }

            string text = "Smelter";
            if (queue.Count > 0)
            {
                var metal = queue.Peek();
                int left = Mathf.CeilToInt((1f - progress) * Seconds[(int)metal] * timeFactor);
                text += progress < 1f
                    ? $"\nMelting {Metal.Of(metal).name} {Mathf.FloorToInt(progress * 100f)}%  ({left}s)"
                    : "\nTake the bar";
                if (queue.Count > 1) text += $"  +{queue.Count - 1}";
            }

            bool loaded = false;
            for (int i = 0; i < ore.Length; i++)
            {
                if (ore[i] == 0) continue;
                text += $"\n{Metal.Of((MetalKind)i).name} ore {ore[i]}/{OrePerBar}";
                loaded = true;
            }
            if (!loaded && queue.Count == 0) text += $"\nDrop {OrePerBar} ore of a metal";

            readout.Show(sign, text);
        }
    }
}
