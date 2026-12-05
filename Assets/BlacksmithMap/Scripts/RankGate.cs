using UnityEngine;

namespace BlacksmithMap
{
    // Fence that stays closed until the player reaches a rank.
    // Ranks: 0 Apprentice, 1 Blacksmith, 2 Artisan, 3 Master.
    public class RankGate : MonoBehaviour
    {
        [SerializeField, Range(0, 3)] int requiredRank = 2;

        // Call after loading the save and on every rank up.
        public void ApplyRank(int playerRank)
        {
            gameObject.SetActive(playerRank < requiredRank);
        }
    }
}
