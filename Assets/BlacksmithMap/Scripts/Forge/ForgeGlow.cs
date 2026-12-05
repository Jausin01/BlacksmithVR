using BlacksmithMap.Impact;
using UnityEngine;

namespace BlacksmithMap.Forge
{
    // Shows the temperature: the embers change colour and throw sparks when blown.
    [RequireComponent(typeof(ForgeFire))]
    public class ForgeGlow : MonoBehaviour
    {
        const float SparkEvery = 0.12f;   // air needed for each group of sparks

        public Renderer[] embers;
        public Material sparkMaterial;

        // Dark red, orange, yellow, almost white.
        static readonly Color[] Colours =
        {
            new Color(0.45f, 0.06f, 0.01f), new Color(1f, 0.3f, 0.02f),
            new Color(1f, 0.72f, 0.12f), new Color(1f, 0.96f, 0.72f)
        };

        ForgeFire fire;
        Material material;
        SparkEmitter sparks;
        float air;

        void Awake()
        {
            fire = GetComponent<ForgeFire>();
            if (embers != null && embers.Length > 0 && embers[0])
            {
                material = new Material(embers[0].sharedMaterial);   // a copy, the asset stays as it is
                foreach (var ember in embers) ember.sharedMaterial = material;
            }
            if (sparkMaterial) sparks = new SparkEmitter(transform, sparkMaterial);
            fire.Blown += OnBlown;
        }

        void OnDestroy()
        {
            fire.Blown -= OnBlown;
            if (material) Destroy(material);
        }

        void Update()
        {
            if (!material) return;

            float step = fire.Heat * (Colours.Length - 1);
            int low = Mathf.Min((int)step, Colours.Length - 2);
            var colour = Color.Lerp(Colours[low], Colours[low + 1], step - low);
            float flicker = 0.9f + 0.1f * Mathf.PerlinNoise(Time.time * 6f, 0f);
            material.color = colour * flicker;
        }

        void OnBlown(float amount)
        {
            air += amount;
            if (sparks == null || air < SparkEvery) return;

            air = 0f;
            var position = transform.position + new Vector3(Random.Range(-0.1f, 0.1f), 0f, Random.Range(-0.1f, 0.1f));
            sparks.Burst(position, Vector3.up, new Color(1f, 0.6f, 0.12f),
                Mathf.RoundToInt(2f + fire.Heat * 8f), 1.2f + fire.Heat, 0.007f);
        }
    }
}
