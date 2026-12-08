using System;
using System.Collections.Generic;
using System.IO;
using BlacksmithMap.Days;
using UnityEngine;

namespace BlacksmithMap.Saving
{
    // Three save slots, as JSON files in the persistent data folder. The game saves when the player sleeps.
    // Each ISaveable writes its own entry, so this class knows nothing about the systems it saves.
    public static class SaveSystem
    {
        public const int Slots = 3;
        const int Version = 1;

        static readonly List<ISaveable> saveables = new List<ISaveable>();

        // The slot being played, or -1 before one was picked in the menu.
        public static int Current { get; private set; } = -1;

        // Statics survive when Unity does not reload the domain on Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear()
        {
            saveables.Clear();
            Current = -1;
        }

        public static void Register(ISaveable saveable)
        {
            if (!saveables.Contains(saveable)) saveables.Add(saveable);
        }

        public static void Unregister(ISaveable saveable) => saveables.Remove(saveable);

        public static SlotInfo Peek(int slot) =>
            TryRead(slot, out var data) ? new SlotInfo(true, data.day, data.savedAt) : new SlotInfo(false, 0, "");

        // Starts a game in a slot from the way the world is now, and writes it at once.
        public static void NewGame(int slot)
        {
            Current = slot;
            DayCycle.Restore(1);
            Save();
        }

        public static bool Load(int slot)
        {
            if (!TryRead(slot, out var data)) return false;

            Current = slot;
            DayCycle.Restore(data.day);
            foreach (var entry in data.entries)
            {
                var saveable = saveables.Find(item => item.SaveKey == entry.key);
                if (saveable == null) continue;

                try { saveable.Restore(entry.json); }
                catch (Exception error) { Debug.LogError($"Save: could not restore '{entry.key}': {error.Message}"); }
            }
            return true;
        }

        // Writes the slot being played. Does nothing when no slot was picked.
        public static bool Save()
        {
            if (Current < 0) return false;

            var data = new SaveData { version = Version, day = DayCycle.Number, savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm") };
            foreach (var saveable in saveables)
                data.entries.Add(new SaveData.Entry { key = saveable.SaveKey, json = saveable.Capture() });

            try
            {
                // Written beside the file first, so a crash half way never leaves a broken save.
                string path = PathFor(Current), temp = path + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(data));
                if (File.Exists(path)) File.Delete(path);
                File.Move(temp, path);
                return true;
            }
            catch (Exception error)
            {
                Debug.LogError($"Save: could not write slot {Current + 1}: {error.Message}");
                return false;
            }
        }

        static string PathFor(int slot) => Path.Combine(Application.persistentDataPath, $"save_{slot + 1}.json");

        static bool TryRead(int slot, out SaveData data)
        {
            data = null;
            try
            {
                string path = PathFor(slot);
                if (!File.Exists(path)) return false;

                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                return data != null && data.version == Version;
            }
            catch (Exception error)
            {
                Debug.LogError($"Save: could not read slot {slot + 1}: {error.Message}");
                return false;
            }
        }
    }
}
