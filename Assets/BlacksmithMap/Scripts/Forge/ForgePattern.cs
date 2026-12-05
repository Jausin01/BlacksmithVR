namespace BlacksmithMap.Forge
{
    // One cut across the finished piece. All in metres.
    public readonly struct PatternSection
    {
        public readonly float At;           // distance from the first end
        public readonly float Width, Thickness;
        public readonly float Offset;       // sideways, for curved pieces

        public PatternSection(float at, float width, float thickness, float offset = 0f)
        {
            At = at;
            Width = width;
            Thickness = thickness;
            Offset = offset;
        }
    }

    // What a bar can be forged into on the anvil: a blade or a guard.
    public class ForgePattern
    {
        public const float TangLength = 0.11f;       // the guard sits here
        const float TangWidth = 0.018f, TangThickness = 0.012f;   // thinner than any grip
        const float Shoulder = 0.006f;               // hidden inside the guard
        const int BladeHits = 12, GuardHits = 5;     // good blows needed, about

        public readonly string Name;
        public readonly bool IsGuard;
        public readonly bool FlatGuard;     // forged lying flat: its thickness runs along the blade
        public readonly int Hits;
        public readonly PatternSection[] Sections;

        public float Length => Sections[Sections.Length - 1].At;
        public string Kind => IsGuard ? "guard" : "blade";

        ForgePattern(string name, bool isGuard, bool flatGuard, PatternSection[] sections)
        {
            Name = name;
            IsGuard = isGuard;
            FlatGuard = flatGuard;
            Hits = isGuard ? GuardHits : BladeHits;
            Sections = sections;
        }

        // All blades share the same tang, so any guard and grip fit.
        // blade: sections whose At goes from 0 (guard) to 1 (tip), scaled by length.
        static ForgePattern Blade(string name, float length, params PatternSection[] blade)
        {
            var sections = new PatternSection[blade.Length + 2];
            sections[0] = S(0f, TangWidth, TangThickness);
            sections[1] = S(TangLength - Shoulder * 0.5f, TangWidth, TangThickness);

            float start = TangLength + Shoulder * 0.5f;
            for (int i = 0; i < blade.Length; i++)
            {
                var s = blade[i];
                sections[i + 2] = S(start + s.At * length, s.Width, s.Thickness, s.Offset);
            }
            return new ForgePattern(name, false, false, sections);
        }

        // Sections from one end of the guard to the other. Positive offsets bend towards the tip.
        static ForgePattern Guard(string name, bool flat, params PatternSection[] sections) =>
            new ForgePattern(name, true, flat, sections);

        static PatternSection S(float at, float width, float thickness, float offset = 0f) =>
            new PatternSection(at, width, thickness, offset);

        // The anvil goes through them in this order.
        public static readonly ForgePattern[] All =
        {
            Blade("Knight", 0.44f,
                S(0f, 0.070f, 0.022f),
                S(0.72f, 0.062f, 0.018f),
                S(1f, 0.005f, 0.007f)),

            Blade("Broad", 0.37f,
                S(0f, 0.084f, 0.022f),
                S(0.5f, 0.098f, 0.020f),
                S(0.82f, 0.092f, 0.017f),
                S(1f, 0.008f, 0.007f)),

            Blade("Leaf", 0.40f,
                S(0f, 0.060f, 0.022f),
                S(0.2f, 0.044f, 0.022f),
                S(0.62f, 0.092f, 0.018f),
                S(0.85f, 0.064f, 0.014f),
                S(1f, 0.005f, 0.006f)),

            Blade("Sabre", 0.48f,
                S(0f, 0.052f, 0.020f),
                S(0.35f, 0.050f, 0.019f, 0.004f),
                S(0.65f, 0.056f, 0.017f, 0.016f),
                S(0.85f, 0.050f, 0.014f, 0.033f),
                S(1f, 0.005f, 0.006f, 0.058f)),

            Blade("Falchion", 0.40f,
                S(0f, 0.052f, 0.022f),
                S(0.5f, 0.068f, 0.020f, 0.006f),
                S(0.8f, 0.104f, 0.017f, 0.020f),
                S(1f, 0.018f, 0.007f, 0.050f)),

            Guard("Straight", false,
                S(0f, 0.024f, 0.034f),
                S(0.15f, 0.024f, 0.034f)),

            Guard("Curved", false,
                S(0f, 0.018f, 0.024f, 0.030f),
                S(0.04f, 0.021f, 0.029f, 0.009f),
                S(0.08f, 0.028f, 0.035f),
                S(0.12f, 0.021f, 0.029f, 0.009f),
                S(0.16f, 0.018f, 0.024f, 0.030f)),

            Guard("Disc", true,     // forged flat: its width is the diameter
                S(0f, 0.036f, 0.023f),
                S(0.014f, 0.072f, 0.023f),
                S(0.048f, 0.096f, 0.023f),
                S(0.081f, 0.072f, 0.023f),
                S(0.095f, 0.036f, 0.023f)),

            Guard("Knobbed", false,
                S(0f, 0.022f, 0.022f),
                S(0.015f, 0.036f, 0.036f),
                S(0.032f, 0.020f, 0.027f),
                S(0.09f, 0.025f, 0.035f),
                S(0.148f, 0.020f, 0.027f),
                S(0.165f, 0.036f, 0.036f),
                S(0.18f, 0.022f, 0.022f))
        };
    }
}
