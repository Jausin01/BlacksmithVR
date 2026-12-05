using UnityEngine;

namespace BlacksmithMap.Player
{
    // Light of the flashlight: on when taken, trigger switches it, off when let go.
    [RequireComponent(typeof(BeltTool))]
    public class Flashlight : MonoBehaviour
    {
        public Light beam;

        BeltTool tool;

        void Awake()
        {
            tool = GetComponent<BeltTool>();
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

        void TurnOn() => beam.enabled = true;
        void TurnOff() => beam.enabled = false;
        void Toggle() => beam.enabled = !beam.enabled;
    }
}
