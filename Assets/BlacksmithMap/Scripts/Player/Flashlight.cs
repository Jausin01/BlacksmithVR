using BlacksmithMap.Days;
using UnityEngine;

namespace BlacksmithMap.Player
{
    // Light of the flashlight: on when taken, trigger switches it, off when let go.
    // A real light, wide and soft, that adjusts like an eye: what it points at is lit the same near or far,
    // so close surfaces are not burnt white and the texture stays.
    [RequireComponent(typeof(BeltTool))]
    public class Flashlight : MonoBehaviour
    {
        public Light beam;

        [Header("Cone")]
        [SerializeField, Range(30f, 130f)] float coneAngle = 85f;
        [SerializeField, Range(0f, 130f)] float softStart = 35f;   // inside this angle the light is full
        [SerializeField, Min(1f)] float range = 22f;

        [Header("Brightness")]
        [Tooltip("How bright the middle of the beam makes a surface: 1 is as bright as its colour by day.")]
        [SerializeField, Range(0.1f, 1.5f)] float brightness = 0.6f;
        [Tooltip("Closest and farthest a surface is taken to be when setting the brightness.")]
        [SerializeField] Vector2 distances = new Vector2(0.7f, 12f);
        [SerializeField, Min(1f)] float maxIntensity = 600f;
        [SerializeField, Min(0.1f)] float adapt = 8f;              // how fast the brightness follows
        [Tooltip("How far in front of the hand the light starts, so the hand is not lit from a hand's width away.")]
        [SerializeField, Range(0f, 0.4f)] float forwardOffset = 0.15f;

        BeltTool tool;
        float distance = 4f;   // smoothed distance to what the beam points at

        void Awake()
        {
            tool = GetComponent<BeltTool>();
            beam.type = LightType.Spot;
            beam.shadows = LightShadows.None;
            beam.spotAngle = coneAngle;
            beam.innerSpotAngle = Mathf.Min(softStart, coneAngle);
            beam.range = range;
            beam.transform.position += beam.transform.forward * forwardOffset;

            tool.Taken += TurnOn;
            tool.Released += TurnOff;
            tool.Used += Toggle;
            TurnOff();
        }

        void OnDestroy()
        {
            tool.Taken -= TurnOn;
            tool.Released -= TurnOff;
            tool.Used -= Toggle;
        }

        // Light falls with the square of the distance, so the intensity follows it. Everything is darker
        // at night, so it is multiplied by the same amount.
        void Update()
        {
            if (!beam.enabled) return;

            var ray = new Ray(beam.transform.position + beam.transform.forward * 0.12f, beam.transform.forward);
            float target = Physics.Raycast(ray, out var hit, distances.y, ~0, QueryTriggerInteraction.Ignore)
                ? hit.distance + 0.12f : distances.y;
            distance = Mathf.Lerp(distance, Mathf.Clamp(target, distances.x, distances.y), 1f - Mathf.Exp(-adapt * Time.deltaTime));

            beam.intensity = Mathf.Min(maxIntensity, brightness * distance * distance * NightDimmer.Compensation);
        }

        void TurnOn() => beam.enabled = true;
        void TurnOff() => beam.enabled = false;
        void Toggle() => beam.enabled = !beam.enabled;
    }
}
