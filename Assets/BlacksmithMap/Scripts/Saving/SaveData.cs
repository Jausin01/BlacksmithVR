using System;
using System.Collections.Generic;

namespace BlacksmithMap.Saving
{
    // The content of one save file.
    [Serializable]
    public class SaveData
    {
        [Serializable]
        public class Entry
        {
            public string key;
            public string json;
        }

        public int version;
        public int day;
        public string savedAt;
        public List<Entry> entries = new List<Entry>();
    }

    // What the slot list of the menu shows about a save.
    public readonly struct SlotInfo
    {
        public readonly bool exists;
        public readonly int day;
        public readonly string savedAt;

        public SlotInfo(bool exists, int day, string savedAt)
        {
            this.exists = exists;
            this.day = day;
            this.savedAt = savedAt;
        }
    }
}
