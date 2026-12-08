using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BlacksmithMap.Crafting
{
    public interface IPatternChooser
    {
        bool IsChoosing { get; }
        Vector3 ChoicePoint { get; }
        void NextPattern();

        // The list the pattern panel shows, and the one chosen now.
        IReadOnlyList<PatternChoice> Choices { get; }
        int ChoiceIndex { get; }
        void Choose(int index);
    }

    // The A button (P on the keyboard, see the Input Actions asset), shared by every work place that has patterns.
    // It goes to the one the player is looking at.
    public static class PatternButton
    {
        static readonly List<IPatternChooser> choosers = new List<IPatternChooser>();
        static InputAction action;

        public static void Add(IPatternChooser chooser)
        {
            choosers.Add(chooser);
            if (action != null) return;

            action = GameInput.Action(GameInput.Pattern);
            action.performed += OnPressed;
        }

        public static void Remove(IPatternChooser chooser)
        {
            choosers.Remove(chooser);
            if (choosers.Count > 0 || action == null) return;

            action.performed -= OnPressed;
            action = null;
        }

        static void OnPressed(InputAction.CallbackContext context)
        {
            var camera = Camera.main;
            IPatternChooser best = null;
            float bestAngle = float.MaxValue;

            foreach (var chooser in choosers)
            {
                if (!chooser.IsChoosing) continue;

                float angle = camera
                    ? Vector3.Angle(camera.transform.forward, chooser.ChoicePoint - camera.transform.position)
                    : 0f;
                if (angle >= bestAngle) continue;
                best = chooser;
                bestAngle = angle;
            }
            best?.NextPattern();
        }
    }
}
