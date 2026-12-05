using System.Collections.Generic;
using BlacksmithMap.Comfort;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

namespace BlacksmithMap.Player
{
    // One hand of the player: follows its controller, animates the fingers and holds a tool.
    public class PlayerHand : MonoBehaviour
    {
        const float PressAt = 0.6f, ReleaseAt = 0.4f;
        const float ThrowBoost = 1.3f;   // a little help so throws feel strong

        static readonly List<PlayerHand> all = new List<PlayerHand>();
        public static IReadOnlyList<PlayerHand> All => all;   // for things the hands can grab

        readonly HandMotion motion = new HandMotion();
        HandRig rig;
        bool gripped, triggered;

        InputAction aim;

        public HandInput Input { get; private set; }
        public BeltTool Held { get; set; }
        public Carryable Carried { get; set; }         // a loose object, not a tool
        public bool Gripping => gripped;
        public bool GripDown { get; private set; }      // true only on the frame the grip closes
        public bool GripUp { get; private set; }
        public bool TriggerDown { get; private set; }

        // Where the controller points, in world space.
        public Vector3 Aim
        {
            get
            {
                var rotation = aim.ReadValue<Quaternion>();
                var space = transform.parent;
                bool tracked = rotation.x != 0f || rotation.y != 0f || rotation.z != 0f || rotation.w != 0f;
                return tracked && space ? space.rotation * rotation * Vector3.forward : transform.forward;
            }
        }

        // Built inactive so the pose driver starts with its actions already assigned.
        public static PlayerHand Create(Hand side, Transform trackingSpace, GameObject model)
        {
            var root = new GameObject(side + "PlayerHand");
            root.SetActive(false);
            root.transform.SetParent(trackingSpace, false);

            string device = $"<XRController>{{{side}Hand}}/";
            var driver = root.AddComponent<TrackedPoseDriver>();
            driver.positionInput = new InputActionProperty(
                new InputAction("Position", binding: device + "devicePosition", expectedControlType: "Vector3"));
            driver.rotationInput = new InputActionProperty(
                new InputAction("Rotation", binding: device + "deviceRotation", expectedControlType: "Quaternion"));

            var hand = root.AddComponent<PlayerHand>();
            hand.Input = new HandInput(side);
            hand.aim = new InputAction("Aim", binding: device + "pointerRotation", expectedControlType: "Quaternion");
            hand.aim.Enable();
            hand.rig = Instantiate(model, root.transform).AddComponent<HandRig>();
            hand.rig.Setup(side);

            root.SetActive(true);
            return hand;
        }

        public void ThrowHeld()
        {
            if (!Held) return;

            motion.Read(transform.parent, out Vector3 velocity, out Vector3 spin);
            Held.Release(velocity * ThrowBoost, spin);
            Held = null;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void Update()
        {
            motion.Record(transform);

            bool was = gripped;
            gripped = Input.Grip > (gripped ? ReleaseAt : PressAt);
            GripDown = gripped && !was;
            GripUp = !gripped && was;

            was = triggered;
            triggered = Input.Trigger > (triggered ? ReleaseAt : PressAt);
            TriggerDown = triggered && !was;

            if (Held)
                rig.SetCurl(Held.thumbCurl, Held.indexCurl, Held.fingerCurl);
            else
                rig.SetCurl(Input.ThumbResting ? 0.5f : Input.Grip * 0.6f, Input.Trigger, Input.Grip);
        }

        void OnDestroy()
        {
            Input?.Dispose();
            aim?.Dispose();
        }
    }
}
