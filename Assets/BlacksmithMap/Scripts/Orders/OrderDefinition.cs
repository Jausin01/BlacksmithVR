using BlacksmithMap.Forge;
using UnityEngine;

namespace BlacksmithMap.Orders
{
    // One request from a customer. Create one with Assets > Create > Blacksmith > Order and add it
    // to the pool of the order board. Empty metal or pattern means "any". The asset name is its save id.
    [CreateAssetMenu(menuName = "Blacksmith/Order", fileName = "NewOrder")]
    public class OrderDefinition : ScriptableObject
    {
        public string customer = "Customer";
        public MetalDefinition metal;
        [Tooltip("A blade pattern. Leave empty for any.")]
        public ForgePattern pattern;
        public Rarity minRarity = Rarity.Common;
        [Tooltip("The sword must have a gem set in it.")]
        public bool wantsGem;
        [Min(1)] public int payment = 50;

        public string Id => name;

        // True when a finished sword fits this request.
        public bool Accepts(Workpiece sword) =>
            (!metal || sword.Metal == metal) &&
            (pattern ? sword.Style == pattern : !sword.Style.Hafted) &&   // no pattern means a sword
            (!wantsGem || sword.Gem) &&
            sword.Rarity >= minRarity;

        // The wording used on the paper of the request.
        public string Wanted()
        {
            string what = (metal ? metal.name + " " : "") + (pattern ? pattern.Name + " " : "");
            if (pattern && pattern.Hafted) return what.TrimEnd();
            return what.Length == 0 ? "Any sword" : what + "sword";
        }

        public string Quality()
        {
            string quality = minRarity == Rarity.Common ? "Any quality" : $"{minRarity} or better";
            return wantsGem ? quality + "\nSet with a gem" : quality;
        }

        public string Reward() => $"{payment} coins";

        public string Describe()
        {
            string noun = pattern && pattern.Hafted ? "" : " sword";
            string what = $"{(metal ? metal.name : "Any metal")} {(pattern ? pattern.Name : "any")}{noun}";
            string rarity = minRarity == Rarity.Common ? "" : $"{minRarity}+ ";
            string gem = wantsGem ? " with a gem" : "";
            return $"{customer}\n{rarity}{what}{gem}  -  {payment} coins";
        }
    }
}
