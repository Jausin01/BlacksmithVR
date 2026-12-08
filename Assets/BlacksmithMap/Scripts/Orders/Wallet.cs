using System;
using BlacksmithMap.Days;
using BlacksmithMap.Saving;
using UnityEngine;

namespace BlacksmithMap.Orders
{
    // The coins of the player.
    public class Wallet : MonoBehaviour, IDailyReset, ISaveable
    {
        [SerializeField, Min(0)] int coins;
        [Tooltip("Earned by deliveries, paid the next day.")]
        [SerializeField, Min(0)] int pending;

        public event Action Changed;

        public int Coins => coins;
        public int Pending => pending;

        [Serializable]
        struct Saved
        {
            public int coins, pending;
        }

        public string SaveKey => "wallet";

        void OnEnable()
        {
            DayCycle.Register(this);
            SaveSystem.Register(this);
        }

        void OnDisable()
        {
            DayCycle.Unregister(this);
            SaveSystem.Unregister(this);
        }

        public string Capture() => JsonUtility.ToJson(new Saved { coins = coins, pending = pending });

        public void Restore(string json)
        {
            var saved = JsonUtility.FromJson<Saved>(json);
            coins = saved.coins;
            pending = saved.pending;
            Changed?.Invoke();
        }

        // The pay of the deliveries arrives with the new day.
        public void NewDay() => PayPending();

        public void Add(int amount)
        {
            coins += amount;
            Changed?.Invoke();
        }

        // Payment for a delivery: it arrives when the player sleeps.
        public void AddPending(int amount)
        {
            pending += amount;
            Changed?.Invoke();
        }

        // Called when a new day starts.
        [ContextMenu("Pay Pending")]
        public void PayPending()
        {
            coins += pending;
            pending = 0;
            Changed?.Invoke();
        }

        public bool TrySpend(int amount)
        {
            if (amount > coins) return false;

            coins -= amount;
            Changed?.Invoke();
            return true;
        }
    }
}
