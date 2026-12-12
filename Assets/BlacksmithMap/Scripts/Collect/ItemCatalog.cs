using UnityEngine;

namespace BlacksmithMap.Collect
{
    // Creates the gatherable materials in the world, from the prefab of each item.
    public class ItemCatalog : MonoBehaviour
    {
        public const string ViewName = "View";

        public Inventory inventory;

        const float ClearOfPlayer = 0.7f;   // metres from the head, sideways, where drops may not land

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

        // Drops pieces on the ground around a broken object, in a ring just outside it. The pieces stay away
        // from the player, so they never appear on their hands or body, and they only settle where they are.
        public void Scatter(ItemDefinition item, Vector3 centre, int count, Transform source = null, float radius = 0.3f)
        {
            var camera = Camera.main;
            float offset = Random.Range(0f, 360f);

            for (int i = 0; i < count; i++)
            {
                Vector3 spot = RingSpot(centre, radius, offset + i * 360f / count, camera, source);
                var pickup = Spawn(item, GroundBelow(spot, source) + Vector3.up * 0.06f, false);
                if (!pickup) return;

                pickup.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                pickup.Toss(Vector3.zero);
            }
        }

        // A point on the ring that is not next to the player: other angles are tried if it is.
        static Vector3 RingSpot(Vector3 centre, float radius, float angle, Camera camera, Transform source)
        {
            Vector3 spot = centre;
            for (int tries = 0; tries < 12; tries++)
            {
                float yaw = angle + (tries == 0 ? Random.Range(-25f, 25f) : Random.Range(0f, 360f));
                spot = centre + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * (radius + Random.Range(0.02f, 0.12f));
                if (!camera) break;

                Vector3 away = spot - camera.transform.position;
                away.y = 0f;
                if (away.sqrMagnitude > ClearOfPlayer * ClearOfPlayer) break;
            }
            return spot;
        }

        // The ground under a point, not counting the object that was broken, loose items and triggers.
        static Vector3 GroundBelow(Vector3 point, Transform source)
        {
            var hits = Physics.RaycastAll(point + Vector3.up * 0.3f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                if (source && hit.collider.transform.IsChildOf(source)) continue;
                if (hit.collider.GetComponentInParent<Player.Carryable>()) continue;
                return hit.point;
            }
            return point;   // no ground found: stay where the object broke
        }
    }
}
