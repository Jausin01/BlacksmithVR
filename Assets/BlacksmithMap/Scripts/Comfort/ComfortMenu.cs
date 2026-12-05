using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BlacksmithMap.Comfort
{
    // The options panel. Each button cycles through the choices of one setting.
    public class ComfortMenu
    {
        const float Width = 800f, RowHeight = 76f, Distance = 1.2f, Drop = 0.15f;

        readonly ComfortSettings settings;
        readonly Action changed;
        readonly GameObject root;
        readonly List<Action> refreshers = new List<Action>();
        int rows;

        public bool IsOpen => root.activeSelf;

        public ComfortMenu(ComfortSettings settings, Action changed, Action reset)
        {
            this.settings = settings;
            this.changed = changed;
            root = MenuWidgets.CreateCanvas("ComfortMenu", new Vector2(Width, 900f), new Color(0.1f, 0.07f, 0.05f, 0.94f));
            MenuWidgets.CreateLabel(root.transform, "Comfort Options", new Vector2(0f, 395f),
                new Vector2(Width, 60f), TextAlignmentOptions.Center);

            AddRows();

            MenuWidgets.CreateButton(root.transform, "Reset", new Vector2(-190f, -390f), new Vector2(340f, 66f),
                () => reset());
            MenuWidgets.CreateButton(root.transform, "Close", new Vector2(190f, -390f), new Vector2(340f, 66f),
                () => root.SetActive(false));

            Refresh();
            root.SetActive(false);
        }

        void AddRows()
        {
            AddRow("Movement", () => settings.moveMode == MoveMode.Both ? "Stick + Teleport" : settings.moveMode.ToString(),
                () => settings.moveMode = Next(settings.moveMode));
            AddRow("Movement hand", () => settings.moveHand.ToString(),
                () => settings.moveHand = Next(settings.moveHand));
            AddRow("Walk direction", () => settings.direction == MoveDirection.Head ? "Where I look" : "Where I point",
                () => settings.direction = Next(settings.direction));
            AddRow("Walk speed", () => $"{settings.moveSpeed:0.0} m/s",
                () => settings.moveSpeed = Next(settings.moveSpeed, 1.5f, 2.5f, 3.5f));
            AddRow("Turning", () => settings.turnMode.ToString(),
                () => settings.turnMode = Next(settings.turnMode));
            AddRow("Snap angle", () => $"{settings.snapAngle:0}°",
                () => settings.snapAngle = Next(settings.snapAngle, 30f, 45f, 90f));
            AddRow("Smooth turn speed", () => $"{settings.turnSpeed:0}°/s",
                () => settings.turnSpeed = Next(settings.turnSpeed, 60f, 90f, 120f));
            AddRow("Vignette", () => settings.vignette.ToString(),
                () => settings.vignette = Next(settings.vignette));
            AddRow("Height", () => $"{settings.heightOffset * 100f:+0;-0;0} cm",
                () => settings.heightOffset = Next(settings.heightOffset, 0f, 0.2f, 0.4f, -0.2f));
        }

        void AddRow(string title, Func<string> value, Action cycle)
        {
            float y = 310f - rows++ * RowHeight;
            MenuWidgets.CreateLabel(root.transform, title, new Vector2(-180f, y), new Vector2(360f, 64f),
                TextAlignmentOptions.MidlineLeft);

            var text = MenuWidgets.CreateButton(root.transform, "", new Vector2(190f, y), new Vector2(340f, 64f), () =>
            {
                cycle();
                Refresh();
                changed();
            });
            refreshers.Add(() => text.text = value());
        }

        public void Refresh()
        {
            foreach (var refresh in refreshers) refresh();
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
                head.position + forward * Distance + Vector3.down * Drop, Quaternion.LookRotation(forward));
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
