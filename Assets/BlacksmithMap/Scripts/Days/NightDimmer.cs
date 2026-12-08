using System.Collections.Generic;
using UnityEngine;

namespace BlacksmithMap.Days
{
    // The lightmaps and light probes were baked in daylight and cannot change, so on their own the night would
    // stay as bright as the day. This darkens every lit surface from the other side: the base colour of the lit
    // materials is multiplied by the light of the moment. Glowing things (fire, hot metal, menus) do not use
    // those materials and keep shining. The original colours come back when the game stops.
    //
    // A light that must stay useful at night (a lantern) multiplies its intensity by Compensation.
    public class NightDimmer : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly string[] LitShaders =
        {
            "Universal Render Pipeline/Lit",
            "Universal Render Pipeline/Simple Lit",
            "Universal Render Pipeline/Baked Lit"
        };

        // 1 is full daylight, near 0 the darkest night.
        public static float Light { get; private set; } = 1f;
        // What a light multiplies its intensity by to look as bright as in daylight on the dimmed surfaces.
        public static float Compensation => 1f / Mathf.Max(0.02f, Light);

        readonly Dictionary<Material, Color> originals = new Dictionary<Material, Color>();
        float applied = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Light = 1f;

        void Awake()
        {
            Collect();
            Apply(true);
        }

        // Called by the sky every frame; the materials change only when the light did.
        public void SetLight(float value)
        {
            Light = Mathf.Clamp01(value);
            Apply(false);
        }

        // Every lit material in memory: the ones in the scene and those of the prefabs it can spawn.
        void Collect()
        {
            foreach (var material in Resources.FindObjectsOfTypeAll<Material>())
            {
                if (material.hideFlags != HideFlags.None || !material.HasProperty(BaseColor)) continue;
                if (System.Array.IndexOf(LitShaders, material.shader.name) < 0) continue;
                originals[material] = material.GetColor(BaseColor);
            }
        }

        void Apply(bool force)
        {
            if (!force && Mathf.Abs(Light - applied) < 0.004f) return;

            applied = Light;
            foreach (var pair in originals)
            {
                if (!pair.Key) continue;
                var colour = pair.Value * Light;
                colour.a = pair.Value.a;
                pair.Key.SetColor(BaseColor, colour);
            }
        }

        void OnDestroy() => Restore();
        void OnApplicationQuit() => Restore();

        // The materials are the project's own assets: leave them as they were found.
        void Restore()
        {
            foreach (var pair in originals)
                if (pair.Key) pair.Key.SetColor(BaseColor, pair.Value);
            originals.Clear();
            Light = 1f;
        }
    }
}
