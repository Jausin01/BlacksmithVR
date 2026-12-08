using System;
using System.Collections.Generic;
using BlacksmithMap.Saving;
using UnityEngine;

namespace BlacksmithMap.Collect
{
    // How many of each material the player is carrying.
    public class Inventory : MonoBehaviour, ISaveable
    {
        [Serializable]
        public struct Stack
        {
            public ItemDefinition item;
            public int count;
        }

        [Tooltip("Every material the player can carry, in the order of the board.")]
        [SerializeField] ItemDefinition[] items = Array.Empty<ItemDefinition>();
        [Tooltip("What the player starts with. Used to try crafting without a trip to the mine.")]
        [SerializeField] Stack[] startingStock = Array.Empty<Stack>();

        readonly Dictionary<ItemDefinition, int> counts = new Dictionary<ItemDefinition, int>();

        public event Action Changed;

        public IReadOnlyList<ItemDefinition> Items => items;

        [Serializable]
        struct Saved
        {
            public string[] items;
            public int[] counts;
        }

        public string SaveKey => "inventory";

        void Awake()
        {
            foreach (var stack in startingStock)
                if (stack.item) counts[stack.item] = stack.count;
        }

        void OnEnable() => SaveSystem.Register(this);
        void OnDisable() => SaveSystem.Unregister(this);

        public string Capture()
        {
            var saved = new Saved { items = new string[items.Length], counts = new int[items.Length] };
            for (int i = 0; i < items.Length; i++)
            {
                saved.items[i] = items[i] ? items[i].name : "";
                saved.counts[i] = Count(items[i]);
            }
            return JsonUtility.ToJson(saved);
        }

        // Replaces what the player carries, including the starting stock.
        public void Restore(string json)
        {
            var saved = JsonUtility.FromJson<Saved>(json);
            counts.Clear();
            for (int i = 0; i < saved.items.Length; i++)
                foreach (var item in items)
                    if (item && item.name == saved.items[i]) counts[item] = saved.counts[i];
            Changed?.Invoke();
        }

        public int Count(ItemDefinition item) => item && counts.TryGetValue(item, out int count) ? count : 0;

        public void Add(ItemDefinition item)
        {
            counts[item] = Count(item) + 1;
            Changed?.Invoke();
        }

        public bool Take(ItemDefinition item)
        {
            if (Count(item) == 0) return false;

            counts[item]--;
            Changed?.Invoke();
            return true;
        }
    }
}
