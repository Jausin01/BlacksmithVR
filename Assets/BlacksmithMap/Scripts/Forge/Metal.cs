namespace BlacksmithMap.Forge
{
    public enum MetalKind { Copper, Iron, Silver, Gold }

    // How each metal behaves at the forge. Change the numbers here to tune the game.
    public class Metal
    {
        const float WorkableMargin = 150f;   // below the ideal range it can still be shaped

        public readonly string name;
        public readonly float idealFrom, idealTo;   // celsius
        public readonly float damagedAbove;
        public readonly float beat;                 // seconds between blows

        Metal(string name, float idealFrom, float idealTo, float damagedAbove, float beat)
        {
            this.name = name;
            this.idealFrom = idealFrom;
            this.idealTo = idealTo;
            this.damagedAbove = damagedAbove;
            this.beat = beat;
        }

        public float WorkableFrom => idealFrom - WorkableMargin;

        // Same order as MetalKind.
        static readonly Metal[] all =
        {
            new Metal("Copper", 750f, 900f, 1000f, 1.1f),
            new Metal("Iron", 950f, 1150f, 1300f, 0.95f),
            new Metal("Silver", 650f, 780f, 900f, 0.8f),
            new Metal("Gold", 780f, 880f, 1000f, 0.7f)
        };

        public static Metal Of(MetalKind kind) => all[(int)kind];
    }
}
