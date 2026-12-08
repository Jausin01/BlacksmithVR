using System;
using UnityEngine;

namespace BlacksmithMap.Forge
{
    // Temperature of the coals. Air from the bellows raises it; without air it cools down.
    public class ForgeFire : MonoBehaviour
    {
        [SerializeField] float coldCelsius = 600f, hotCelsius = 1300f;
        [SerializeField] float idleHeat = 0.2f;
        [SerializeField] float heatPerStroke = 0.14f;   // one full squeeze of the bellows
        [SerializeField] float coolPerSecond = 0.025f;

        public Bounds bed;   // the area of the coals, in world space

        public static ForgeFire Main { get; private set; }

        public float Heat { get; private set; }      // 0 to 1
        public float Temperature => Mathf.Lerp(coldCelsius, hotCelsius, Heat);

        public event Action<float> Blown;    // amount of air, 1 = a full squeeze

        void Awake()
        {
            Main = this;
            Heat = idleHeat;
        }

        void OnDestroy()
        {
            if (Main == this) Main = null;
        }

        public void Blow(float air)
        {
            Heat = Mathf.Clamp01(Heat + air * heatPerStroke);
            Blown?.Invoke(air);
        }

        // True when a point is in or just above the coals.
        public bool Covers(Vector3 point) =>
            Mathf.Abs(point.x - bed.center.x) < bed.extents.x &&
            Mathf.Abs(point.z - bed.center.z) < bed.extents.z &&
            point.y > bed.min.y - 0.1f && point.y < bed.max.y + 0.15f;

        void Update() => Heat = Mathf.MoveTowards(Heat, idleHeat, coolPerSecond * Time.deltaTime);
    }
}
