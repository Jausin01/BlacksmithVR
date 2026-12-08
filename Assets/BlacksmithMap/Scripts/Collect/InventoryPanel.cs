using System.Collections.Generic;
using BlacksmithMap.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BlacksmithMap.Collect
{
    // The Y button of the left controller (I on the keyboard) opens a board of slots in front
    // of the player. Grab inside a slot to take one out.
    [RequireComponent(typeof(Inventory))]
    public class InventoryPanel : MonoBehaviour
    {
        [Header("Layout (metres)")]
        [SerializeField, Min(1)] int columns = 3;
        [SerializeField] float spacing = 0.15f;
        [SerializeField] float distance = 0.5f, drop = 0.3f;   // in front of the head, and below it
        [SerializeField] float takeReach = 0.08f;
        [SerializeField] float viewSize = 0.065f;               // the item model is fitted to this

        class Slot
        {
            public ItemDefinition item;
            public Transform root;
            public InventorySlotView ui;
            public GameObject view;
        }

        public ItemCatalog catalog;
        [Tooltip("One slot of the board: background, label and the place of the item model.")]
        public InventorySlotView slotPrefab;

        readonly List<Slot> slots = new List<Slot>();
        readonly Dictionary<PlayerHand, Slot> touching = new Dictionary<PlayerHand, Slot>();
        Inventory inventory;
        Transform board;

        void Awake()
        {
            inventory = GetComponent<Inventory>();
            inventory.Changed += Refresh;
            if (!catalog) catalog = FindAnyObjectByType<ItemCatalog>();   // it lives in the scene, not in the prefab
        }

        void OnEnable() => GameInput.Action(GameInput.Inventory).performed += OnToggle;

        void OnDisable()
        {
            var action = GameInput.Find(GameInput.Inventory);
            if (action != null) action.performed -= OnToggle;
        }

        void OnDestroy() => inventory.Changed -= Refresh;

        void OnToggle(InputAction.CallbackContext context) => Toggle();

        void Toggle()
        {
            if (!board)
            {
                if (!slotPrefab)
                {
                    Debug.LogWarning("Inventory: no slot prefab. Run Blacksmith > Fix Inventory Wiring.", this);
                    return;
                }
                Build();
            }
            bool open = !board.gameObject.activeSelf;
            board.gameObject.SetActive(open);
            if (open) Place();
        }

        // In front of the player, at chest height, and it stays there.
        void Place()
        {
            var head = Camera.main;
            if (!head) return;

            Vector3 forward = head.transform.forward;
            forward.y = 0f;
            forward.Normalize();
            board.SetPositionAndRotation(
                head.transform.position + forward * distance + Vector3.down * drop,
                Quaternion.LookRotation(forward) * Quaternion.Euler(20f, 0f, 0f));
            Refresh();
        }

        void Build()
        {
            board = new GameObject("InventoryBoard").transform;
            int count = inventory.Items.Count;
            int rows = Mathf.CeilToInt(count / (float)columns);

            for (int i = 0; i < count; i++)
            {
                var ui = Instantiate(slotPrefab, board);
                var slot = new Slot { item = inventory.Items[i], root = ui.transform, ui = ui };
                slot.root.localPosition = new Vector3(
                    (i % columns - (columns - 1) * 0.5f) * spacing,
                    ((rows - 1) * 0.5f - i / columns) * spacing, 0f);

                slot.view = View(slot.item, slot.root);
                slots.Add(slot);
            }
            board.gameObject.SetActive(false);
        }

        // A small copy of the material, fitted inside the slot.
        GameObject View(ItemDefinition item, Transform parent)
        {
            var view = catalog ? catalog.View(item, parent) : null;
            if (!view) return null;

            view.SetActive(true);
            var renderers = view.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return view;

            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            float largest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);

            float scale = viewSize / Mathf.Max(largest, 0.001f);
            Vector3 offset = (bounds.center - view.transform.position) * scale;
            view.transform.localScale *= scale;
            view.transform.position = parent.position + Vector3.up * 0.012f - offset;
            return view;
        }

        void Refresh()
        {
            foreach (var slot in slots)
            {
                int count = inventory.Count(slot.item);
                slot.ui.label.text = $"{slot.item.displayName}\nx{count}";
                slot.ui.label.color = count > 0 ? Color.white : new Color(1f, 1f, 1f, 0.35f);
                if (slot.view) slot.view.SetActive(count > 0);
            }
        }

        void Update()
        {
            if (!board || !board.gameObject.activeSelf) return;

            foreach (var hand in PlayerHand.All)
            {
                if (hand.Held || hand.Carried) continue;

                var near = Closest(hand.transform.position);
                touching.TryGetValue(hand, out var last);
                if (near != null && near != last) hand.Input.Vibrate(0.3f, 0.04f);
                touching[hand] = near;

                if (near != null && hand.GripDown) Take(hand, near);
            }
        }

        Slot Closest(Vector3 point)
        {
            Slot best = null;
            float bestDistance = takeReach;
            foreach (var slot in slots)
            {
                float distance = Vector3.Distance(point, slot.root.position);
                if (distance > bestDistance) continue;
                best = slot;
                bestDistance = distance;
            }
            return best;
        }

        void Take(PlayerHand hand, Slot slot)
        {
            if (!catalog || !inventory.Take(slot.item)) return;

            var item = catalog.Spawn(slot.item, hand.transform.position, true);
            if (!item) return;

            item.PickUp(hand.transform);
            hand.Carried = item;
            hand.Input.Vibrate(0.6f, 0.08f);
        }
    }
}
