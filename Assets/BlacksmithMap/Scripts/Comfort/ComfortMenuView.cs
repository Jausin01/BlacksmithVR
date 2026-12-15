using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlacksmithMap.Comfort
{
    // Which setting a row of the menu changes.
    public enum ComfortOption
    {
        Movement, MovementHand, WalkDirection, WalkSpeed, Turning, SnapAngle, TurnSpeed, Vignette, Height, Volume, Tutorial
    }

    // The look of the options panel. It is a prefab (Prefabs/UI/ComfortMenu): move, add or restyle
    // rows in the editor. Each row names the setting its button cycles.
    public class ComfortMenuView : MonoBehaviour
    {
        [Serializable]
        public class Row
        {
            public ComfortOption option;
            public Button button;
            public TMP_Text value;
        }

        public Row[] rows = new Row[0];
        public Button resetButton, closeButton;

        [Header("Placement (metres)")]
        public float distance = 1.2f;   // in front of the head
        public float drop = 0.15f;      // below the head
    }
}
