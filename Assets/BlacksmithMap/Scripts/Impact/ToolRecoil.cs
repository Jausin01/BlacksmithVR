using UnityEngine;

namespace BlacksmithMap.Impact
{
    // For a moment after a blow the model rests on the surface instead of sinking into it.
    // Only the model turns, around the grip, so the hand keeps holding it.
    public class ToolRecoil
    {
        const float HoldTime = 0.15f;
        const float MaxDepth = 0.2f;
        const float MaxAngle = 35f;

        readonly Transform tool, model;
        readonly Vector3 basePosition;
        readonly Quaternion baseRotation;
        Vector3 face, surface, normal;
        float time = HoldTime;

        public ToolRecoil(Transform tool, Transform model)
        {
            this.tool = tool;
            this.model = model;
            basePosition = model.localPosition;
            baseRotation = model.localRotation;
        }

        public void Hit(Vector3 localFace, Vector3 surfacePoint, Vector3 surfaceNormal)
        {
            face = localFace;
            surface = surfacePoint;
            normal = surfaceNormal;
            time = 0f;
        }

        public void Release()
        {
            time = HoldTime;
            Pose(Quaternion.identity);
        }

        public void Tick(float deltaTime)
        {
            if (time >= HoldTime) return;

            time += deltaTime;
            Vector3 now = tool.TransformPoint(face);
            float depth = Vector3.Dot(surface - now, normal);

            if (time >= HoldTime || depth > MaxDepth) Release();
            else if (depth <= 0f) Pose(Quaternion.identity);
            else
            {
                var turn = Quaternion.FromToRotation(now - tool.position, now + normal * depth - tool.position);
                Pose(Quaternion.RotateTowards(Quaternion.identity, turn, MaxAngle));
            }
        }

        // turn is in world space, around the grip.
        void Pose(Quaternion turn)
        {
            Quaternion local = Quaternion.Inverse(tool.rotation) * turn * tool.rotation;
            model.localRotation = local * baseRotation;
            model.localPosition = local * basePosition;
        }
    }
}
