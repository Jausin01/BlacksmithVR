using BlacksmithMap.Guide;
using BlacksmithMap.Player;
using UnityEngine;

namespace BlacksmithMap.Forge
{
    // The water of the quenching tub. Hot metal dipped in it cools fast, hisses and steams.
    // This object sits at the middle of the water surface.
    public class QuenchTub : MonoBehaviour
    {
        const float HissFrom = 250f;      // celsius needed to start the sound
        const float SilentAt = 80f;
        const float LoudestAt = 700f;
        const float FadeSpeed = 3f;       // volume per second
        const float Depth = 0.7f;         // below the surface that still counts as water
        const float PuffEvery = 0.05f;    // seconds between puffs at full heat

        public float radius = 0.3f;
        public AudioClip hiss;
        public Material steamMaterial;

        AudioSource voice;
        SteamEmitter steam;
        float puffTimer;

        void Awake()
        {
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 1f;
            voice.clip = hiss;
            if (steamMaterial) steam = new SteamEmitter(transform, steamMaterial);
        }

        void Update()
        {
            float hottest = 0f;
            Vector3 where = transform.position;

            foreach (var ingot in Ingot.All)
            {
                if (!ingot.TryGetComponent<MetalHeat>(out var heat) || !InWater(ingot.Bounds)) continue;

                if (heat.Celsius > hottest)
                {
                    hottest = heat.Celsius;
                    where = new Vector3(ingot.Bounds.center.x, transform.position.y, ingot.Bounds.center.z);
                }
                Shake(ingot, heat.Celsius);
                heat.Chill(Time.deltaTime);
            }

            if (hottest > 250f) TutorialSignals.Raise(TutorialEvent.Quenched);
            float strength = Mathf.InverseLerp(SilentAt, LoudestAt, hottest);
            Sound(hottest, strength);
            Steam(where, strength);
        }

        bool InWater(Bounds metal)
        {
            Vector3 surface = transform.position;
            Vector2 away = new Vector2(metal.center.x - surface.x, metal.center.z - surface.z);
            return away.magnitude < radius && metal.min.y < surface.y && metal.max.y > surface.y - Depth;
        }

        // The hand that holds the tongs feels the water boil.
        static void Shake(Ingot ingot, float celsius)
        {
            if (!ingot.IsHeld || celsius < HissFrom) return;

            var hand = ingot.GetComponentInParent<PlayerHand>();
            if (hand) hand.Input.Vibrate(0.25f * Mathf.InverseLerp(HissFrom, LoudestAt, celsius), 0.02f);
        }

        void Sound(float hottest, float strength)
        {
            if (!hiss) return;

            if (!voice.isPlaying)
            {
                if (hottest < HissFrom) return;
                voice.volume = strength;
                voice.Play();
                return;
            }

            voice.volume = Mathf.MoveTowards(voice.volume, strength, FadeSpeed * Time.deltaTime);
            if (voice.volume <= 0f) voice.Stop();
        }

        void Steam(Vector3 where, float strength)
        {
            if (steam == null || strength <= 0f) return;

            puffTimer += Time.deltaTime * strength;
            if (puffTimer < PuffEvery) return;

            puffTimer = 0f;
            steam.Puff(where);
        }
    }
}
