using UnityEngine;

namespace BlacksmithMap.Impact
{
    // Sound and particles of every blow, according to the surface that was struck.
    public class ImpactEffects : MonoBehaviour
    {
        public AudioClip[] metal, stone, wood;
        public Material sparkMaterial;

        const int Voices = 6;

        readonly AudioSource[] voices = new AudioSource[Voices];
        SparkEmitter sparks;
        int next;

        void Awake()
        {
            for (int i = 0; i < Voices; i++)
            {
                var voice = new GameObject("ImpactVoice").AddComponent<AudioSource>();
                voice.transform.SetParent(transform, false);
                voice.playOnAwake = false;
                voice.spatialBlend = 1f;
                voices[i] = voice;
            }
            if (sparkMaterial) sparks = new SparkEmitter(transform, sparkMaterial);
        }

        void OnEnable() => StrikeTarget.AnyStruck += Play;
        void OnDisable() => StrikeTarget.AnyStruck -= Play;

        void Play(StrikeSurface surface, Strike strike)
        {
            Sound(surface == StrikeSurface.Metal ? metal : surface == StrikeSurface.Stone ? stone : wood, strike);
            if (sparks == null) return;

            int count = Mathf.RoundToInt(Mathf.Lerp(5f, 22f, strike.power));
            if (surface == StrikeSurface.Metal)
                sparks.Burst(strike.point, strike.normal, new Color(1f, 0.65f, 0.15f), count, 2.6f, 0.008f);
            else if (surface == StrikeSurface.Stone)
                sparks.Burst(strike.point, strike.normal, new Color(0.5f, 0.5f, 0.52f), count, 1.6f, 0.018f);
            else
                sparks.Burst(strike.point, strike.normal, new Color(0.65f, 0.45f, 0.22f), count, 1.4f, 0.018f);
        }

        void Sound(AudioClip[] clips, Strike strike)
        {
            if (clips == null || clips.Length == 0) return;

            var voice = voices[next];
            next = (next + 1) % Voices;
            voice.transform.position = strike.point;
            voice.pitch = Random.Range(0.94f, 1.06f);
            voice.clip = clips[Random.Range(0, clips.Length)];
            voice.volume = Mathf.Lerp(0.35f, 1f, strike.power);
            voice.Play();
        }
    }
}
