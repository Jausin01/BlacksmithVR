using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlacksmithMap.Days
{
    // The sky goes through the day by itself: dawn, noon, sunset and night, with no clock to read.
    // Sleeping starts a new morning. The lightmaps are baked, so only the sky, the fog and the sun
    // change; the sun disc follows the Sun light.
    public class SkyCycle : MonoBehaviour, IDailyReset
    {
        [Serializable]
        public class Key
        {
            [Tooltip("Where in the day, from 0 (dawn) to 1 (deep night).")]
            [Range(0f, 1f)] public float time;
            [Tooltip("How high the sun is: 90 is straight up, 0 the horizon, below 0 it has set.")]
            [Range(-60f, 90f)] public float sunHeight = 40f;
            public Color sunColor = Color.white;
            [Min(0f)] public float sunIntensity = 1f;
            public Color skyTint = new Color(0.45f, 0.6f, 0.8f);
            public Color groundColor = new Color(0.55f, 0.52f, 0.45f);
            [Min(0f)] public float exposure = 1.1f;
            public Color fogColor = Color.gray;
            [Tooltip("0 turns the fog off.")]
            [Min(0f)] public float fogDensity;
        }

        static readonly int SkyTint = Shader.PropertyToID("_SkyTint");
        static readonly int GroundColor = Shader.PropertyToID("_GroundColor");
        static readonly int Exposure = Shader.PropertyToID("_Exposure");

        [Tooltip("The directional light of the sun. Found from the render settings when empty.")]
        [SerializeField] Light sun;
        [Tooltip("A procedural skybox. The one of the render settings is used when empty.")]
        [SerializeField] Material sky;

        [Header("Time")]
        [Tooltip("Real minutes from dawn to night.")]
        [SerializeField, Min(1f)] float dayMinutes = 18f;
        [Tooltip("Where the first day starts, from 0 to 1.")]
        [SerializeField, Range(0f, 1f)] float startAt = 0.08f;
        [Tooltip("The night stays until the player sleeps. Off: the day starts again by itself.")]
        [SerializeField] bool nightWaitsForSleep = true;

        [Header("Night")]
        [Tooltip("Darkens every lit surface at night. Found in the scene when empty; none means the night stays as bright as the baked light.")]
        [SerializeField] NightDimmer dimmer;
        [Tooltip("How much light is left on the surfaces at the darkest night, from 0 to 1.")]
        [SerializeField, Range(0f, 1f)] float darkestNightLight = 0.22f;
        [Tooltip("Sun height where the light is full, and where it is down to the night level.")]
        [SerializeField] float fullLightHeight = 10f, nightLightHeight = -12f;

        [SerializeField] Key[] keys = DefaultKeys();

        Material skyInstance;
        float yaw, time;

        public float Time01 => time;

        void Awake()
        {
            if (!sun) sun = RenderSettings.sun ? RenderSettings.sun : FindDirectionalLight();
            if (sun) RenderSettings.sun = sun;   // the procedural sky draws its sun from this light
            if (!sky) sky = RenderSettings.skybox;
            if (!dimmer) dimmer = FindAnyObjectByType<NightDimmer>();
            if (sun) yaw = sun.transform.eulerAngles.y;

            if (sky)
            {
                // An instance, so playing never changes the asset.
                skyInstance = new Material(sky);
                RenderSettings.skybox = skyInstance;
            }
            time = startAt;
            Apply();
        }

        static Light FindDirectionalLight()
        {
            foreach (var light in FindObjectsByType<Light>())
                if (light.type == LightType.Directional) return light;
            return null;
        }

        void OnEnable() => DayCycle.Register(this);
        void OnDisable() => DayCycle.Unregister(this);

        void OnDestroy()
        {
            if (skyInstance) Destroy(skyInstance);
        }

        // A new day starts with the morning.
        public void NewDay()
        {
            time = 0f;
            Apply();
        }

        void Update()
        {
            time += UnityEngine.Time.deltaTime / (dayMinutes * 60f);
            if (time >= 1f) time = nightWaitsForSleep ? 1f : 0f;
            Apply();
        }

        void Apply()
        {
            if (keys == null || keys.Length == 0) return;

            Key from = keys[0], to = keys[keys.Length - 1];
            for (int i = 0; i < keys.Length - 1; i++)
            {
                if (time < keys[i].time || time > keys[i + 1].time) continue;
                from = keys[i];
                to = keys[i + 1];
                break;
            }
            float span = to.time - from.time;
            float t = span > 0f ? Mathf.Clamp01((time - from.time) / span) : 1f;
            t = t * t * (3f - 2f * t);   // eases in and out, so the changes are not noticed as steps

            float height = Mathf.Lerp(from.sunHeight, to.sunHeight, t);
            Dim(height);

            if (sun)
            {
                sun.transform.rotation = Quaternion.Euler(height, yaw, 0f);
                sun.color = Color.Lerp(from.sunColor, to.sunColor, t);
                sun.intensity = Mathf.Lerp(from.sunIntensity, to.sunIntensity, t);
            }
            if (skyInstance)
            {
                skyInstance.SetColor(SkyTint, Color.Lerp(from.skyTint, to.skyTint, t));
                skyInstance.SetColor(GroundColor, Color.Lerp(from.groundColor, to.groundColor, t));
                skyInstance.SetFloat(Exposure, Mathf.Lerp(from.exposure, to.exposure, t));
            }

            float density = Mathf.Lerp(from.fogDensity, to.fogDensity, t);
            RenderSettings.fog = density > 0.0001f;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = density;
            RenderSettings.fogColor = Color.Lerp(from.fogColor, to.fogColor, t);
        }

        // The light left on the scenery follows how high the sun is, so any set of keys works.
        void Dim(float sunHeight)
        {
            float day = Mathf.InverseLerp(nightLightHeight, fullLightHeight, sunHeight);
            float light = Mathf.Lerp(darkestNightLight, 1f, day * day * (3f - 2f * day));
            if (dimmer) dimmer.SetLight(light);

            // The ambient light and the reflections of the sky fade with the day as well.
            RenderSettings.ambientIntensity = Mathf.Lerp(0.3f, 1f, light);
            RenderSettings.reflectionIntensity = Mathf.Lerp(0.2f, 1f, light);
        }

        static Key[] DefaultKeys() => new[]
        {
            Make(0.00f, 4f, new Color(1f, 0.7f, 0.5f), 0.8f, new Color(0.75f, 0.55f, 0.5f), new Color(0.45f, 0.4f, 0.38f), 0.9f, new Color(0.9f, 0.65f, 0.55f), 0.004f),
            Make(0.12f, 35f, new Color(1f, 0.93f, 0.8f), 1.1f, new Color(0.45f, 0.6f, 0.8f), new Color(0.55f, 0.52f, 0.45f), 1.1f, new Color(0.7f, 0.8f, 0.9f), 0f),
            Make(0.40f, 72f, new Color(1f, 0.96f, 0.88f), 1.2f, new Color(0.42f, 0.6f, 0.85f), new Color(0.55f, 0.52f, 0.45f), 1.15f, new Color(0.7f, 0.8f, 0.9f), 0f),
            Make(0.70f, 30f, new Color(1f, 0.85f, 0.65f), 1.0f, new Color(0.5f, 0.58f, 0.75f), new Color(0.5f, 0.46f, 0.4f), 1.0f, new Color(0.8f, 0.75f, 0.7f), 0f),
            Make(0.84f, 4f, new Color(1f, 0.5f, 0.3f), 0.8f, new Color(0.8f, 0.45f, 0.35f), new Color(0.4f, 0.32f, 0.3f), 0.85f, new Color(0.8f, 0.45f, 0.35f), 0.004f),
            Make(0.92f, -8f, new Color(0.3f, 0.35f, 0.6f), 0.35f, new Color(0.15f, 0.18f, 0.35f), new Color(0.15f, 0.15f, 0.22f), 0.45f, new Color(0.1f, 0.12f, 0.22f), 0.008f),
            Make(1.00f, -30f, new Color(0.15f, 0.2f, 0.4f), 0.15f, new Color(0.04f, 0.06f, 0.15f), new Color(0.03f, 0.04f, 0.08f), 0.3f, new Color(0.04f, 0.05f, 0.12f), 0.012f),
        };

        static Key Make(float time, float height, Color sunColor, float sunIntensity, Color sky, Color ground,
                        float exposure, Color fog, float fogDensity) => new Key
        {
            time = time, sunHeight = height, sunColor = sunColor, sunIntensity = sunIntensity, skyTint = sky,
            groundColor = ground, exposure = exposure, fogColor = fog, fogDensity = fogDensity
        };
    }
}
