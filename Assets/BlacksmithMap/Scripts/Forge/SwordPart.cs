using BlacksmithMap.Collect;
using BlacksmithMap.Player;

namespace BlacksmithMap.Forge
{
    public enum PartKind { Guard, Grip, Shaft }

    // A ready made part waiting to be fitted on a blade.
    public class SwordPart : Carryable
    {
        public PartKind kind;
        public string style;
        public ItemDefinition wood;   // what a grip was carved from
    }
}
