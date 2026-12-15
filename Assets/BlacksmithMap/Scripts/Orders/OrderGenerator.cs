using System;
using System.Collections.Generic;
using BlacksmithMap.Forge;
using BlacksmithMap.Impact;
using BlacksmithMap.Progress;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BlacksmithMap.Orders
{
    // Makes requests out of nothing. A request is a metal, a pattern, a quality, maybe a gem and a customer, chosen
    // by chance among what the player can already make: the tools bought decide which metals, gems and
    // qualities can be asked for. The metals, patterns and customers are taken from the hand made requests
    // of the board, which also keeps them as a pool when nothing can be generated.
    //
    // A generated request has no asset, so it is saved as text: see Id and Rebuild.
    public class OrderGenerator
    {
        const string Prefix = "gen|";
        const char Separator = '|';
        const int Attempts = 24;

        readonly OrderGenerationRules rules;
        readonly Dictionary<string, MetalDefinition> metals = new Dictionary<string, MetalDefinition>();
        readonly Dictionary<string, ForgePattern> patterns = new Dictionary<string, ForgePattern>();
        readonly Dictionary<string, List<string>> customersByPattern = new Dictionary<string, List<string>>();
        readonly List<string> plainCustomers = new List<string>();   // those who asked for a sword of no pattern
        readonly List<string> allCustomers = new List<string>();

        public bool CanGenerate => metals.Count > 0 && patterns.Count > 0;

        public OrderGenerator(IEnumerable<OrderDefinition> pool, OrderGenerationRules rules)
        {
            this.rules = rules;
            foreach (var order in pool)
            {
                if (!order) continue;
                if (order.metal) metals[order.metal.name] = order.metal;

                if (order.pattern && !order.pattern.IsGuard)
                {
                    patterns[order.pattern.name] = order.pattern;
                    if (!customersByPattern.TryGetValue(order.pattern.name, out var list))
                        customersByPattern[order.pattern.name] = list = new List<string>();
                    AddOnce(list, order.customer);
                }
                else if (!order.pattern) AddOnce(plainCustomers, order.customer);

                AddOnce(allCustomers, order.customer);
            }
        }

        static void AddOnce(List<string> list, string text)
        {
            if (!string.IsNullOrEmpty(text) && !list.Contains(text)) list.Add(text);
        }

        // A new request that the player can make now, or none when every attempt was refused.
        public OrderDefinition Make(Func<OrderDefinition, bool> refused)
        {
            if (!CanGenerate) return null;

            int pickaxe = ToolProgress.LevelOf(ToolKind.Pickaxe);
            int hammer = ToolProgress.LevelOf(ToolKind.Hammer);

            for (int attempt = 0; attempt < Attempts; attempt++)
            {
                var metal = PickMetal(pickaxe);
                var pattern = Random.value < rules.anyPatternChance ? null : PickPattern();
                int quality = PickQuality(hammer);
                bool gem = pickaxe >= rules.gemPickaxeLevel && Random.value < rules.gemChance;

                var order = Build(metal, pattern, quality, gem, Pay(metal, pattern, quality, gem), PickCustomer(pattern));
                if (!refused(order)) return order;
                UnityEngine.Object.Destroy(order);
            }
            return null;
        }

        // The request that an id stands for, or none when its metal or pattern is gone.
        public OrderDefinition Rebuild(string id)
        {
            if (string.IsNullOrEmpty(id) || !id.StartsWith(Prefix)) return null;

            var part = id.Split(Separator);
            if (part.Length < 7) return null;

            MetalDefinition metal = null;
            ForgePattern pattern = null;
            if (part[1] != "-" && !metals.TryGetValue(part[1], out metal)) return null;
            if (part[2] != "-" && !patterns.TryGetValue(part[2], out pattern)) return null;
            if (!int.TryParse(part[3], out int quality) || !int.TryParse(part[5], out int pay)) return null;

            return Build(metal, pattern, quality, part[4] == "1", pay, part[6]);
        }

        // ---- The choices

        MetalDefinition PickMetal(int pickaxe)
        {
            if (Random.value < rules.anyMetalChance) return null;

            var options = new List<MetalDefinition>();
            var weights = new List<float>();
            foreach (var metal in metals.Values)
            {
                var rule = rules.Find(metal.name);
                int unlock = rule?.pickaxeLevel ?? 1;
                if (unlock > pickaxe) continue;

                options.Add(metal);
                weights.Add(1f + rules.newerMetalWeight * (unlock - 1));
            }
            return options.Count > 0 ? options[Weighted(weights)] : null;
        }

        ForgePattern PickPattern()
        {
            int pick = Random.Range(0, patterns.Count), index = 0;
            foreach (var pattern in patterns.Values)
                if (index++ == pick) return pattern;
            return null;
        }

        int PickQuality(int hammer)
        {
            int slot = Mathf.Clamp(hammer - 1, 0, rules.bestQualityByHammer.Length - 1);
            int best = Mathf.Clamp(rules.bestQualityByHammer[slot], 0, rules.qualityWeights.Length - 1);

            var weights = new List<float>();
            for (int i = 0; i <= best; i++) weights.Add(rules.qualityWeights[i]);
            return Weighted(weights);
        }

        string PickCustomer(ForgePattern pattern)
        {
            var list = pattern ? (customersByPattern.TryGetValue(pattern.name, out var own) ? own : allCustomers) : plainCustomers;
            if (list.Count == 0) list = allCustomers;
            return list.Count > 0 ? list[Random.Range(0, list.Count)] : "Traveller";
        }

        static int Weighted(List<float> weights)
        {
            float total = 0f;
            foreach (float weight in weights) total += weight;

            float roll = Random.value * total;
            for (int i = 0; i < weights.Count; i++)
            {
                roll -= weights[i];
                if (roll <= 0f) return i;
            }
            return weights.Count - 1;
        }

        // ---- The pay, rounded to 5 coins

        int Pay(MetalDefinition metal, ForgePattern pattern, int quality, bool gem)
        {
            int basePay = metal ? rules.Find(metal.name)?.basePay ?? rules.anyMetalPay : rules.anyMetalPay;
            float shape = pattern ? rules.patternBase + pattern.Hits * rules.perBlow : rules.plainSwordPay;
            float grade = rules.qualityPay[Mathf.Clamp(quality, 0, rules.qualityPay.Length - 1)];

            float pay = basePay * shape * grade * (gem ? rules.gemPay : 1f);
            return Mathf.Max(5, Mathf.RoundToInt(pay / 5f) * 5);
        }

        // ---- The request itself

        OrderDefinition Build(MetalDefinition metal, ForgePattern pattern, int quality, bool gem, int pay, string customer)
        {
            var order = ScriptableObject.CreateInstance<OrderDefinition>();
            order.hideFlags = HideFlags.HideAndDontSave;
            order.metal = metal;
            order.pattern = pattern;
            order.minRarity = (Rarity)quality;
            order.wantsGem = gem;
            order.payment = pay;
            order.customer = customer;
            order.name = string.Join(Separator.ToString(), "gen", metal ? metal.name : "-", pattern ? pattern.name : "-",
                quality, gem ? 1 : 0, pay, customer);
            return order;
        }
    }
}
