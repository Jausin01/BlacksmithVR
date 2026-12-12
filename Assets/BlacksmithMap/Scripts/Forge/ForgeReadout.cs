using BlacksmithMap.Style;
using TMPro;
using UnityEngine;

namespace BlacksmithMap.Forge
{
    // Floating text over a piece of metal, turned to the player.
    public class ForgeReadout
    {
        const float Height = 0.2f;

        readonly TextMeshPro label;

        public ForgeReadout(Transform parent)
        {
            var root = new GameObject("Readout");
            root.transform.SetParent(parent, false);
            label = root.AddComponent<TextMeshPro>();
            label.rectTransform.sizeDelta = new Vector2(0.8f, 0.3f);
            label.alignment = TextAlignmentOptions.Bottom;
            label.fontSize = 0.32f;
            var style = UiStyle.Current;
            if (style.font) label.font = style.font;
            label.color = style.floatingText;
            label.outlineColor = style.floatingOutline;
            label.outlineWidth = 0.18f;
            Hide();
        }

        public void Hide() => label.gameObject.SetActive(false);

        public void Show(Vector3 above, string text)
        {
            label.gameObject.SetActive(true);
            if (label.text != text) label.text = text;

            var position = above + Vector3.up * Height;
            var camera = Camera.main;
            if (camera)
                label.transform.rotation = Quaternion.LookRotation(position - camera.transform.position);
            label.transform.position = position;
        }
    }
}
