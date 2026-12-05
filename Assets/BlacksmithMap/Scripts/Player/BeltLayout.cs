using UnityEngine;

namespace BlacksmithMap.Player
{
    public enum BodyArea { Hips, Shoulders }

    // Where a tool waits on the body. Positions are relative to its body area, in metres:
    // x right, y up, z forward (0 is under the neck).
    public struct SlotLayout
    {
        public BodyArea area;
        public Vector3 grip;          // where the hand goes to take it
        public Quaternion rotation;   // tool +Z towards its head
        public bool hasHint;          // slots out of sight have no dot, only the vibration
        public Vector3 hint;          // where the dot is drawn
    }

    // The place of each tool. Change the numbers here to move things around the body.
    public static class BeltLayout
    {
        // Right hip, head up.
        public static SlotLayout Hammer => new SlotLayout
        {
            area = BodyArea.Hips,
            grip = new Vector3(0.22f, -0.18f, 0.03f),
            rotation = Quaternion.LookRotation(Vector3.up, Vector3.forward),
            hasHint = true,
            hint = new Vector3(0.22f, -0.06f, 0.1f)
        };

        // Left hip, jaws down.
        public static SlotLayout Tongs => new SlotLayout
        {
            area = BodyArea.Hips,
            grip = new Vector3(-0.22f, -0.14f, 0.03f),
            rotation = Quaternion.LookRotation(Vector3.down, Vector3.right),
            hasHint = true,
            hint = new Vector3(-0.22f, -0.06f, 0.1f)
        };

        // Behind the right shoulder, head down the back.
        public static SlotLayout Pickaxe => new SlotLayout
        {
            area = BodyArea.Shoulders,
            grip = new Vector3(0.19f, 0.05f, -0.15f),
            rotation = Quaternion.LookRotation(new Vector3(-0.25f, -1f, 0f), Vector3.right)
        };

        // Behind the left shoulder, head down the back.
        public static SlotLayout Axe => new SlotLayout
        {
            area = BodyArea.Shoulders,
            grip = new Vector3(-0.19f, 0.05f, -0.15f),
            rotation = Quaternion.LookRotation(new Vector3(0.25f, -1f, 0f), Vector3.right)
        };

        // Outer side of the left shoulder, upright, lens up.
        public static SlotLayout Flashlight => new SlotLayout
        {
            area = BodyArea.Shoulders,
            grip = new Vector3(-0.22f, -0.06f, 0.02f),
            rotation = Quaternion.LookRotation(Vector3.up, Vector3.forward),
            hasHint = true,
            hint = new Vector3(-0.23f, 0.01f, 0.05f)
        };
    }
}
