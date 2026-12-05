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
        const int Columns = 3;
        const float Spacing = 0.15f, SlotSize = 0.135f;
        const float Distance = 0.5f, Drop = 0.3f;
        const float TakeReach = 0.08f;
        const float ViewSize = 0.065f;

        class Slot
        {
            public ItemKind kind;
            public Transform root;
            public TextMeshPro label;
            public GameObject view;
        }

        public ItemCatalog catalog;
        public Material slotMaterial;

        readonly List<Slot> slots = new List<Slot>();
        readonly Dictionary<PlayerHand, Slot> touching = new Dictionary<PlayerHand, Slot>();
        Inventory inventory;
        InputAction toggle;
        Transform board;

        void Awake()
        {
            inventory = GetComponent<Inventory>();
            inventory.Changed += Refresh;

            toggle = new InputAction("Inventory", InputActionType.Button);
            toggle.AddBinding("<XRController>{LeftHand}/secondaryButton");
            toggle.AddBinding("<Keyboard>/i");
            toggle.performed += _ => Toggle();
            toggle.Enable();
        }

        void OnDestroy()
        {
            inventory.Changed -= Refresh;
            toggle.Dispose();
        }

        void Toggle()
        {
            if (!board) Build();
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
                head.transform.position + forward * Distance + Vector3.down * Drop,
                Quaternion.LookRotation(forward) * Quaternion.Euler(20f, 0f, 0f));
            Refresh();
        }

        void Build()
        {
            board = new GameObject("InventoryBoard").transform;
            int count = System.Enum.GetValues(typeof(ItemKind)).Length;
            int rows = Mathf.CeilToInt(count / (float)Columns);

            for (int i = 0; i < count; i++)
            {
                var slot = new Slot { kind = (ItemKind)i, root = new GameObject("Slot").transform };
                slot.root.SetParent(board, false);
                slot.root.localPosition = new Vector3(
                    (i % Columns - (Columns - 1) * 0.5f) * Spacing,
                    ((rows - 1) * 0.5f - i / Columns) * Spacing, 0f);

                Background(slot.root);
                slot.view = View(slot.kind, slot.root);
                slot.label = Label(slot.root);
                slots.Add(slot);
            }
            board.gameObject.SetActive(false);
        }

        void Background(Transform parent)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = Vector3.forward * 0.05f;
            quad.transform.localScale = Vector3.one * SlotSize;
            if (slotMaterial) quad.GetComponent<Renderer>().sharedMaterial = slotMaterial;
        }

        // A small copy of the material, fitted inside the slot.
        GameObject View(ItemKind kind, Transform parent)
        {
            var view = catalog ? catalog.View(kind, parent) : null;
            if (!view) return null;

            view.SetActive(true);
            var renderers = view.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return view;

            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            float largest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);

            float scale = ViewSize / Mathf.Max(largest, 0.001f);
            Vector3 offset = (bounds.center - view.transform.position) * scale;
            view.transform.localScale *= scale;
            view.transform.position = parent.position + Vector3.up * 0.012f - offset;
            return view;
        }

        static TextMeshPro Label(Transform parent)
        {
            var root = new GameObject("Label");
            root.transform.SetParent(parent, false);
            var label = root.AddComponent<TextMeshPro>();
            label.rectTransform.sizeDelta = new Vector2(SlotSize, 0.045f);
            label.rectTransform.localPosition = new Vector3(0f, -0.045f, 0f);
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = 0.17f;
            return label;
        }

        void Refresh()
        {
            foreach (var slot in slots)
            {
                int count = inventory.Count(slot.kind);
                slot.label.text = $"{ItemNames.Of(slot.kind)}\nx{count}";
                slot.label.color = count > 0 ? Color.white : new Color(1f, 1f, 1f, 0.35f);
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
            float bestDistance = TakeReach;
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
            if (!catalog || !inventory.Take(slot.kind)) return;

            var item = catalog.Spawn(slot.kind, hand.transform.position, true);
            if (!item) return;

            item.PickUp(hand.transform);
            hand.Carried = item;
            hand.Input.Vibrate(0.6f, 0.08f);
        }
    }
}
