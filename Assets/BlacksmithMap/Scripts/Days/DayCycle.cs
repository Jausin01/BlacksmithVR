using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlacksmithMap.Days
{
    // Counts the days and tells everything registered that a new one has started.
    public static class DayCycle
    {
        static readonly List<IDailyReset> things = new List<IDailyReset>();

        public static int Number { get; private set; } = 1;
        public static event Action Started;

        // Statics survive when Unity does not reload the domain on Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear()
        {
            things.Clear();
            Number = 1;
            Started = null;
        }

        // Used by the save system: sets the day without starting it.
        public static void Restore(int day) => Number = Mathf.Max(1, day);

        public static void Register(IDailyReset thing)
        {
            if (!things.Contains(thing)) things.Add(thing);
        }

        public static void Unregister(IDailyReset thing) => things.Remove(thing);

        public static void StartNewDay()
        {
            Number++;
            foreach (var thing in things.ToArray()) thing.NewDay();   // a copy, in case one registers or leaves
            Started?.Invoke();
        }
    }
}
