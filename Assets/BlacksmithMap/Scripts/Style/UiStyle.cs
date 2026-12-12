using TMPro;
using UnityEngine;

namespace BlacksmithMap.Style
{
    // The look shared by the panels of the game and the floating texts: colours and the font.
    // The one in use is Resources/UiStyle. The menu Blacksmith > UI Style fills it and restyles the panels.
    // The defaults are the look of the main menu.
    [CreateAssetMenu(menuName = "Blacksmith/UI Style", fileName = "UiStyle")]
    public class UiStyle : ScriptableObject
    {
        [Header("Panels")]
        public Color panel = new Color(0.067f, 0.055f, 0.039f, 0f);   // none, like the main menu
        public Color edge = new Color(0.957f, 0.937f, 0.878f, 0.40f);   // thin line round each button

        [Header("Buttons")]
        public Color button = new Color(0.067f, 0.055f, 0.039f, 0.78f);
        public Color hover = new Color(0.30f, 0.22f, 0.14f, 0.92f);
        public Color pressed = new Color(0.40f, 0.29f, 0.17f, 0.95f);
        public Color disabled = new Color(0.067f, 0.055f, 0.039f, 0.40f);
        public Color chosen = new Color(0.55f, 0.38f, 0.16f, 0.95f);   // the pattern that is picked
        public Color tabOff = new Color(0.04f, 0.035f, 0.025f, 0.70f);

        [Header("Text")]
        public Color text = new Color(0.957f, 0.937f, 0.878f, 1f);
        public Color floatingText = new Color(0.957f, 0.937f, 0.878f, 1f);
        public Color floatingOutline = new Color(0.05f, 0.04f, 0.03f, 1f);
        public TMP_FontAsset font;

        static UiStyle current;

        public static UiStyle Current
        {
            get
            {
                if (!current) current = Resources.Load<UiStyle>("UiStyle");
                if (!current) current = CreateInstance<UiStyle>();
                return current;
            }
        }
    }
}
