using System;
using UnityEngine;

namespace BlacksmithMap.Comfort
{
    public enum MoveMode { Both, Teleport, Smooth }
    public enum TurnMode { Snap, Smooth }
    public enum Hand { Left, Right }
    public enum MoveDirection { Head, Hand }
    public enum VignetteLevel { Off, Light, Strong }

    // The player's comfort choices, stored between sessions.
    [Serializable]
    public class ComfortSettings
    {
        const string Key = "comfort";

        public MoveMode moveMode = MoveMode.Both;
        public Hand moveHand = Hand.Left;
        public MoveDirection direction = MoveDirection.Head;
        public float moveSpeed = 2.5f;        // metres per second
        public TurnMode turnMode = TurnMode.Snap;
        public float snapAngle = 45f;         // degrees per step
        public float turnSpeed = 90f;         // degrees per second
        public VignetteLevel vignette = VignetteLevel.Light;
        public float heightOffset;            // metres, helps seated players
        public float volume = 1f;             // master volume, 0 to 1

        public static bool HasSaved => PlayerPrefs.HasKey(Key);

        public static ComfortSettings Load()
        {
            var settings = new ComfortSettings();
            if (HasSaved) JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(Key), settings);
            return settings;
        }

        public void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }
}
