using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlacksmithMap.Crafting
{
    // The look of the pattern panel. It is a prefab (Prefabs/UI/PatternPanel): move or restyle things in the editor.
    // Tabs are the groups (blades, guards), the grid holds the patterns of one group, one page at a time.
    public class PatternPanelView : MonoBehaviour
    {
        public TMP_Text heading;
        public Button[] tabs = new Button[0];
        public TMP_Text[] tabLabels = new TMP_Text[0];
        public Button[] items = new Button[0];
        public TMP_Text[] itemLabels = new TMP_Text[0];
        public Button previousButton, nextButton;
        public TMP_Text pageLabel;
    }
}
