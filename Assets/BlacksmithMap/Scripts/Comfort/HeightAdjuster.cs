using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR;

namespace BlacksmithMap.Comfort
{
    // Raises or lowers the view. Runs late because XROrigin resets the offset when tracking starts.
    public class HeightAdjuster : MonoBehaviour
    {
        XROrigin rig;
        public float Offset { get; set; }

        void Awake() => rig = GetComponent<XROrigin>();

        void LateUpdate()
        {
            var floor = rig.CameraFloorOffsetObject;
            if (!floor) return;

            bool floorMode = (rig.CurrentTrackingOriginMode & TrackingOriginModeFlags.Floor) != 0;
            float baseHeight = floorMode ? 0f : rig.CameraYOffset;

            var position = floor.transform.localPosition;
            position.y = baseHeight + Offset;
            floor.transform.localPosition = position;
        }
    }
}
