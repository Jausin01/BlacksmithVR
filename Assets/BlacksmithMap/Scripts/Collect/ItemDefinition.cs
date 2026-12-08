using BlacksmithMap.Forge;
using UnityEngine;

namespace BlacksmithMap.Collect
{
    // One kind of gatherable material. Create one with Assets > Create > Blacksmith > Item,
    // then add it to the Items list of the Inventory. The asset name is its save id.
    [CreateAssetMenu(menuName = "Blacksmith/Item", fileName = "NewItem")]
    public class ItemDefinition : ScriptableObject
    {
        public string displayName = "Item";
        public Pickup prefab;            // what lies in the world; its "View" child is shown in menus
        public MetalDefinition melts;    // set on ores: the metal the smelter makes from it
        public bool isWood;              // can be carved into a grip

        [Header("Gem (socketed into a finished sword)")]
        public bool isGem;
        [Tooltip("Rarity levels the gem adds to the sword.")]
        [Min(0)] public int rarityBoost;
        [Tooltip("Extra share of the payment, 0.4 = 40% more.")]
        [Min(0f)] public float payBonus;

        public string Id => name;
    }
}
