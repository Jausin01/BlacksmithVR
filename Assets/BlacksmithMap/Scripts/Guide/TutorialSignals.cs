using System;

namespace BlacksmithMap.Guide
{
    // Things the player does that the tutorial waits for.
    public enum TutorialEvent
    {
        OreMined, Stored, TreeFelled, BarPoured, Hammered, BladeFinished, Quenched,
        GuardFitted, GripFitted, OrderTaken, Delivered, Slept, ToolBought
    }

    // The game tells the tutorial what the player did. Nobody has to be listening.
    public static class TutorialSignals
    {
        public static event Action<TutorialEvent> Raised;

        public static void Raise(TutorialEvent what) => Raised?.Invoke(what);
    }
}
