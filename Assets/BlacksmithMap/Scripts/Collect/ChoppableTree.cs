using BlacksmithMap.Guide;
using BlacksmithMap.Days;
using BlacksmithMap.Impact;
using BlacksmithMap.Progress;
using UnityEngine;

namespace BlacksmithMap.Collect
{
    // A few axe blows fell the tree: it leaves a stump and some logs.
    [RequireComponent(typeof(StrikeTarget))]
    public class ChoppableTree : MonoBehaviour, IDailyReset
    {
        [SerializeField, Min(1)] int hitsToFell = 5;
        [SerializeField, Min(1)] int logs = 3;

        public ItemDefinition wood;
        public ItemCatalog catalog;
        public GameObject stump;     // inactive model

        StrikeTarget target;
        GameObject left;   // the stump
        float hits;   // a better axe counts for more than one

        void Awake()
        {
            target = GetComponent<StrikeTarget>();
            target.Struck += OnStruck;
            DayCycle.Register(this);   // stays registered while the tree is felled and inactive
        }

        void OnDestroy()
        {
            target.Struck -= OnStruck;
            DayCycle.Unregister(this);
        }

        // A new day: the tree has grown back.
        public void NewDay()
        {
            if (left) Destroy(left);
            hits = 0;
            gameObject.SetActive(true);
        }

        void OnStruck(Strike strike)
        {
            if (strike.tool != ToolKind.Axe) return;
            hits += ToolProgress.PowerOf(ToolKind.Axe);
            if (hits < hitsToFell) return;

            if (stump)
            {
                left = Instantiate(stump, transform.position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                left.SetActive(true);
            }
            if (catalog) catalog.Scatter(wood, transform.position + Vector3.up * 0.3f, logs, transform, 0.5f);
            TutorialSignals.Raise(TutorialEvent.TreeFelled);
            gameObject.SetActive(false);
        }
    }
}
