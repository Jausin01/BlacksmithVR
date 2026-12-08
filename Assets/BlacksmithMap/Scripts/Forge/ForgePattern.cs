using System;
using UnityEngine;

namespace BlacksmithMap.Forge
{
    // One cut across the finished piece. All in metres.
    [Serializable]
    public struct PatternSection
    {
        public float At;           // distance from the first end
        public float Width, Thickness;
        public float Offset;       // sideways, for curved pieces

        public PatternSection(float at, float width, float thickness, float offset = 0f)
        {
            At = at;
            Width = width;
            Thickness = thickness;
            Offset = offset;
        }
    }

    // What a bar can be forged into on the anvil: a blade or a guard. Create one with
    // Assets > Create > Blacksmith > Forge Pattern and add it to the anvil's Patterns list.
    // Blades start with the tang (the first two sections), so every guard and grip fit.
    [CreateAssetMenu(menuName = "Blacksmith/Forge Pattern", fileName = "NewPattern")]
    public class ForgePattern : ScriptableObject
    {
        public const float TangLength = 0.11f;       // the guard sits here

        public bool isGuard;
        [Tooltip("A weapon head: its handle is a wooden shaft instead of a guard and grip (axe, mace, spear...).")]
        public bool hafted;
        [Tooltip("What the finished piece is called: sword, axe, mace...")]
        public string weapon = "sword";
        [Tooltip("Forged lying flat: its thickness runs along the blade.")]
        public bool flatGuard;
        [Tooltip("Good blows needed, about.")]
        [Min(1)] public int hits = 12;
        public PatternSection[] sections = Array.Empty<PatternSection>();

        public string Name => name;
        public bool IsGuard => isGuard;
        public bool FlatGuard => flatGuard;
        public bool Hafted => hafted;
        public string Weapon => weapon;
        public int Hits => hits;
        public PatternSection[] Sections => sections;
        public float Length => sections[sections.Length - 1].At;
        public string Kind => isGuard ? "guard" : hafted ? "head" : "blade";
    }
}
