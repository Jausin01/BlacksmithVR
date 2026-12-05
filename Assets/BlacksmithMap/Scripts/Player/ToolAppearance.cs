using UnityEngine;

namespace BlacksmithMap.Player
{
    // Shows and hides the model of a tool. It grows quickly out of the grip when taken.
    public class ToolAppearance
    {
        const float GrowTime = 0.12f;
        const float StartSize = 0.6f;

        readonly Transform root;
        readonly Renderer[] renderers;
        readonly Vector3 fullScale;
        float grown = 1f;

        public ToolAppearance(Transform tool)
        {
            root = tool;
            renderers = tool.GetComponentsInChildren<Renderer>(true);
            fullScale = tool.localScale;
        }

        public void Hide() => SetVisible(false);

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

        void SetVisible(bool visible)
        {
            foreach (var renderer in renderers)
                renderer.enabled = visible;
        }
    }
}
