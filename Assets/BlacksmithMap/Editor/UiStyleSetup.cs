using BlacksmithMap.Style;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace BlacksmithMap.Editor
{
    // Gives the options panel and the pattern panel (forge and log carving) the look of the main menu, in
    // three small variants. Each menu item fills Resources/UiStyle and restyles the two panel prefabs. Run it again
    // to try another one.
    public static class UiStyleSetup
    {
        const string StylePath = "Assets/BlacksmithMap/Resources/UiStyle.asset";
        const string FontPath = "Assets/BlacksmithMap/Fonts/IMFellEnglish SDF.asset";
        static readonly string[] Prefabs =
        {
            "Assets/BlacksmithMap/Prefabs/UI/ComfortMenu.prefab",
            "Assets/BlacksmithMap/Prefabs/UI/PatternPanel.prefab"
        };

        [MenuItem("Blacksmith/UI Style/1 Main Menu Look")] static void Minimal() => Apply(Minimal);
        [MenuItem("Blacksmith/UI Style/2 Main Menu Look + Backdrop")] static void Backdrop() => Apply(Backdrop);
        [MenuItem("Blacksmith/UI Style/3 Main Menu Look + Ember Edge")] static void Ember() => Apply(Ember);

        static Color Hex(string hex, float alpha = 1f)
        {
            ColorUtility.TryParseHtmlString(hex, out var color);
            color.a = alpha;
            return color;
        }

        // Exactly the main menu: no panel, near black buttons with a thin cream edge, cream text.
        static void Minimal(UiStyle s)
        {
            s.panel = Hex("#110e0a", 0f);       s.edge = Hex("#f4efe0", 0.40f);
            s.button = Hex("#110e0a", 0.78f);   s.hover = Hex("#4c3823", 0.92f);  s.pressed = Hex("#68492a", 0.95f);
            s.disabled = Hex("#110e0a", 0.40f); s.chosen = Hex("#6b4a26", 0.95f); s.tabOff = Hex("#110e0a", 0.40f);
            s.text = Hex("#f4efe0");            s.floatingText = Hex("#f4efe0");  s.floatingOutline = Hex("#0d0a07");
        }

        // The same, with a faint plate behind the panel so it reads over a bright background.
        static void Backdrop(UiStyle s)
        {
            Minimal(s);
            s.panel = Hex("#110e0a", 0.52f);
        }

        // The same, with a warm edge and hover that go with the forge fire.
        static void Ember(UiStyle s)
        {
            Minimal(s);
            s.edge = Hex("#e0742a", 0.60f);
            s.button = Hex("#141110", 0.82f);   s.hover = Hex("#8a3a12", 0.95f);  s.pressed = Hex("#c85a1c", 1f);
            s.chosen = Hex("#c85a1c", 0.95f);   s.tabOff = Hex("#141110", 0.40f);
            s.text = Hex("#f1e6d2");            s.floatingText = Hex("#ffd9a0");  s.floatingOutline = Hex("#1a0c05");
        }

        static void Apply(System.Action<UiStyle> fill)
        {
            var style = AssetDatabase.LoadAssetAtPath<UiStyle>(StylePath);
            if (!style)
            {
                if (!AssetDatabase.IsValidFolder("Assets/BlacksmithMap/Resources"))
                    AssetDatabase.CreateFolder("Assets/BlacksmithMap", "Resources");
                style = ScriptableObject.CreateInstance<UiStyle>();
                AssetDatabase.CreateAsset(style, StylePath);
            }
            fill(style);
            style.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            EditorUtility.SetDirty(style);

            foreach (var path in Prefabs) Restyle(path, style);
            AssetDatabase.SaveAssets();
            Debug.Log("UI style applied to the options panel and the pattern panel. Floating texts use it when the game runs.");
        }

        static void Restyle(string path, UiStyle style)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                foreach (var image in root.GetComponentsInChildren<Image>(true))
                {
                    if (image.TryGetComponent<Button>(out var button)) StyleButton(image, button, style);
                    else if (image.transform == root.transform || image.name == "Background") StylePanel(image, style);
                }
                foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    label.color = style.text;
                    label.fontStyle |= FontStyles.Bold;
                    if (style.font) label.font = style.font;
                    if (label.name == "Title" || label.name == "Heading") Shadow(label.gameObject);
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static void StylePanel(Image image, UiStyle style)
        {
            image.color = style.panel;
            if (image.TryGetComponent<Outline>(out var old)) Object.DestroyImmediate(old);   // the panel has no edge
        }

        // The soft drop shadow of the headings, as on the main menu title.
        static void Shadow(GameObject label)
        {
            var outline = label.GetComponent<Outline>() ?? label.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.6f);
            outline.effectDistance = new Vector2(4f, -4f);
        }

        static void StyleButton(Image image, Button button, UiStyle style)
        {
            image.color = Color.white;   // the colour comes from the button states, as in the main menu
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = style.button;
            colors.highlightedColor = style.hover;
            colors.selectedColor = style.hover;
            colors.pressedColor = style.pressed;
            colors.disabledColor = style.disabled;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.1f;
            button.colors = colors;

            var edge = image.GetComponent<Outline>() ?? image.gameObject.AddComponent<Outline>();
            edge.effectColor = style.edge;
            edge.effectDistance = new Vector2(2f, -2f);
        }
    }
}
