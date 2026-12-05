using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace BlacksmithMap.Comfort
{
    // Small factory for the world space menu, so no prefab has to be built by hand.
    public static class MenuWidgets
    {
        const float Scale = 0.001f;   // 1000 canvas units = 1 metre

        public static GameObject CreateCanvas(string name, Vector2 size, Color background)
        {
            var root = new GameObject(name, typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = Camera.main;
            root.AddComponent<TrackedDeviceGraphicRaycaster>();   // controllers and hands
            root.AddComponent<GraphicRaycaster>();                // mouse, for editor tests

            var rect = (RectTransform)root.transform;
            rect.sizeDelta = size;
            rect.localScale = Vector3.one * Scale;
            root.AddComponent<Image>().color = background;
            return root;
        }

        public static TextMeshProUGUI CreateLabel(Transform parent, string text, Vector2 position, Vector2 size,
            TextAlignmentOptions alignment)
        {
            var label = Child(parent, "Label", position, size).AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = 32f;
            label.alignment = alignment;
            label.color = Color.white;
            label.raycastTarget = false;
            return label;
        }

        public static TextMeshProUGUI CreateButton(Transform parent, string text, Vector2 position, Vector2 size,
            UnityAction onClick)
        {
            var root = Child(parent, "Button", position, size);
            var image = root.AddComponent<Image>();
            image.color = new Color(0.45f, 0.28f, 0.14f);

            var button = root.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);
            return CreateLabel(root.transform, text, Vector2.zero, size, TextAlignmentOptions.Center);
        }

        static GameObject Child(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var child = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)child.transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return child;
        }
    }
}
