using UnityEngine;
using UnityEngine.XR;

namespace BlacksmithMap.Rails
{
    // The buttons the rider uses, read from both controllers: the A / X button and the thumbsticks.
    public class RiderInput
    {
        bool wasPressed;

        public bool ButtonDown { get; private set; }   // true only on the frame the button goes down
        public Vector2 Stick { get; private set; }     // the stick pushed the furthest

        // Call once a frame.
        public void Tick()
        {
            bool pressed = false;
            Vector2 strongest = Vector2.zero;

            foreach (var node in new[] { XRNode.LeftHand, XRNode.RightHand })
            {
                var device = InputDevices.GetDeviceAtXRNode(node);
                if (!device.isValid) continue;

                if (device.TryGetFeatureValue(CommonUsages.primaryButton, out bool button) && button) pressed = true;
                if (device.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 stick) &&
                    stick.sqrMagnitude > strongest.sqrMagnitude)
                    strongest = stick;
            }

            ButtonDown = pressed && !wasPressed;
            wasPressed = pressed;
            Stick = strongest;
        }
    }
}
