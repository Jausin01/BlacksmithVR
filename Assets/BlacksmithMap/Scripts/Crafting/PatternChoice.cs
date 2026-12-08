namespace BlacksmithMap.Crafting
{
    // One entry of the list a work place offers: the name shown on its button, and the group it belongs to
    // (blades and guards on the anvil). The panel makes one tab for each group.
    public readonly struct PatternChoice
    {
        public readonly string Title;
        public readonly string Group;

        public PatternChoice(string title, string group)
        {
            Title = title;
            Group = group;
        }
    }
}
