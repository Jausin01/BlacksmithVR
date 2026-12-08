using BlacksmithMap.Crafting;
using BlacksmithMap.Forge;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace BlacksmithMap.Editor
{
    // Builds the pattern panel prefab and puts a PatternPanel on the anvil and on the carving stump.
    // It can be run again to rebuild the look; the panels already in the scene keep their settings.
    public static class PatternPanelSetup
    {
        const string PrefabPath = "Assets/BlacksmithMap/Prefabs/UI/PatternPanel.prefab";
        static readonly Color Brown = new Color(0.45f, 0.28f, 0.14f);

        [MenuItem("Blacksmith/Add Pattern Selectors")]
        static void Run()
        {
            BuildPrefab();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<PatternPanelView>();

            var anvil = Object.FindAnyObjectByType<AnvilForging>();
            var stump = Object.FindAnyObjectByType<GripCarving>();
            if (!anvil) Debug.LogError("PatternPanel: no AnvilForging in the scene.");
            else Attach(anvil.gameObject, prefab, "Forge pattern");
            if (!stump) Debug.LogError("PatternPanel: no GripCarving in the scene.");
            else Attach(stump.gameObject, prefab, "Grip");

            var scene = (anvil ? anvil.gameObject : stump ? stump.gameObject : null)?.scene;
            if (scene.HasValue) EditorSceneManager.MarkSceneDirty(scene.Value);
            Debug.Log("PatternPanel: ready. Save the scene, then press Play.");
        }

        static void Attach(GameObject place, PatternPanelView prefab, string heading)
        {
            var panel = place.GetComponent<PatternPanel>();
            if (!panel) panel = place.AddComponent<PatternPanel>();
            var so = new SerializedObject(panel);
            so.FindProperty("viewPrefab").objectReferenceValue = prefab;
            so.FindProperty("heading").stringValue = heading;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildPrefab()
        {
            var root = new GameObject("PatternPanel", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster), typeof(TrackedDeviceGraphicRaycaster));
            root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)root.transform;
            rect.sizeDelta = new Vector2(760f, 640f);
            rect.localScale = Vector3.one * 0.0007f;

            var back = Child(root.transform, "Background");
            back.gameObject.AddComponent<Image>().color = new Color(0.1f, 0.07f, 0.05f, 0.92f);
            back.anchorMin = Vector2.zero;
            back.anchorMax = Vector2.one;
            back.offsetMin = back.offsetMax = Vector2.zero;

            var view = root.AddComponent<PatternPanelView>();
            view.heading = Label(root.transform, "Heading", "", 36, new Vector2(0f, 270f), new Vector2(700f, 56f));

            view.tabs = new Button[3];
            view.tabLabels = new TMP_Text[3];
            for (int i = 0; i < 3; i++)
                view.tabs[i] = MakeButton(root.transform, $"Tab{i + 1}", new Vector2(-210f + i * 210f, 205f),
                    new Vector2(200f, 56f), 26, out view.tabLabels[i]);

            view.items = new Button[8];
            view.itemLabels = new TMP_Text[8];
            for (int i = 0; i < 8; i++)
                view.items[i] = MakeButton(root.transform, $"Item{i + 1}",
                    new Vector2(i % 2 == 0 ? -180f : 180f, 120f - (i / 2) * 85f), new Vector2(340f, 70f), 28, out view.itemLabels[i]);

            view.previousButton = MakeButton(root.transform, "Previous", new Vector2(-250f, -245f), new Vector2(150f, 56f), 26, out var left);
            view.nextButton = MakeButton(root.transform, "Next", new Vector2(250f, -245f), new Vector2(150f, 56f), 26, out var right);
            left.text = "<";
            right.text = ">";
            view.pageLabel = Label(root.transform, "Page", "", 26, new Vector2(0f, -245f), new Vector2(200f, 56f));

            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(PrefabPath));
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
        }

        static RectTransform Child(Transform parent, string name)
        {
            var child = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            child.SetParent(parent, false);
            return child;
        }

        static TMP_Text Label(Transform parent, string name, string text, float size, Vector2 position, Vector2 area)
        {
            var rect = Child(parent, name);
            rect.sizeDelta = area;
            rect.anchoredPosition = position;
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.raycastTarget = false;
            return label;
        }

        static Button MakeButton(Transform parent, string name, Vector2 position, Vector2 area, float size, out TMP_Text label)
        {
            var rect = Child(parent, name);
            rect.sizeDelta = area;
            rect.anchoredPosition = position;
            var image = rect.gameObject.AddComponent<Image>();
            image.color = Color.white;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Brown;
            colors.selectedColor = Brown;
            colors.highlightedColor = Brown * 1.35f;
            colors.pressedColor = Brown * 0.8f;
            button.colors = colors;

            label = Label(rect, "Text", "", size, Vector2.zero, area);
            var text = (RectTransform)label.transform;
            text.anchorMin = Vector2.zero;
            text.anchorMax = Vector2.one;
            text.offsetMin = text.offsetMax = Vector2.zero;
            return button;
        }
    }
}
