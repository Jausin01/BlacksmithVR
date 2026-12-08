using BlacksmithMap.Impact;
using UnityEngine;

namespace BlacksmithMap.Progress
{
    // One level of a tool, for sale in the shop. Create one with Assets > Create > Blacksmith > Tool Tier.
    // The asset name is the name shown in the game and the id used when saving.
    [CreateAssetMenu(menuName = "Blacksmith/Tool Tier", fileName = "NewToolTier")]
    public class ToolTier : ScriptableObject
    {
        public ToolKind kind;
        [Tooltip("1 is the tool the player starts with. Each level is bought after the one before it.")]
        [Min(2)] public int level = 2;
        [Min(0)] public int price = 100;
        [Tooltip("Shown in the shop. The asset name is used when empty.")]
        [SerializeField] string title;
        [Tooltip("The tool prefab shown on the shop table and in the hand once this level is bought.")]
        public GameObject model;
        [Tooltip("Axe: how many times faster a tree falls. Hammer: how much wider the timing and aim windows are. Pickaxe: not used, the level decides which ores break.")]
        [Min(1f)] public float power = 1.5f;

        public string Title => string.IsNullOrEmpty(title) ? name : title;
    }
}
