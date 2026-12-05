using UnityEngine;

namespace BlacksmithMap.Forge
{
    // The two halves of the tongs, turning around the rivet.
    // An angle of zero is the pose of the model; positive opens, negative closes.
    public class TongsJaws : MonoBehaviour
    {
        const float DegreesPerSecond = 180f;
        const float MaxClose = -8f;

        public Transform upper, lower;   // the halves whose jaw is on +Y and on -Y of the tool
        public float length;             // rivet to the tips, in metres
        public float tipGap;             // space between the tips at angle zero

        float angle;

        // Angle that leaves a given space between the tips.
        public float AngleFor(float gap) =>
            Mathf.Max(MaxClose, Mathf.Asin(Mathf.Clamp((gap - tipGap) * 0.5f / length, -1f, 1f)) * Mathf.Rad2Deg);

        public void MoveTowards(float target)
        {
            angle = Mathf.MoveTowards(angle, target, DegreesPerSecond * Time.deltaTime);
            upper.localRotation = Quaternion.AngleAxis(-angle, Vector3.right);
            lower.localRotation = Quaternion.AngleAxis(angle, Vector3.right);
        }
    }
}
