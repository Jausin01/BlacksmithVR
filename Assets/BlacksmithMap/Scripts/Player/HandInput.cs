using System;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using Hand = BlacksmithMap.Comfort.Hand;

namespace BlacksmithMap.Player
{
    // Buttons and vibration of one controller.
    public class HandInput : IDisposable
    {
        readonly InputAction grip, trigger, thumb;
        readonly XRNode node;

        public HandInput(Hand side)
        {
            string device = $"<XRController>{{{side}Hand}}/";
            node = side == Hand.Left ? XRNode.LeftHand : XRNode.RightHand;

            grip = Create(device + "grip");
            trigger = Create(device + "trigger");
            thumb = Create(device + "thumbstickTouched");
            thumb.AddBinding(device + "primaryTouched");
            thumb.AddBinding(device + "secondaryTouched");
        }

        static InputAction Create(string binding)
        {
            var action = new InputAction(type: InputActionType.Value, binding: binding);
            action.Enable();
            return action;
        }

        public float Grip => grip.ReadValue<float>();
        public float Trigger => trigger.ReadValue<float>();
        public bool ThumbResting => thumb.ReadValue<float>() > 0.5f;

        public void Vibrate(float strength, float seconds)
        {
            var controller = InputDevices.GetDeviceAtXRNode(node);
            if (controller.isValid) controller.SendHapticImpulse(0u, strength, seconds);
        }

        public void Dispose()
        {
            grip.Dispose();
            trigger.Dispose();
            thumb.Dispose();
        }
    }
}
