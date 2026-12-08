using Unity.XR.CoreUtils;
using UnityEngine;

namespace BlacksmithMap.Player
{
    // Puts the player on a spot, looking the way its blue arrow points.
    public static class PlayerTeleport
    {
        public static void To(Transform spot) => To(spot.position, spot.forward);

        // Puts the player on a position (the y is the floor), looking the way forward points.
        public static void To(Vector3 position, Vector3 forward)
        {
            var camera = Camera.main;
            var rig = camera ? camera.GetComponentInParent<XROrigin>() : null;
            if (!rig) return;

            rig.MatchOriginUpCameraForward(Vector3.up, forward);

            Vector3 head = rig.Camera.transform.position;
            Vector3 shift = new Vector3(position.x - head.x, position.y - rig.transform.position.y,
                position.z - head.z);

            // A CharacterController ignores position changes while it is enabled.
            var body = rig.GetComponent<CharacterController>();
            if (body) body.enabled = false;
            rig.transform.position += shift;
            if (body) body.enabled = true;
            Physics.SyncTransforms();
        }
    }
}
