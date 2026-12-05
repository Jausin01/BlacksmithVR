using UnityEngine;

namespace BlacksmithMap.Collect
{
    // Keeps one hidden model of each material and creates the real ones from it.
    public class ItemCatalog : MonoBehaviour
    {
        public const string ViewName = "View";

        public Pickup[] templates;   // same order as ItemKind, inactive in the scene
        public Inventory inventory;

        public Pickup Spawn(ItemKind kind, Vector3 position, bool fromInventory)
        {
            var template = templates[(int)kind];
            if (!template) return null;

            var item = Instantiate(template, position, Random.rotation);
            item.gameObject.SetActive(true);
            item.Setup(inventory, fromInventory);
            return item;
        }

        // Only the looks, for showing in menus.
        public GameObject View(ItemKind kind, Transform parent)
        {
            var template = templates[(int)kind];
            var view = template ? template.transform.Find(ViewName) : null;
            return view ? Instantiate(view.gameObject, parent) : null;
        }

        // Pieces that break off a rock or a tree, pushed towards the player.
        public void Scatter(ItemKind kind, Vector3 from, int count)
        {
            var camera = Camera.main;
            Vector3 towards = camera ? camera.transform.position - from : Vector3.forward;
            towards.y = 0f;
            towards.Normalize();

            for (int i = 0; i < count; i++)
            {
                var item = Spawn(kind, from + towards * 0.2f + Random.insideUnitSphere * 0.1f, false);
                if (!item) return;

                Vector3 push = towards * Random.Range(0.4f, 1f) + Random.insideUnitSphere * 0.5f;
                push.y = Random.Range(0.8f, 1.6f);
                item.Toss(push);
            }
        }
    }
}
