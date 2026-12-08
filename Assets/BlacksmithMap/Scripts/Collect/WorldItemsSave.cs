using System;
using System.Collections.Generic;
using BlacksmithMap.Player;
using BlacksmithMap.Saving;
using UnityEngine;

namespace BlacksmithMap.Collect
{
    // Saves the materials lying loose in the world (ore, logs, gems): which item, where and how it lies.
    // Loading removes what is lying now and puts the saved ones back.
    public class WorldItemsSave : MonoBehaviour, ISaveable
    {
        [Serializable]
        class Saved
        {
            public string[] items = Array.Empty<string>();
            public Vector3[] positions = Array.Empty<Vector3>();
            public Quaternion[] rotations = Array.Empty<Quaternion>();
        }

        [SerializeField] ItemCatalog catalog;

        public string SaveKey => "worldItems";

        void OnEnable() => SaveSystem.Register(this);
        void OnDisable() => SaveSystem.Unregister(this);

        public string Capture()
        {
            var items = new List<string>();
            var positions = new List<Vector3>();
            var rotations = new List<Quaternion>();

            foreach (var carryable in Carryable.Carryables)
            {
                if (!(carryable is Pickup pickup) || pickup.IsStored || pickup.IsHeld || !pickup.item) continue;
                items.Add(pickup.item.name);
                positions.Add(pickup.transform.position);
                rotations.Add(pickup.transform.rotation);
            }
            return JsonUtility.ToJson(new Saved { items = items.ToArray(), positions = positions.ToArray(), rotations = rotations.ToArray() });
        }

        public void Restore(string json)
        {
            if (!catalog || !catalog.inventory) return;
            var saved = JsonUtility.FromJson<Saved>(json);

            foreach (var carryable in new List<Carryable>(Carryable.Carryables))
            {
                if (!(carryable is Pickup pickup) || pickup.IsStored) continue;
                foreach (var hand in PlayerHand.All)
                    if (hand.Carried == pickup) hand.Carried = null;
                Destroy(pickup.gameObject);
            }

            for (int i = 0; i < saved.items.Length; i++)
            {
                var item = Find(saved.items[i]);
                var pickup = item ? catalog.Spawn(item, saved.positions[i], false) : null;
                if (pickup) pickup.transform.rotation = saved.rotations[i];
            }
        }

        ItemDefinition Find(string itemName)
        {
            foreach (var item in catalog.inventory.Items)
                if (item && item.name == itemName) return item;
            return null;
        }
    }
}
