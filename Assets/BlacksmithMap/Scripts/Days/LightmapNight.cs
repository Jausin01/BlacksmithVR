using UnityEngine;
using UnityEngine.Rendering;

namespace BlacksmithMap.Days
{
    // The baked light was made in daylight. In the deep night it is switched off, and the scenery is lit by the
    // sun, a dark blue ambient light and the night lamps only. Nothing is deleted: the lightmaps and the light
    // probes are kept and given back at dawn. The switch happens when NightDimmer has already made everything
    // dark, so it is hard to notice. Two limits (off below, on above) stop it from flickering at the edge.
    public class LightmapNight : MonoBehaviour
    {
        [Tooltip("Baked light goes off when the daylight is below this (0 to 1).")]
        [SerializeField, Range(0f, 1f)] float offBelow = 0.15f;
        [Tooltip("And comes back when it is above this. Keep it higher than the first one.")]
        [SerializeField, Range(0f, 1f)] float onAbove = 0.25f;
        [Tooltip("The ambient light of the night, while the baked light is off.")]
        [SerializeField] Color nightAmbient = new Color(0.035f, 0.05f, 0.1f);

        LightmapData[] lightmaps;
        LightProbes probes;
        AmbientMode dayMode;
        Color dayAmbient;
        bool off;

        void Update()
        {
            float light = NightDimmer.Light;
            if (!off && light < offBelow) SwitchOff();
            else if (off && light > onAbove) SwitchOn();
        }

        void SwitchOff()
        {
            lightmaps = LightmapSettings.lightmaps;
            probes = LightmapSettings.lightProbes;
            dayMode = RenderSettings.ambientMode;
            dayAmbient = RenderSettings.ambientLight;

            LightmapSettings.lightmaps = new LightmapData[0];
            LightmapSettings.lightProbes = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = nightAmbient;
            off = true;
        }

        void SwitchOn()
        {
            if (lightmaps != null) LightmapSettings.lightmaps = lightmaps;
            if (probes) LightmapSettings.lightProbes = probes;
            RenderSettings.ambientMode = dayMode;
            RenderSettings.ambientLight = dayAmbient;
            off = false;
        }

        // The scene must be left as it was found.
        void OnDestroy()
        {
            if (off) SwitchOn();
        }
    }
}
