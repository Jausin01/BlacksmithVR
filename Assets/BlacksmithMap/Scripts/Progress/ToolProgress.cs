using System;
using System.Collections.Generic;
using BlacksmithMap.Impact;
using BlacksmithMap.Orders;
using BlacksmithMap.Saving;
using UnityEngine;

namespace BlacksmithMap.Progress
{
    // The level of each tool the player owns. A new level is bought in the shop and replaces the old tool.
    // Level 1 is the tool the player starts with.
    public class ToolProgress : MonoBehaviour, ISaveable
    {
        [Tooltip("Every level that can be bought.")]
        [SerializeField] ToolTier[] tiers = new ToolTier[0];

        readonly Dictionary<ToolKind, int> levels = new Dictionary<ToolKind, int>();

        public static ToolProgress Main { get; private set; }

        public event Action Changed;

        public IReadOnlyList<ToolTier> Tiers => tiers;

        [Serializable]
        struct Saved
        {
            public int[] levels;   // one per tool kind, in the order of the enum
        }

        public string SaveKey => "tools";

        void Awake() => Main = this;
        void OnEnable() => SaveSystem.Register(this);
        void OnDisable() => SaveSystem.Unregister(this);

        public string Capture()
        {
            var kinds = (ToolKind[])Enum.GetValues(typeof(ToolKind));
            var saved = new Saved { levels = new int[kinds.Length] };
            for (int i = 0; i < kinds.Length; i++) saved.levels[i] = Level(kinds[i]);
            return JsonUtility.ToJson(saved);
        }

        public void Restore(string json)
        {
            var saved = JsonUtility.FromJson<Saved>(json);
            var kinds = (ToolKind[])Enum.GetValues(typeof(ToolKind));
            for (int i = 0; i < kinds.Length && i < saved.levels.Length; i++) SetLevel(kinds[i], saved.levels[i]);
        }

        void OnDestroy()
        {
            if (Main == this) Main = null;
        }

        // The level of a tool. Without progress in the scene every tool stays at level 1.
        public static int LevelOf(ToolKind kind) => Main ? Main.Level(kind) : 1;

        // How much stronger the tool is than at level 1 (see ToolTier.power).
        public static float PowerOf(ToolKind kind) => Main ? Main.Power(kind) : 1f;

        public int Level(ToolKind kind) => levels.TryGetValue(kind, out int level) ? level : 1;

        public float Power(ToolKind kind)
        {
            var tier = At(kind, Level(kind));
            return tier ? tier.power : 1f;
        }

        // The next level of a tool that can be bought, or none when it is at the top.
        public ToolTier Next(ToolKind kind) => At(kind, Level(kind) + 1);

        public bool Owns(ToolTier tier) => tier && Level(tier.kind) >= tier.level;

        // Buys the next level of a tool. Levels cannot be skipped.
        public bool TryBuy(ToolTier tier, Wallet wallet)
        {
            if (!tier || tier != Next(tier.kind) || !wallet.TrySpend(tier.price)) return false;

            levels[tier.kind] = tier.level;
            Changed?.Invoke();
            return true;
        }

        // Used by the save system.
        public void SetLevel(ToolKind kind, int level)
        {
            levels[kind] = Mathf.Max(1, level);
            Changed?.Invoke();
        }

        // The tier of a tool at a level. Level 1 is the starting tool, so it has none.
        public ToolTier At(ToolKind kind, int level)
        {
            foreach (var tier in tiers)
                if (tier && tier.kind == kind && tier.level == level) return tier;
            return null;
        }
    }
}
