using BlacksmithMap.Collect;
using BlacksmithMap.Days;
using BlacksmithMap.Menu;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace BlacksmithMap.Editor
{
    // Adds the main menu and the saving of loose items to the scene. The menu panel is rebuilt as a prefab
    // every time it runs: flat dark bars on the left, with the title above. The player waits at the object
    // named MenuViewpoint (see Menu Photo) while the menu is open.
    public static class MainMenuSetup
    {
        const string PrefabPath = "Assets/BlacksmithMap/Prefabs/UI/MainMenu.prefab";
        static readonly Color BarColor = new Color(0.07f, 0.055f, 0.04f, 0.78f);
        static readonly Color BarHover = new Color(0.30f, 0.22f, 0.14f, 0.92f);
        static readonly Color Cream = new Color(0.96f, 0.94f, 0.88f);

        [MenuItem("Blacksmith/Add Main Menu And Saving")]
        static void Run()
        {
            BuildPrefab();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<MainMenuView>();

            var menu = Object.FindAnyObjectByType<MainMenu>();
            if (!menu) menu = new GameObject("MainMenu").AddComponent<MainMenu>();
            var viewpoint = GameObject.Find("MenuViewpoint");
            if (!viewpoint) Debug.LogWarning("MainMenu: no MenuViewpoint in the scene, the player will stay where they are.");

            var so = new SerializedObject(menu);
            so.FindProperty("viewPrefab").objectReferenceValue = prefab;
            so.FindProperty("bed").objectReferenceValue = Object.FindAnyObjectByType<Bed>();
            so.FindProperty("viewpoint").objectReferenceValue = viewpoint ? viewpoint.transform : null;
            so.ApplyModifiedPropertiesWithoutUndo();

            var catalog = Object.FindAnyObjectByType<ItemCatalog>();
            if (!catalog) Debug.LogError("Saving: no ItemCatalog in the scene, loose items will not be saved.");
            else if (!Object.FindAnyObjectByType<WorldItemsSave>())
            {
                var saver = new GameObject("WorldItemsSave").AddComponent<WorldItemsSave>();
                var saverSo = new SerializedObject(saver);
                saverSo.FindProperty("catalog").objectReferenceValue = catalog;
                saverSo.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
            Debug.Log("MainMenu: ready. Save the scene, then press Play.");
        }

        static void BuildPrefab()
        {
            var root = new GameObject("MainMenu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster), typeof(TrackedDeviceGraphicRaycaster));
            root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)root.transform;
            rect.sizeDelta = new Vector2(900f, 760f);
            rect.localScale = Vector3.one * 0.001f;

            var view = root.AddComponent<MainMenuView>();

            // The title is shared by both screens, so it sits outside the two panels.
            var title = Label(root.transform, "Title", "Blacksmith", 110, FontStyles.Bold, new Vector2(0f, 290f), new Vector2(820f, 150f));
            title.alignment = TextAlignmentOptions.Left;
            AddShadow(title.gameObject);

            var home = Panel(root.transform, "Home");
            Stretch(home);
            view.homePanel = home.gameObject;
            view.newGameButton = MakeBar(home, "NewGame", "New Game", new Vector2(0f, 80f), out _);
            view.loadButton = MakeBar(home, "Load", "Load Game", new Vector2(0f, -20f), out _);
            view.settingsButton = MakeBar(home, "Settings", "Settings", new Vector2(0f, -120f), out _);

            var slots = Panel(root.transform, "Slots");
            Stretch(slots);
            view.slotsPanel = slots.gameObject;
            view.heading = Label(slots, "Heading", "", 38, FontStyles.Normal, new Vector2(0f, 170f), new Vector2(820f, 70f));
            view.heading.alignment = TextAlignmentOptions.Left;
            view.slotButtons = new Button[3];
            view.slotLabels = new TMP_Text[3];
            for (int i = 0; i < 3; i++)
                view.slotButtons[i] = MakeBar(slots, $"Slot{i + 1}", "", new Vector2(0f, 90f - i * 110f), out view.slotLabels[i], 100f, 30);
            view.backButton = MakeBar(slots, "Back", "Back", new Vector2(0f, -250f), out _);

            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(PrefabPath));
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
        }

        static RectTransform Panel(Transform parent, string name)
        {
            var panel = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            panel.SetParent(parent, false);
            return panel;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        static void AddShadow(GameObject target)
        {
            var shadow = target.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
            shadow.effectDistance = new Vector2(5f, -5f);
        }

        static TMP_Text Label(Transform parent, string name, string text, float size, FontStyles style, Vector2 position, Vector2 area)
        {
            var rect = Panel(parent, name);
            rect.sizeDelta = area;
            rect.anchoredPosition = position;
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.fontStyle = style;
            label.alignment = TextAlignmentOptions.Left;
            label.color = Cream;
            label.raycastTarget = false;
            return label;
        }

        // A flat dark bar with a thin light border. The text starts at the left.
        static Button MakeBar(Transform parent, string name, string text, Vector2 position, out TMP_Text label,
            float height = 84f, float size = 36f)
        {
            var rect = Panel(parent, name);
            rect.sizeDelta = new Vector2(560f, height);
            rect.anchoredPosition = new Vector2(-130f, position.y);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = Color.white;
            var border = rect.gameObject.AddComponent<Outline>();
            border.effectColor = new Color(Cream.r, Cream.g, Cream.b, 0.4f);
            border.effectDistance = new Vector2(2f, -2f);

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = BarColor;
            colors.highlightedColor = BarHover;
            colors.pressedColor = BarHover;
            colors.selectedColor = BarColor;
            colors.disabledColor = new Color(BarColor.r, BarColor.g, BarColor.b, 0.4f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            label = Label(rect, "Text", text, size, FontStyles.Normal, Vector2.zero, rect.sizeDelta);
            Stretch((RectTransform)label.transform);
            ((RectTransform)label.transform).offsetMin = new Vector2(28f, 0f);
            return button;
        }
    }
}
