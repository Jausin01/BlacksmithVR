using UnityEngine;

namespace BlacksmithMap.Forge
{
    // How one metal behaves. Create one with Assets > Create > Blacksmith > Metal and add it to
    // the ore it comes from (Item > Melts). The asset name is the name shown in the game.
    [CreateAssetMenu(menuName = "Blacksmith/Metal", fileName = "NewMetal")]
    public class MetalDefinition : ScriptableObject
    {
        [Header("Forging (celsius)")]
        public float idealFrom = 950f;
        public float idealTo = 1150f;
        public float damagedAbove = 1300f;
        [Tooltip("Metal below this much under the ideal range can still be shaped.")]
        public float workableMargin = 150f;
        [Tooltip("Seconds between blows of the rhythm.")]
        public float beat = 1f;

        [Header("Smelting")]
        public float smeltSeconds = 14f;
        public Ingot barPrefab;

        public float WorkableFrom => idealFrom - workableMargin;
    }
}
