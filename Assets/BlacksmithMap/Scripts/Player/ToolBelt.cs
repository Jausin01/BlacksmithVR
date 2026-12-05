using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace BlacksmithMap.Player
{
    // Invisible tool slots around the body. The controller vibrates when a hand reaches one;
    // squeeze the grip to take the tool with either hand. Let go at any moment and it
    // returns to its slot, flying first if it was thrown.
    public class ToolBelt : MonoBehaviour
    {
        const float HipReach = 0.14f;           // how close the hand must be to a tool
        const float ShoulderReach = 0.16f;
        const float LeaveAt = 1.2f;             // times the reach, so the border does not buzz
        const float HipHeight = 0.58f;          // fraction of the eye height
        const float ShoulderDrop = 0.17f;       // from the eyes down to the shoulders
        const float NeckUp = 0.1f, NeckForward = 0.08f;   // eyes relative to the neck
        const float FollowAfterDegrees = 60f;   // the body ignores small head turns
        const float TurnSpeed = 180f;

        class Slot
        {
            public BeltTool tool;
            public float reach;

            // Below 1 the point is close enough to take the tool.
            public float Score(Vector3 point) => tool.DistanceTo(point) / reach;
        }

        readonly List<Slot> slots = new List<Slot>();
        readonly Dictionary<PlayerHand, Slot> touching = new Dictionary<PlayerHand, Slot>();
        Transform shoulders;
        XROrigin rig;
        PlayerHand[] hands;
        SlotHint hint;
        float yaw;
        bool turning;

        public void Setup(XROrigin origin, PlayerHand[] playerHands, Material hintMaterial)
        {
            rig = origin;
            hands = playerHands;
            transform.SetParent(rig.transform, false);
            shoulders = new GameObject("Shoulders").transform;
            shoulders.SetParent(transform, false);
            yaw = HeadYaw();
            if (hintMaterial) hint = SlotHint.Create(hintMaterial, transform);
        }

        public void AddSlot(BeltTool tool, SlotLayout layout)
        {
            if (!tool) return;

            var area = layout.area == BodyArea.Hips ? transform : shoulders;
            var anchor = Point(tool.name + "Slot", area, layout.grip);
            anchor.localRotation = layout.rotation;
            tool.SetHome(anchor);

            if (layout.hasHint && hint)
                hint.Add(Point(tool.name + "Hint", area, layout.hint), tool);

            slots.Add(new Slot { tool = tool, reach = layout.area == BodyArea.Hips ? HipReach : ShoulderReach });
        }

        static Transform Point(string name, Transform parent, Vector3 position)
        {
            var point = new GameObject(name).transform;
            point.SetParent(parent, false);
            point.localPosition = position;
            return point;
        }

        void Update()
        {
            foreach (var hand in hands)
            {
                if (hand.Held)
                {
                    if (hand.TriggerDown) hand.Held.Use();
                    if (hand.GripUp) hand.ThrowHeld();
                    continue;
                }

                if (hand.Carried) continue;

                var near = Closest(hand.transform.position);
                Feel(hand, near);

                if (near != null && hand.GripDown) Take(hand, near.tool);
            }
        }

        // One short pulse on reaching a slot that has its tool.
        void Feel(PlayerHand hand, Slot near)
        {
            touching.TryGetValue(hand, out var last);

            if (near != null && near.tool.IsStowed)
            {
                if (near != last) hand.Input.Vibrate(0.4f, 0.05f);
                touching[hand] = near;
            }
            else if (last != null && last.Score(hand.transform.position) > LeaveAt)
            {
                touching[hand] = null;
            }
        }

        // After head tracking, so the body follows without a frame of delay.
        // The neck is used as the pivot so that looking down does not drag the belt around.
        void LateUpdate()
        {
            var head = rig.Camera.transform;
            float headYaw = HeadYaw();
            float difference = Mathf.Abs(Mathf.DeltaAngle(yaw, headYaw));
            if (difference > FollowAfterDegrees) turning = true;
            if (turning) yaw = Mathf.MoveTowardsAngle(yaw, headYaw, TurnSpeed * Time.deltaTime);
            if (difference < 5f) turning = false;

            Vector3 neck = head.position - head.rotation * new Vector3(0f, NeckUp, NeckForward);
            Vector3 local = rig.transform.InverseTransformPoint(neck);
            float eyeHeight = local.y + NeckUp;

            transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            transform.localPosition = new Vector3(local.x, eyeHeight * HipHeight, local.z);

            shoulders.localPosition = Vector3.up * (eyeHeight * (1f - HipHeight) - ShoulderDrop);
            if (hint) hint.Refresh(head);
        }

        // Yaw of the head relative to the rig. Adding "up" keeps it stable when looking down.
        float HeadYaw()
        {
            var head = rig.Camera.transform;
            Vector3 forward = head.forward.y < -0.5f ? head.forward + head.up : head.forward;
            forward = rig.transform.InverseTransformDirection(forward);
            return Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
        }

        // Only the nearest one. Includes tools in flight, so they can be caught.
        Slot Closest(Vector3 point)
        {
            Slot best = null;
            float bestScore = 1f;
            foreach (var slot in slots)
            {
                float score = slot.Score(point);
                if (score >= bestScore) continue;
                best = slot;
                bestScore = score;
            }
            return best;
        }

        void Take(PlayerHand hand, BeltTool tool)
        {
            foreach (var other in hands)
                if (other.Held == tool) other.Held = null;   // passed from one hand to the other

            hand.Held = tool;
            tool.Take(hand.transform);
            hand.Input.Vibrate(0.6f, 0.08f);
        }
    }
}
