using BlacksmithMap.Orders;
using UnityEngine;

namespace BlacksmithMap.Progress
{
    // The table of the shop. It keeps the three displays up to date and takes the coins.
    public class ToolShop : MonoBehaviour
    {
        [SerializeField] ShopDisplay[] displays = new ShopDisplay[0];
        [Tooltip("Found in the scene when empty.")]
        [SerializeField] Wallet wallet;

        ToolProgress progress;

        void Start()
        {
            if (!wallet) wallet = FindAnyObjectByType<Wallet>();
            progress = ToolProgress.Main;
            if (progress) progress.Changed += Refresh;
            Refresh();
        }

        void OnDestroy()
        {
            if (progress) progress.Changed -= Refresh;
        }

        // False when the coins are not enough.
        public bool TryBuy(ToolTier tier) => progress && wallet && progress.TryBuy(tier, wallet);

        void Refresh()
        {
            foreach (var display in displays)
                if (display) display.Refresh();
        }
    }
}
