using BlacksmithMap.Days;
using UnityEngine;

namespace BlacksmithMap.Collect
{
    // When the ore rock breaks it loses its ore and pieces fall out.
    [RequireComponent(typeof(OreNode))]
    public class MineDrops : MonoBehaviour, IDailyReset
    {
        public ItemCatalog catalog;
        public Mesh minedMesh;
        public ItemDefinition drop;   // what the rock gives

        OreNode node;
        Mesh fullMesh;   // the rock with its ore, kept when it is mined

        void Awake()
        {
            node = GetComponent<OreNode>();
            node.onBroken ??= new UnityEngine.Events.UnityEvent();
            node.onBroken.AddListener(Break);
            DayCycle.Register(this);
        }

        void OnDestroy()
        {
            node.onBroken?.RemoveListener(Break);
            DayCycle.Unregister(this);
        }

        // A new day: the ore grows back.
        public void NewDay()
        {
            var filter = GetComponentInChildren<MeshFilter>();
            if (fullMesh && filter)
            {
                filter.sharedMesh = fullMesh;
                if (filter.TryGetComponent<MeshCollider>(out var shape)) shape.sharedMesh = fullMesh;
            }
            node.Restore();
        }

        void Break()
        {
            var filter = GetComponentInChildren<MeshFilter>();
            var bounds = filter.GetComponent<Renderer>().bounds;

            if (minedMesh)
            {
                if (!fullMesh) fullMesh = filter.sharedMesh;
                filter.sharedMesh = minedMesh;
                if (filter.TryGetComponent<MeshCollider>(out var shape)) shape.sharedMesh = minedMesh;
            }

            var camera = Camera.main;
            var front = camera ? bounds.ClosestPoint(camera.transform.position) : bounds.center;
            front.y = Mathf.Max(front.y, bounds.center.y);
            if (catalog) catalog.Scatter(drop, front, Random.Range(2, 4));
        }
    }
}
