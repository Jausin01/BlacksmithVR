using System;
using BlacksmithMap.Guide;
using UnityEngine;

namespace BlacksmithMap.Comfort
{
    // The options panel. Each button cycles through the choices of one setting.
    // The look comes from the ComfortMenu prefab; this class gives the buttons their meaning.
    public class ComfortMenu
    {
        readonly ComfortSettings settings;
        readonly Action changed;
        readonly ComfortMenuView view;
        readonly GameObject root;

        public bool IsOpen => root.activeSelf;

        public ComfortMenu(ComfortSettings settings, Action changed, Action reset, ComfortMenuView prefab)
        {
            this.settings = settings;
            this.changed = changed;
            view = UnityEngine.Object.Instantiate(prefab);
            root = view.gameObject;
            BlacksmithMap.Style.UiSounds.Hook(root);
            view.GetComponent<Canvas>().worldCamera = Camera.main;

            foreach (var row in view.rows)
            {
                var option = row.option;
                row.button.onClick.AddListener(() =>
                {
                    Cycle(option);
                    Refresh();
                    this.changed();
                });
            }
            view.resetButton.onClick.AddListener(() => reset());
            view.closeButton.onClick.AddListener(() => root.SetActive(false));

            Refresh();
            root.SetActive(false);
        }

        public void Refresh()
        {
            foreach (var row in view.rows) row.value.text = Value(row.option);
        }

        string Value(ComfortOption option)
        {
            switch (option)
            {
                case ComfortOption.Movement:
                    return settings.moveMode == MoveMode.Both ? "Stick + Teleport" : settings.moveMode.ToString();
                case ComfortOption.MovementHand: return settings.moveHand.ToString();
                case ComfortOption.WalkDirection:
                    return settings.direction == MoveDirection.Head ? "Where I look" : "Where I point";
                case ComfortOption.WalkSpeed: return $"{settings.moveSpeed:0.0} m/s";
                case ComfortOption.Turning: return settings.turnMode.ToString();
                case ComfortOption.SnapAngle: return $"{settings.snapAngle:0}°";
                case ComfortOption.TurnSpeed: return $"{settings.turnSpeed:0}°/s";
                case ComfortOption.Vignette: return settings.vignette.ToString();
                case ComfortOption.Volume: return $"{settings.volume * 100f:0}%";
                case ComfortOption.Tutorial: return TutorialGuide.IsRunning ? "Skip it" : "Not running";
                default: return $"{settings.heightOffset * 100f:+0;-0;0} cm";
            }
        }

        void Cycle(ComfortOption option)
        {
            switch (option)
            {
                case ComfortOption.Movement: settings.moveMode = Next(settings.moveMode); break;
                case ComfortOption.MovementHand: settings.moveHand = Next(settings.moveHand); break;
                case ComfortOption.WalkDirection: settings.direction = Next(settings.direction); break;
                case ComfortOption.WalkSpeed: settings.moveSpeed = Next(settings.moveSpeed, 1.5f, 2.5f, 3.5f); break;
                case ComfortOption.Turning: settings.turnMode = Next(settings.turnMode); break;
                case ComfortOption.SnapAngle: settings.snapAngle = Next(settings.snapAngle, 30f, 45f, 90f); break;
                case ComfortOption.TurnSpeed: settings.turnSpeed = Next(settings.turnSpeed, 60f, 90f, 120f); break;
                case ComfortOption.Vignette: settings.vignette = Next(settings.vignette); break;
                case ComfortOption.Volume: settings.volume = Next(settings.volume, 1f, 0.75f, 0.5f, 0.25f, 0f); break;
                case ComfortOption.Tutorial: TutorialGuide.Skip(); break;
                default: settings.heightOffset = Next(settings.heightOffset, 0f, 0.2f, 0.4f, -0.2f); break;
            }
        }

        public void Toggle(Transform head)
        {
            if (root.activeSelf) root.SetActive(false);
            else Open(head);
        }

        // Places the panel in front of the player, upright.
        public void Open(Transform head)
        {
            var forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (forward == Vector3.zero) forward = Vector3.forward;

            root.transform.SetPositionAndRotation(
                head.position + forward * view.distance + Vector3.down * view.drop, Quaternion.LookRotation(forward));
            Refresh();   // the tutorial may have ended since the last time
            root.SetActive(true);
        }

        static T Next<T>(T current) where T : Enum
        {
            var values = (T[])Enum.GetValues(typeof(T));
            return values[(Array.IndexOf(values, current) + 1) % values.Length];
        }

        static float Next(float current, params float[] values)
        {
            int index = Array.FindIndex(values, v => Mathf.Approximately(v, current));
            return values[(index + 1) % values.Length];
        }
    }
}
