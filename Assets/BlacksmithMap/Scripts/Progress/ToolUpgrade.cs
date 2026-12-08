using BlacksmithMap.Impact;
using BlacksmithMap.Player;
using UnityEngine;

namespace BlacksmithMap.Progress
{
    // Goes on a tool of the player. When a better level is bought, the model of the tool
    // is replaced by the one of that level. Level 1 keeps the model the tool came with.
    [RequireComponent(typeof(ToolStriker))]
    public class ToolUpgrade : MonoBehaviour
    {
        ToolStriker striker;
        BeltTool belt;
        Transform model;
        GameObject original, current;
        ToolProgress progress;
        int shown = 1;

        void Awake()
        {
            striker = GetComponent<ToolStriker>();
            belt = GetComponent<BeltTool>();
            model = striker.model ? striker.model : transform.Find("Model");
            if (model && model.childCount > 0) original = model.GetChild(0).gameObject;
        }

        void Start()
        {
            progress = ToolProgress.Main;
            if (!progress || !original) return;

            progress.Changed += Apply;
            Apply();
        }

        void OnDestroy()
        {
            if (progress) progress.Changed -= Apply;
        }

        void Apply()
        {
            int level = progress.Level(striker.kind);
            if (level == shown) return;
            shown = level;

            var tier = progress.At(striker.kind, level);
            // Immediately, so the look of the tool never keeps a renderer of the model that is leaving.
            if (current) DestroyImmediate(current);
            current = null;

            bool upgraded = tier && tier.model;
            original.SetActive(!upgraded);
            if (upgraded)
            {
                // The new model sits exactly where the first one did.
                current = Instantiate(tier.model, model);
                current.transform.SetLocalPositionAndRotation(original.transform.localPosition, original.transform.localRotation);
                current.transform.localScale = original.transform.localScale;
                foreach (var collider in current.GetComponentsInChildren<Collider>()) Destroy(collider);
            }
            if (belt) belt.RefreshLook();
        }
    }
}
