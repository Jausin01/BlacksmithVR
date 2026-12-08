namespace BlacksmithMap.Saving
{
    // A system that keeps part of the game in the save. It registers itself with SaveSystem while enabled
    // and writes and reads only its own data, as JSON.
    public interface ISaveable
    {
        // Names its part of the save file. It must never change once a game was saved with it.
        string SaveKey { get; }

        string Capture();
        void Restore(string json);
    }
}
