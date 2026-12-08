using System.Collections.Generic;
using BlacksmithMap.Comfort;
using BlacksmithMap.Crafting;
using BlacksmithMap.Menu;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace BlacksmithMap.Player
{
    // The template draws a ray from each hand. It is only needed to click in the menu.
    public class PointerRays : MonoBehaviour
    {
        readonly List<GameObject> lines = new List<GameObject>();
        ComfortController menu;

        public void Setup(XROrigin rig)
        {
            foreach (var child in rig.GetComponentsInChildren<Transform>(true))
                if (child.name == "LineVisual")
                    lines.Add(child.gameObject);

            menu = FindAnyObjectByType<ComfortController>();
        }

        void LateUpdate()
        {
            bool show = MainMenu.IsOpen || PatternPanel.AnyOpen || (menu && menu.MenuOpen);
            foreach (var line in lines)
                if (line.activeSelf != show)
                    line.SetActive(show);
        }
    }
}
