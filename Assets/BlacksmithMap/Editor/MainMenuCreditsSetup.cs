using BlacksmithMap.Menu;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace BlacksmithMap.Editor
{
    // Adds the Credits button and the credits screen to the main menu prefab. The button is a copy of Settings,
    // placed under it, and the screen is made of copies of the heading and the Back button, so they keep the
    // look the UI style gave them.
    public static class MainMenuCreditsSetup
    {
        const string PrefabPath = "Assets/BlacksmithMap/Prefabs/UI/MainMenu.prefab";
        const string CreditsPath = "Assets/BlacksmithMap/Audio/MusicCredits.txt";
        const float ButtonStep = 100f;   // the distance between two buttons of the home screen

        [MenuItem("Blacksmith/Add Credits To Main Menu")]
        static void Run()
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                if (Add(root.GetComponent<MainMenuView>())) PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static bool Add(MainMenuView view)
        {
            if (view.creditsButton)
            {
                Debug.Log("Credits: the main menu already has them.");
                return false;
            }

            var text = AssetDatabase.LoadAssetAtPath<TextAsset>(CreditsPath);
            if (!text) { Debug.LogError($"Credits: {CreditsPath} not found."); return false; }

            // The button, under Settings.
            var settings = (RectTransform)view.settingsButton.transform;
            var button = Object.Instantiate(view.settingsButton.gameObject, settings.parent, false);
            button.name = "Credits";
            ((RectTransform)button.transform).anchoredPosition = settings.anchoredPosition - new Vector2(0f, ButtonStep);
            SetLabel(button, "Credits");

            // The screen: a heading, the text and a Back button, beside Home and Slots.
            var panel = new GameObject("Credits", typeof(RectTransform));
            var panelRect = (RectTransform)panel.transform;
            panelRect.SetParent(view.homePanel.transform.parent, false);
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = panelRect.offsetMax = Vector2.zero;

            var heading = Object.Instantiate(view.heading.gameObject, panelRect, false);
            heading.name = "Heading";
            heading.GetComponent<TMP_Text>().text = "Credits";

            var body = Object.Instantiate(view.heading.gameObject, panelRect, false).GetComponent<TMP_Text>();
            body.name = "Body";
            body.rectTransform.anchoredPosition = new Vector2(0f, -35f);
            body.rectTransform.sizeDelta = new Vector2(820f, 330f);
            body.fontStyle = FontStyles.Normal;
            body.alignment = TextAlignmentOptions.Center;
            body.enableAutoSizing = true;
            body.fontSizeMin = 16f;
            body.fontSizeMax = 28f;
            body.textWrappingMode = TextWrappingModes.Normal;
            body.text = "";

            var back = Object.Instantiate(view.backButton.gameObject, panelRect, false);
            back.name = "Back";

            panel.SetActive(false);

            view.creditsButton = button.GetComponent<Button>();
            view.creditsPanel = panel;
            view.creditsText = body;
            view.creditsBackButton = back.GetComponent<Button>();
            view.credits = text;
            Debug.Log("Credits: button and screen added to the main menu.");
            return true;
        }

        static void SetLabel(GameObject button, string text)
        {
            foreach (var label in button.GetComponentsInChildren<TMP_Text>(true)) label.text = text;
        }
    }
}
