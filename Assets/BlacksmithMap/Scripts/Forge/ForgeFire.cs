using System;
using UnityEngine;

namespace BlacksmithMap.Forge
{
    // Temperature of the coals. Air from the bellows raises it; without air it cools down.
    public class ForgeFire : MonoBehaviour
    {
        const float ColdCelsius = 600f, HotCelsius = 1300f;
        const float IdleHeat = 0.2f;
        const float HeatPerStroke = 0.14f;   // one full squeeze of the bellows
        const float CoolPerSecond = 0.025f;

        public Bounds bed;   // the area of the coals, in world space

        public float Heat { get; private set; } = IdleHeat;      // 0 to 1
        public float Temperature => Mathf.Lerp(ColdCelsius, HotCelsius, Heat);

        public event Action<float> Blown;    // amount of air, 1 = a full squeeze

        public void Blow(float air)
        {
            Heat = Mathf.Clamp01(Heat + air * HeatPerStroke);
            Blown?.Invoke(air);
        }

        // True when a point is in or just above the coals.
        public bool Covers(Vector3 point) =>
            Mathf.Abs(point.x - bed.center.x) < bed.extents.x &&
            Mathf.Abs(point.z - bed.center.z) < bed.extents.z &&
            point.y > bed.min.y - 0.1f && point.y < bed.max.y + 0.15f;

        void Update() => Heat = Mathf.MoveTowards(Heat, IdleHeat, CoolPerSecond * Time.deltaTime);
    }
}
