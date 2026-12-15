using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlacksmithMap.Menu
{
    // The look of the main menu. It is a prefab (Prefabs/UI/MainMenu): restyle or move things in the editor.
    // Two screens share the panel: the home buttons, and the three save slots.
    public class MainMenuView : MonoBehaviour
    {
        [Header("Home")]
        public GameObject homePanel;
        public Button newGameButton, loadButton, settingsButton;

        [Header("Slots")]
        public GameObject slotsPanel;
        public TMP_Text heading;
        public Button[] slotButtons = new Button[0];
        public TMP_Text[] slotLabels = new TMP_Text[0];
        public Button backButton;

        [Header("Credits")]
        public Button creditsButton, creditsBackButton;
        public GameObject creditsPanel;
        public TMP_Text creditsText;
        [Tooltip("The text shown on the credits screen.")]
        public TextAsset credits;

        [Header("Placement (metres)")]
        public float distance = 1.2f;   // in front of the head
        public float drop = 0.15f;      // below the head
    }
}
