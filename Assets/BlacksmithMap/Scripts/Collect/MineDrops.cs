using UnityEngine;

namespace BlacksmithMap.Collect
{
    // When the ore rock breaks it loses its ore and pieces fall out.
    [RequireComponent(typeof(OreNode))]
    public class MineDrops : MonoBehaviour
    {
        public ItemCatalog catalog;
        public Mesh minedMesh;

        OreNode node;

        void Awake()
        {
            node = GetComponent<OreNode>();
            node.onBroken ??= new UnityEngine.Events.UnityEvent();
            node.onBroken.AddListener(Break);
        }

        void OnDestroy() => node.onBroken?.RemoveListener(Break);

        void Break()
        {
            var filter = GetComponentInChildren<MeshFilter>();
            var bounds = filter.GetComponent<Renderer>().bounds;

            if (minedMesh)
            {
                filter.sharedMesh = minedMesh;
                if (filter.TryGetComponent<MeshCollider>(out var shape)) shape.sharedMesh = minedMesh;
            }

            var camera = Camera.main;
            var front = camera ? bounds.ClosestPoint(camera.transform.position) : bounds.center;
            front.y = Mathf.Max(front.y, bounds.center.y);
            if (catalog) catalog.Scatter((ItemKind)(int)node.Type, front, Random.Range(2, 4));
        }
    }
}
