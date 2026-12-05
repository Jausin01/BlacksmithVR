using BlacksmithMap.Collect;
using BlacksmithMap.Player;

namespace BlacksmithMap.Forge
{
    public enum PartKind { Guard, Grip }

    // A ready made part waiting to be fitted on a blade.
    public class SwordPart : Carryable
    {
        public PartKind kind;
        public string style;
        public ItemKind wood = ItemKind.OakWood;   // what a grip was carved from
    }
}
