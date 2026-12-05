using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Jump;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

namespace BlacksmithMap.Comfort
{
    // Writes the settings into the locomotion components of the template XR rig.
    public class LocomotionApplier
    {
        const float LightAperture = 0.75f;    // smaller aperture means a stronger vignette
        const float StrongAperture = 0.55f;

        readonly ControllerInputActionManager[] hands;
        readonly InputActionManager actions;
        readonly DynamicMoveProvider move;
        readonly SnapTurnProvider snapTurn;
        readonly ContinuousTurnProvider smoothTurn;
        readonly TunnelingVignetteController vignette;

        public LocomotionApplier(XROrigin rig)
        {
            hands = rig.GetComponentsInChildren<ControllerInputActionManager>(true);
            actions = rig.GetComponentInChildren<InputActionManager>(true);
            move = rig.GetComponentInChildren<DynamicMoveProvider>(true);
            snapTurn = rig.GetComponentInChildren<SnapTurnProvider>(true);
            smoothTurn = rig.GetComponentInChildren<ContinuousTurnProvider>(true);
            vignette = rig.GetComponentInChildren<TunnelingVignetteController>(true);

            // Jumping is not part of the game and is a common source of motion sickness.
            var jump = rig.GetComponentInChildren<JumpProvider>(true);
            if (jump) jump.enabled = false;
        }

        public void Apply(ComfortSettings settings)
        {
            ApplyHands(settings);
            ApplySpeeds(settings);
            ApplyVignette(settings.vignette);
        }

        // The movement hand walks; the other hand turns and teleports.
        void ApplyHands(ComfortSettings settings)
        {
            foreach (var hand in hands)
            {
                var side = hand.name.Contains("Left") ? Hand.Left : Hand.Right;
                bool walks = side == settings.moveHand && settings.moveMode != MoveMode.Teleport;

                SetTeleportAllowed(side, settings.moveMode != MoveMode.Smooth);
                hand.smoothTurnEnabled = settings.turnMode == TurnMode.Smooth;
                hand.smoothMotionEnabled = walks;
            }
        }

        // An empty binding override survives the manager enabling the action again.
        void SetTeleportAllowed(Hand side, bool allowed)
        {
            if (!actions) return;

            foreach (var asset in actions.actionAssets)
            {
                var action = asset.FindAction($"XRI {side} Locomotion/Teleport Mode");
                if (action == null) continue;

                if (allowed) action.RemoveAllBindingOverrides();
                else
                    for (int i = 0; i < action.bindings.Count; i++)
                        action.ApplyBindingOverride(i, string.Empty);
            }
        }

        void ApplySpeeds(ComfortSettings settings)
        {
            if (move)
            {
                move.moveSpeed = settings.moveSpeed;
                var direction = settings.direction == MoveDirection.Head
                    ? DynamicMoveProvider.MovementDirection.HeadRelative
                    : DynamicMoveProvider.MovementDirection.HandRelative;
                move.leftHandMovementDirection = direction;
                move.rightHandMovementDirection = direction;
            }
            if (snapTurn) snapTurn.turnAmount = settings.snapAngle;
            if (smoothTurn) smoothTurn.turnSpeed = settings.turnSpeed;
        }

        void ApplyVignette(VignetteLevel level)
        {
            if (!vignette) return;

            vignette.gameObject.SetActive(true);
            foreach (var provider in vignette.locomotionVignetteProviders)
            {
                provider.enabled = level != VignetteLevel.Off;
                provider.overrideDefaultParameters = true;
                provider.overrideParameters.apertureSize =
                    level == VignetteLevel.Strong ? StrongAperture : LightAperture;
            }
        }
    }
}
