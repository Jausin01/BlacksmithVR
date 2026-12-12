using System.Collections;
using BlacksmithMap.Menu;
using UnityEngine;

namespace BlacksmithMap.Audio
{
    // Music while the game is played: the tracks of Resources/Music in random order, one after the other,
    // with a fade at both ends and a quiet pause between them. It starts when the main menu has closed.
    public class BackgroundMusic : MonoBehaviour
    {
        const float Volume = 0.3f;
        const float FadeSeconds = 3f;
        const float PauseMin = 4f, PauseMax = 10f;
        const float NoMenuDelay = 4f;   // a scene without the main menu starts after this long

        AudioClip[] tracks;
        AudioSource source;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            var clips = Resources.LoadAll<AudioClip>("Music");
            if (clips.Length == 0) return;

            var owner = new GameObject("BackgroundMusic");
            DontDestroyOnLoad(owner);
            var music = owner.AddComponent<BackgroundMusic>();
            music.tracks = clips;
        }

        void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;   // heard the same everywhere
            source.volume = 0f;
        }

        IEnumerator Start()
        {
            // The game starts when the menu closes.
            bool menuSeen = false;
            while (!(menuSeen && !MainMenu.IsOpen) && !(!menuSeen && Time.timeSinceLevelLoad > NoMenuDelay))
            {
                if (MainMenu.IsOpen) menuSeen = true;
                yield return null;
            }

            int last = -1;
            while (true)
            {
                int next = Random.Range(0, tracks.Length);
                if (tracks.Length > 1 && next == last) next = (next + 1) % tracks.Length;   // never the same twice
                last = next;

                source.clip = tracks[next];
                source.Play();
                yield return Fade(0f, Volume);
                while (source.isPlaying && source.time < source.clip.length - FadeSeconds) yield return null;
                yield return Fade(Volume, 0f);
                source.Stop();
                yield return new WaitForSeconds(Random.Range(PauseMin, PauseMax));
            }
        }

        IEnumerator Fade(float from, float to)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / FadeSeconds)
            {
                source.volume = Mathf.Lerp(from, to, t);
                yield return null;
            }
            source.volume = to;
        }
    }
}
