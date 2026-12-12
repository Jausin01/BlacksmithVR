using UnityEngine;

namespace BlacksmithMap.Days
{
    // A light that exists only at night: off by day, on when it gets dark. Its intensity follows
    // NightDimmer.Compensation, so what it lights looks as bright as in daylight while the rest stays dark.
    // Make it a Realtime light without shadows: cheap enough for the Quest.
    [RequireComponent(typeof(Light))]
    public class NightLamp : MonoBehaviour
    {
        [Tooltip("Intensity at daylight level, before the boost of the night.")]
        [SerializeField, Min(0f)] float intensity = 1.2f;
        [Tooltip("The most the intensity is multiplied by, so a very dark night does not blow it up.")]
        [SerializeField, Min(1f)] float maxBoost = 8f;
        [Tooltip("The lamp starts to light when the daylight falls below the first value and is full below the second.")]
        [SerializeField, Range(0f, 1f)] float startBelow = 0.6f, fullBelow = 0.2f;
        [SerializeField, Min(0f)] float flicker = 0.08f;

        Light lamp;
        float seed;

        void Awake()
        {
            lamp = GetComponent<Light>();
            seed = Random.value * 100f;
            lamp.enabled = false;
        }

        void Update()
        {
            float dark = Mathf.InverseLerp(startBelow, fullBelow, NightDimmer.Light);
            if (dark <= 0.01f)
            {
                if (lamp.enabled) lamp.enabled = false;
                return;
            }

            lamp.enabled = true;
            float live = 1f + flicker * (Mathf.PerlinNoise(Time.time * 5f, seed) - 0.5f) * 2f;
            lamp.intensity = intensity * Mathf.Min(NightDimmer.Compensation, maxBoost) * dark * live;
        }
    }
}
