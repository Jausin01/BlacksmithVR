using System;
using UnityEngine;

namespace BlacksmithMap.Collect
{
    // How many of each material the player is carrying.
    public class Inventory : MonoBehaviour
    {
        readonly int[] counts = new int[Enum.GetValues(typeof(ItemKind)).Length];

        const int TestStock = 3;   // temporary, to try crafting without a trip to forest and mine

        public event Action Changed;

        void Awake()
        {
            counts[(int)ItemKind.OakWood] = TestStock;
            counts[(int)ItemKind.IronOre] = TestStock;
            counts[(int)ItemKind.CopperOre] = TestStock;
        }

        public int Count(ItemKind kind) => counts[(int)kind];

        public void Add(ItemKind kind)
        {
            counts[(int)kind]++;
            Changed?.Invoke();
        }

        public bool Take(ItemKind kind)
        {
            if (counts[(int)kind] == 0) return false;

            counts[(int)kind]--;
            Changed?.Invoke();
            return true;
        }
    }
}
