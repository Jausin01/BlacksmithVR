using System;
using UnityEngine;

namespace BlacksmithMap.Forge
{
    // Temperature of a piece of metal. It rises while inside the coals, falls outside,
    // and the colour of the metal shows it.
    public class MetalHeat : MonoBehaviour
    {
        const float RoomCelsius = 20f;
        [SerializeField] float heatTime = 6f, coolTime = 35f;   // seconds to cover about two thirds of the way
        [SerializeField] float quenchTime = 1f;                 // the same, in water

        // Glow of hot steel. Alpha is how much it covers the normal colour.
        static readonly float[] Temperatures = { 500f, 650f, 800f, 950f, 1100f, 1300f };
        static readonly Color[] Glows =
        {
            new Color(0.3f, 0.02f, 0f, 0f), new Color(0.5f, 0.04f, 0.01f, 0.7f),
            new Color(0.9f, 0.12f, 0.02f, 0.9f), new Color(1f, 0.38f, 0.03f, 1f),
            new Color(1f, 0.7f, 0.1f, 1f), new Color(1f, 0.95f, 0.7f, 1f)
        };
        static readonly int Glow = Shader.PropertyToID("_Glow");

        [Tooltip("Leave empty to use the forge of the scene.")]
        public ForgeFire fire;
        public Material hotMaterial;

        public float Celsius { get; private set; } = RoomCelsius;

        Renderer[] renderers;
        Material[][] coldMaterials, hotMaterials;
        Material hot;
        bool glowing;

        void Awake() => renderers = GetComponentsInChildren<Renderer>();

        void OnDestroy()
        {
            if (hot) Destroy(hot);
        }

        void Update()
        {
            var coals = fire ? fire : ForgeFire.Main;
            bool inFire = coals && renderers.Length > 0 && coals.Covers(renderers[0].bounds.center);
            float target = inFire ? coals.Temperature : RoomCelsius;
            float time = target > Celsius ? heatTime : coolTime;
            Celsius += (target - Celsius) * (1f - Mathf.Exp(-Time.deltaTime / time));
            Show();
        }

        public event Action<float> Chilled;   // temperature as it touched the water

        // For metal that comes out of the smelter already hot.
        public void SetTemperature(float celsius) => Celsius = celsius;

        // Called every frame while the metal is in water.
        public void Chill(float deltaTime)
        {
            Chilled?.Invoke(Celsius);
            Celsius = RoomCelsius + (Celsius - RoomCelsius) * Mathf.Exp(-deltaTime / quenchTime);
        }

        void Show()
        {
            bool should = hotMaterial && renderers.Length > 0 && Celsius > Temperatures[0];
            if (should != glowing) Swap(should);
            if (glowing) hot.SetColor(Glow, ColourAt(Celsius));
        }

        // The original material is only replaced while the metal glows.
        void Swap(bool toHot)
        {
            if (!hot) CreateHotMaterials();
            glowing = toHot;
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].sharedMaterials = toHot ? hotMaterials[i] : coldMaterials[i];
        }

        // One copy for this piece, keeping the texture and tint of the original.
        void CreateHotMaterials()
        {
            coldMaterials = new Material[renderers.Length][];
            hotMaterials = new Material[renderers.Length][];
            hot = new Material(hotMaterial);

            var original = renderers[0].sharedMaterial;
            if (original.HasProperty("_BaseMap"))
            {
                hot.SetTexture("_BaseMap", original.GetTexture("_BaseMap"));
                hot.SetTextureScale("_BaseMap", original.GetTextureScale("_BaseMap"));
                hot.SetTextureOffset("_BaseMap", original.GetTextureOffset("_BaseMap"));
            }
            if (original.HasProperty("_BaseColor"))
                hot.SetColor("_BaseColor", original.GetColor("_BaseColor"));

            for (int i = 0; i < renderers.Length; i++)
            {
                coldMaterials[i] = renderers[i].sharedMaterials;
                hotMaterials[i] = new Material[coldMaterials[i].Length];
                for (int k = 0; k < hotMaterials[i].Length; k++) hotMaterials[i][k] = hot;
            }
        }

        static Color ColourAt(float celsius)
        {
            int high = 1;
            while (high < Temperatures.Length - 1 && celsius > Temperatures[high]) high++;
            float t = Mathf.InverseLerp(Temperatures[high - 1], Temperatures[high], celsius);
            return Color.Lerp(Glows[high - 1], Glows[high], t);
        }
    }
}
