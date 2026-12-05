using UnityEngine;

namespace BlacksmithMap.Player
{
    // Remembers the last few poses of a hand to know how fast it was moving when it let go.
    // Poses are local to the tracking space, so walking or turning does not count as a throw.
    public class HandMotion
    {
        const int Samples = 6;

        readonly Vector3[] positions = new Vector3[Samples];
        readonly Quaternion[] rotations = new Quaternion[Samples];
        readonly float[] times = new float[Samples];
        int newest, count;

        public void Record(Transform hand)
        {
            newest = (newest + 1) % Samples;
            positions[newest] = hand.localPosition;
            rotations[newest] = hand.localRotation;
            times[newest] = Time.time;
            count = Mathf.Min(count + 1, Samples);
        }

        // velocity in metres per second, spin in degrees per second, in world space.
        public void Read(Transform space, out Vector3 velocity, out Vector3 spin)
        {
            velocity = spin = Vector3.zero;
            if (count < 2) return;

            int oldest = (newest - count + 1 + Samples) % Samples;
            float seconds = times[newest] - times[oldest];
            if (seconds <= 0f) return;

            velocity = space.TransformVector(positions[newest] - positions[oldest]) / seconds;

            var turn = rotations[newest] * Quaternion.Inverse(rotations[oldest]);
            turn.ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f) angle -= 360f;
            if (Mathf.Abs(angle) > 0.01f) spin = space.TransformDirection(axis) * (angle / seconds);
        }
    }
}
