using UnityEngine;
using UnityEngine.UI;

namespace BlacksmithMap.Style
{
    // The sounds of the menus and the shop. The clips are in Resources/Sounds: UiSelect, UiPurchase, UiWrong.
    // They play where the head is, so they sound the same wherever the player stands.
    public static class UiSounds
    {
        const float Volume = 0.6f;

        static AudioClip select, purchase, wrong;

        public static void Select() => Play(ref select, "UiSelect");
        public static void Purchase() => Play(ref purchase, "UiPurchase");
        public static void Wrong() => Play(ref wrong, "UiWrong");

        // Every button under the object gets the select sound when it is pressed.
        public static void Hook(GameObject root)
        {
            foreach (var button in root.GetComponentsInChildren<Button>(true))
                button.onClick.AddListener(Select);
        }

        static void Play(ref AudioClip clip, string name)
        {
            if (!clip) clip = Resources.Load<AudioClip>("Sounds/" + name);
            if (!clip) return;

            var camera = Camera.main;
            AudioSource.PlayClipAtPoint(clip, camera ? camera.transform.position : Vector3.zero, Volume);
        }
    }
}
