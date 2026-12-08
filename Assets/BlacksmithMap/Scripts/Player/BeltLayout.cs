using System;
using UnityEngine;

namespace BlacksmithMap.Player
{
    public enum BodyArea { Hips, Shoulders }

    // Where a tool waits on the body. Positions are relative to its body area, in metres:
    // x right, y up, z forward (0 is under the neck). Edit them on the Player's Slots list.
    [Serializable]
    public struct SlotLayout
    {
        public BodyArea area;
        [Tooltip("Where the hand goes to take it.")]
        public Vector3 grip;
        [Tooltip("Euler angles of the tool while it waits; its +Z points to its head.")]
        public Vector3 angles;
        [Tooltip("Slots out of sight have no dot, only the vibration.")]
        public bool hasHint;
        [Tooltip("Where the dot is drawn.")]
        public Vector3 hint;

        public Quaternion rotation => Quaternion.Euler(angles);
    }
}
