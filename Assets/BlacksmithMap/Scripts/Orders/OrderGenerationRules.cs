using System;
using UnityEngine;

namespace BlacksmithMap.Orders
{
    // The numbers behind the generated requests. They live in the Inspector of the order board,
    // so the balance can be changed without touching code.
    [Serializable]
    public class OrderGenerationRules
    {
        [Serializable]
        public struct MetalRule
        {
            [Tooltip("The name of the metal asset.")]
            public string metal;
            [Tooltip("The pickaxe level that breaks the ore of this metal. The metal is asked for from then on.")]
            [Min(1)] public int pickaxeLevel;
            [Tooltip("Coins for a plain sword of this metal at the lowest quality.")]
            [Min(1)] public int basePay;
        }

        [Tooltip("Metals in the order of the game. A metal that is not listed is asked for from the start.")]
        public MetalRule[] metals =
        {
            new MetalRule { metal = "Iron", pickaxeLevel = 1, basePay = 40 },
            new MetalRule { metal = "Copper", pickaxeLevel = 1, basePay = 55 },
            new MetalRule { metal = "Silver", pickaxeLevel = 2, basePay = 75 },
            new MetalRule { metal = "Gold", pickaxeLevel = 2, basePay = 100 },
            new MetalRule { metal = "Cobalt", pickaxeLevel = 4, basePay = 135 },
            new MetalRule { metal = "Jade", pickaxeLevel = 5, basePay = 170 },
        };

        [Header("What can be asked")]
        [Tooltip("Chance of a request that accepts any metal.")]
        [Range(0f, 1f)] public float anyMetalChance = 0.08f;
        [Tooltip("Chance of a request for a plain sword, of any pattern.")]
        [Range(0f, 1f)] public float anyPatternChance = 0.15f;
        [Tooltip("Chance of a request for a gem in the sword.")]
        [Range(0f, 1f)] public float gemChance = 0.2f;
        [Tooltip("Gems can be mined with this pickaxe level, so no request asks for one before it.")]
        [Min(1)] public int gemPickaxeLevel = 3;
        [Tooltip("The newest metals are asked for a bit more often: 0 is the same chance for all.")]
        [Min(0f)] public float newerMetalWeight = 0.5f;

        [Header("Quality")]
        [Tooltip("The best quality asked for with the hammer at level 1, 2 and 3 or more. 1 is Uncommon.")]
        public int[] bestQualityByHammer = { 1, 2, 3 };
        [Tooltip("How often each quality is asked for: Common, Uncommon, Rare, Epic.")]
        public float[] qualityWeights = { 5f, 3f, 2f, 1f };

        [Header("Pay")]
        [Tooltip("Pay multiplier of each quality: Common, Uncommon, Rare, Epic.")]
        public float[] qualityPay = { 1f, 2.2f, 3.5f, 5.5f };
        [Tooltip("A harder pattern (more blows) pays more: pay x (this + blows x per blow).")]
        public float patternBase = 0.55f, perBlow = 0.05f;
        [Tooltip("Pay multiplier of a plain sword.")]
        public float plainSwordPay = 0.9f;
        [Tooltip("Pay multiplier when the sword needs a gem.")]
        public float gemPay = 1.8f;
        [Tooltip("The metal of an any-metal request is paid like this one.")]
        public int anyMetalPay = 30;

        public MetalRule? Find(string metal)
        {
            foreach (var rule in metals)
                if (rule.metal == metal) return rule;
            return null;
        }
    }
}
