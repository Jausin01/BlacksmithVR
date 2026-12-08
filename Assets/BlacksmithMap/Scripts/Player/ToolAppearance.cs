using UnityEngine;

namespace BlacksmithMap.Player
{
    // Shows and hides the model of a tool. It grows quickly out of the grip when taken.
    public class ToolAppearance
    {
        const float GrowTime = 0.12f;
        const float StartSize = 0.6f;

        readonly Transform root;
        Renderer[] renderers;
        readonly Vector3 fullScale;
        float grown = 1f;
        bool visible = true;

        public ToolAppearance(Transform tool)
        {
            root = tool;
            renderers = tool.GetComponentsInChildren<Renderer>(true);
            fullScale = tool.localScale;
        }

        public void Hide() => SetVisible(false);

        // Call after the model was replaced: picks up the new renderers and keeps the shown state.
        public void Refresh()
        {
            renderers = root.GetComponentsInChildren<Renderer>(true);
            SetVisible(visible);
        }

        public void Appear()
        {
            grown = 0f;
            Apply();
            SetVisible(true);
        }

        public void Tick(float deltaTime)
        {
            if (grown >= 1f) return;

            grown = Mathf.Min(grown + deltaTime / GrowTime, 1f);
            Apply();
        }

        void Apply() => root.localScale = fullScale * Mathf.Lerp(StartSize, 1f, grown);

        void SetVisible(bool show)
        {
            visible = show;
            foreach (var renderer in renderers)
                if (renderer) renderer.enabled = show;
        }
    }
}
