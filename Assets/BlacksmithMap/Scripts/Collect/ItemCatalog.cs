using UnityEngine;

namespace BlacksmithMap.Collect
{
    // Creates the gatherable materials in the world, from the prefab of each item.
    public class ItemCatalog : MonoBehaviour
    {
        public const string ViewName = "View";

        public Inventory inventory;

        public Pickup Spawn(ItemDefinition item, Vector3 position, bool fromInventory)
        {
            if (!item || !item.prefab) return null;

            var pickup = Instantiate(item.prefab, position, Random.rotation);
            pickup.gameObject.SetActive(true);
            pickup.Setup(inventory, fromInventory);
            return pickup;
        }

        // Only the looks, for showing in menus.
        public GameObject View(ItemDefinition item, Transform parent)
        {
            var view = item && item.prefab ? item.prefab.transform.Find(ViewName) : null;
            return view ? Instantiate(view.gameObject, parent) : null;
        }

        // Pieces that break off a rock or a tree, pushed towards the player.
        public void Scatter(ItemDefinition item, Vector3 from, int count)
        {
            var camera = Camera.main;
            Vector3 towards = camera ? camera.transform.position - from : Vector3.forward;
            towards.y = 0f;
            towards.Normalize();

            for (int i = 0; i < count; i++)
            {
                var pickup = Spawn(item, from + towards * 0.2f + Random.insideUnitSphere * 0.1f, false);
                if (!pickup) return;

                Vector3 push = towards * Random.Range(0.4f, 1f) + Random.insideUnitSphere * 0.5f;
                push.y = Random.Range(0.8f, 1.6f);
                pickup.Toss(push);
            }
        }
    }
}
