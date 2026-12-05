using System.Collections.Generic;
using BlacksmithMap.Comfort;
using UnityEngine;

namespace BlacksmithMap.Player
{
    // Prepares one copy of Hands.glb: shows a single hand, lines it up with the controller
    // grip pose and bends the fingers. Everything is measured from the bones.
    public class HandRig : MonoBehaviour
    {
        const float HoldCurl = 0.65f;     // finger curl used to find the middle of the fist
        const float CurlSpeed = 12f;

        static readonly string[] Fingers = { "Thumb", "Index", "Middle", "Ring", "Pinky" };
        static readonly float[] ThumbAngles = { 20f, 35f, 45f };
        static readonly float[] FingerAngles = { 70f, 85f, 60f };

        struct Joint
        {
            public Transform bone;
            public Quaternion rest;
            public Vector3 axis;          // local axis that closes the finger
            public float angle;
            public int finger;
        }

        readonly List<Joint> joints = new List<Joint>();
        readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
        readonly float[] current = new float[3];   // thumb, index, other fingers
        readonly float[] target = new float[3];

        public void Setup(Hand side)
        {
            string prefix = side == Hand.Left ? "L_" : "R_";
            foreach (var bone in GetComponentsInChildren<Transform>(true))
                bones[bone.name] = bone;

            ShowOnly("Hand_" + prefix[0]);
            Vector3 palm = Orient(side, prefix);
            CollectJoints(prefix, palm);
            CentreOnFist(prefix);
        }

        void ShowOnly(string meshName)
        {
            foreach (var skin in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                skin.enabled = skin.name.StartsWith(meshName);
                skin.updateWhenOffscreen = true;
            }
        }

        // OpenXR grip pose: fingers point to -Y, the thumb side to +Z, the palm faces sideways.
        // Returns the direction the palm faces, in world space.
        Vector3 Orient(Hand side, string prefix)
        {
            var anchor = transform.parent;
            Vector3 Local(string name) => anchor.InverseTransformPoint(bones[prefix + name].position);

            Vector3 fingers = (Local("Middle1") - Local("Wrist")).normalized;
            Vector3 thumbSide = Vector3.ProjectOnPlane(Local("Index1") - Local("Pinky1"), fingers).normalized;

            var turn = Quaternion.LookRotation(Vector3.forward, Vector3.down) *
                       Quaternion.Inverse(Quaternion.LookRotation(thumbSide, fingers));
            transform.localRotation = turn * transform.localRotation;
            transform.localPosition = turn * transform.localPosition;

            Vector3 palm = side == Hand.Left ? Vector3.right : Vector3.left;
            return anchor.TransformDirection(palm);
        }

        // The grip pose is the tube inside the closed fingers: its middle is the origin and it
        // runs along +Z. Closes the fingers, measures that tube and moves the hand onto it.
        void CentreOnFist(string prefix)
        {
            foreach (var joint in joints)
                joint.bone.localRotation = joint.rest * Quaternion.AngleAxis(joint.angle * HoldCurl, joint.axis);

            Vector3 index = RingCentre(prefix + "Index"), middle = RingCentre(prefix + "Middle");
            Vector3 ring = RingCentre(prefix + "Ring"), pinky = RingCentre(prefix + "Pinky");

            foreach (var joint in joints)
                joint.bone.localRotation = joint.rest;

            Vector3 centre = (index + middle + ring + pinky) * 0.25f;
            Vector3 axis = (index + middle - ring - pinky).normalized;
            Quaternion level = Quaternion.FromToRotation(axis, Vector3.forward);

            transform.localPosition = level * (transform.localPosition - centre);
            transform.localRotation = level * transform.localRotation;
        }

        // Centre of the circle through the three joints of a curled finger.
        Vector3 RingCentre(string finger)
        {
            var anchor = transform.parent;
            Vector3 a = anchor.InverseTransformPoint(bones[finger + "1"].position);
            Vector3 b = anchor.InverseTransformPoint(bones[finger + "2"].position);
            Vector3 c = anchor.InverseTransformPoint(bones[finger + "3"].position);

            Vector2 u = b - a, v = c - a;
            float d = 2f * (u.x * v.y - u.y * v.x);
            var offset = new Vector2(v.y * u.sqrMagnitude - u.y * v.sqrMagnitude,
                                     u.x * v.sqrMagnitude - v.x * u.sqrMagnitude) / d;

            return new Vector3(a.x + offset.x, a.y + offset.y, (a.z + b.z + c.z) / 3f);
        }

        void CollectJoints(string prefix, Vector3 palm)
        {
            Vector3 thumbSide = (bones[prefix + "Index1"].position - bones[prefix + "Pinky1"].position).normalized;

            for (int finger = 0; finger < Fingers.Length; finger++)
            {
                bool thumb = finger == 0;
                // The thumb closes across the palm, the other fingers straight into it.
                Vector3 towards = thumb ? (palm - thumbSide).normalized : palm;
                Vector3 direction = Vector3.zero;

                for (int segment = 1; segment <= 3; segment++)
                {
                    if (!bones.TryGetValue(prefix + Fingers[finger] + segment, out var bone)) continue;

                    string next = segment < 3 ? (segment + 1).ToString() : "Tip";
                    // The right hand has no tip bones, so its last segment keeps the previous direction.
                    if (bones.TryGetValue(prefix + Fingers[finger] + next, out var child))
                        direction = (child.position - bone.position).normalized;

                    joints.Add(new Joint
                    {
                        bone = bone,
                        rest = bone.localRotation,
                        axis = bone.InverseTransformDirection(Vector3.Cross(direction, towards).normalized),
                        angle = (thumb ? ThumbAngles : FingerAngles)[segment - 1],
                        finger = Mathf.Min(finger, 2)
                    });
                }
            }
        }

        // Amounts go from 0 (open) to 1 (closed).
        public void SetCurl(float thumb, float index, float others)
        {
            target[0] = thumb;
            target[1] = index;
            target[2] = others;
        }

        void LateUpdate()
        {
            for (int i = 0; i < current.Length; i++)
                current[i] = Mathf.MoveTowards(current[i], target[i], CurlSpeed * Time.deltaTime);

            foreach (var joint in joints)
                joint.bone.localRotation =
                    joint.rest * Quaternion.AngleAxis(joint.angle * current[joint.finger], joint.axis);
        }
    }
}
