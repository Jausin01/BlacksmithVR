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
        // The colour property of the lit shaders: the URP ones, and the one glTFast gives the imported map.
        static readonly int[] ColourProperties =
        {
            Shader.PropertyToID("_BaseColor"), Shader.PropertyToID("baseColorFactor")
        };
        static readonly string[] LitShaders =
        {
            "Universal Render Pipeline/Lit",
            "Universal Render Pipeline/Simple Lit",
            "Universal Render Pipeline/Baked Lit"
        };

        // Highlights do not get darker with the colour, so a strong lantern would wash everything out to grey.
        // At night the surfaces are made rough, which spreads the highlight out until it is hardly seen.
        static readonly int Smoothness = Shader.PropertyToID("_Smoothness");        // URP: 0 is rough
        static readonly int Roughness = Shader.PropertyToID("roughnessFactor");     // glTFast: 1 is rough

        struct Original
        {
            public int property;
            public Color colour;
            public float smoothness, roughness;   // NaN where the material has no such property
        }

        // 1 is full daylight, near 0 the darkest night.
        public static float Light { get; private set; } = 1f;
        // What a light multiplies its intensity by to look as bright as in daylight on the dimmed surfaces.
        public static float Compensation => 1f / Mathf.Max(0.02f, Light);

        readonly Dictionary<Material, Original> originals = new Dictionary<Material, Original>();
        float applied = -1f;
        static NightDimmer instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Light = 1f; instance = null; }

        // The colour a material has by day. Something that paints with a property block, which this class cannot
        // reach, starts from this and multiplies it by Light itself.
        public static Color DayColour(Material material)
        {
            if (instance && instance.originals.TryGetValue(material, out var original)) return original.colour;
            return material.GetColor(ColourProperties[0]);
        }

        void Awake()
        {
            instance = this;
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
                if (material.hideFlags != HideFlags.None || !IsLit(material.shader.name)) continue;

                foreach (int property in ColourProperties)
                {
                    if (!material.HasProperty(property)) continue;
                    originals[material] = new Original
                    {
                        property = property,
                        colour = material.GetColor(property),
                        smoothness = material.HasProperty(Smoothness) ? material.GetFloat(Smoothness) : float.NaN,
                        roughness = material.HasProperty(Roughness) ? material.GetFloat(Roughness) : float.NaN
                    };
                    break;
                }
            }
            if (Application.isEditor) ReportSkipped();
        }

        static bool IsLit(string shader) =>
            System.Array.IndexOf(LitShaders, shader) >= 0 ||
            (shader.StartsWith("Shader Graphs/glTF") && !shader.ToLower().Contains("unlit"));

        // Tells which shaders on screen were left alone, to find a surface that stays bright at night.
        void ReportSkipped()
        {
            var left = new SortedSet<string>();
            foreach (var renderer in FindObjectsByType<Renderer>(FindObjectsInactive.Include))
                foreach (var material in renderer.sharedMaterials)
                    if (material && !originals.ContainsKey(material)) left.Add(material.shader.name);

            Debug.Log($"NightDimmer: {originals.Count} materials darkened at night. Shaders left alone: " +
                      (left.Count > 0 ? string.Join(", ", left) : "none"));
        }

        void Apply(bool force)
        {
            if (!force && Mathf.Abs(Light - applied) < 0.004f) return;

            applied = Light;
            foreach (var pair in originals)
            {
                if (!pair.Key) continue;
                var colour = pair.Value.colour * Light;
                colour.a = pair.Value.colour.a;
                pair.Key.SetColor(pair.Value.property, colour);

                if (!float.IsNaN(pair.Value.smoothness)) pair.Key.SetFloat(Smoothness, pair.Value.smoothness * Light);
                if (!float.IsNaN(pair.Value.roughness)) pair.Key.SetFloat(Roughness, 1f - (1f - pair.Value.roughness) * Light);
            }
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
            Restore();
        }
        void OnApplicationQuit() => Restore();

        // The materials are the project's own assets: leave them as they were found.
        void Restore()
        {
            foreach (var pair in originals)
            {
                if (!pair.Key) continue;
                pair.Key.SetColor(pair.Value.property, pair.Value.colour);
                if (!float.IsNaN(pair.Value.smoothness)) pair.Key.SetFloat(Smoothness, pair.Value.smoothness);
                if (!float.IsNaN(pair.Value.roughness)) pair.Key.SetFloat(Roughness, pair.Value.roughness);
            }
            originals.Clear();
            Light = 1f;
        }
    }
}
