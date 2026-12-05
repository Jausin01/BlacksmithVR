using BlacksmithMap.Impact;
using UnityEngine;

namespace BlacksmithMap.Collect
{
    // A few axe blows fell the tree: it leaves a stump and some logs.
    [RequireComponent(typeof(StrikeTarget))]
    public class ChoppableTree : MonoBehaviour
    {
        const int HitsToFell = 5;
        const int Logs = 3;

        public ItemKind wood;
        public ItemCatalog catalog;
        public GameObject stump;     // inactive model

        StrikeTarget target;
        int hits;

        void Awake()
        {
            target = GetComponent<StrikeTarget>();
            target.Struck += OnStruck;
        }

        void OnDestroy() => target.Struck -= OnStruck;

        void OnStruck(Strike strike)
        {
            if (strike.tool != ToolKind.Axe || ++hits < HitsToFell) return;

            if (stump)
            {
                var left = Instantiate(stump, transform.position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                left.SetActive(true);
            }
            if (catalog) catalog.Scatter(wood, strike.point + strike.normal * 0.2f, Logs);
            gameObject.SetActive(false);
        }
    }
}
