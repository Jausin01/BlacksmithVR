using System;
using Hand = BlacksmithMap.Comfort.Hand;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace BlacksmithMap.Player
{
    // Buttons and vibration of one controller. The actions live in the Input Actions asset,
    // in the map named after the hand ("Left" or "Right").
    public class HandInput : IDisposable
    {
        readonly InputAction grip, trigger, thumb;
        readonly XRNode node;

        public HandInput(Hand side)
        {
            node = side == Hand.Left ? XRNode.LeftHand : XRNode.RightHand;
            grip = GameInput.Action($"{side}/Grip");
            trigger = GameInput.Action($"{side}/Trigger");
            thumb = GameInput.Action($"{side}/ThumbResting");
        }

        public float Grip => grip.ReadValue<float>();
        public float Trigger => trigger.ReadValue<float>();
        public bool ThumbResting => thumb.ReadValue<float>() > 0.5f;

        public void Vibrate(float strength, float seconds)
        {
            var controller = InputDevices.GetDeviceAtXRNode(node);
            if (controller.isValid) controller.SendHapticImpulse(0u, strength, seconds);
        }

        // The actions belong to the asset, which GameInput turns off.
        public void Dispose() { }
    }
}
