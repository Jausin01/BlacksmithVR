namespace BlacksmithMap.Collect
{
    // Everything that can be gathered. Ores come first, in the same order as OreType.
    public enum ItemKind
    {
        IronOre, CopperOre, SilverOre, GoldOre, Ruby, Sapphire,
        OakWood, PineWood, BirchWood
    }

    public static class ItemNames
    {
        // Same order as ItemKind.
        static readonly string[] names =
        {
            "Iron ore", "Copper ore", "Silver ore", "Gold ore", "Ruby", "Sapphire",
            "Oak wood", "Pine wood", "Birch wood"
        };

        public static string Of(ItemKind kind) => names[(int)kind];
    }
}
