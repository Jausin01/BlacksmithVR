using System.Collections.Generic;
using BlacksmithMap.Comfort;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Adds the Volume and Tutorial rows to the Config panel prefab, below the Height row.
    // Each new row is a copy of the Height row, so it keeps the look the UI style gave it.
    public static class ComfortRowsSetup
    {
        const string PrefabPath = "Assets/BlacksmithMap/Prefabs/UI/ComfortMenu.prefab";
        const float RowStep = 76f;   // the distance between two rows of the panel

        [MenuItem("Blacksmith/Add Volume And Tutorial Rows To Config")]
        static void Run()
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                if (Add(root)) PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static bool Add(GameObject root)
        {
            var view = root.GetComponent<ComfortMenuView>();
            var panel = (RectTransform)root.transform;
            var source = System.Array.Find(view.rows, row => row.option == ComfortOption.Height);
            if (source == null || !source.button || !source.value)
            {
                Debug.LogError("Config rows: the Height row was not found in the prefab.");
                return false;
            }
            if (System.Array.Exists(view.rows, row => row.option == ComfortOption.Volume))
            {
                Debug.Log("Config rows: the rows are already there.");
                return false;
            }

            if (!Mathf.Approximately(panel.pivot.y, 0.5f))
            {
                Debug.LogError("Config rows: the panel pivot is not centred, the layout would be wrong.");
                return false;
            }

            var labelName = source.button.name.Replace(" button", "");
            var label = panel.Find(labelName);
            if (!label)
            {
                Debug.LogError($"Config rows: no label named '{labelName}' next to the Height button.");
                return false;
            }

            // The panel grows by two rows. Its pivot is the middle, so everything moves up by one row
            // to keep the margin above the title, and the two buttons at the bottom move down by two.
            panel.sizeDelta += new Vector2(0f, RowStep * 2f);
            foreach (RectTransform child in panel)
                child.anchoredPosition += new Vector2(0f, RowStep);
            foreach (var name in new[] { "Reset", "Close" })
            {
                var button = panel.Find(name);
                if (button) ((RectTransform)button).anchoredPosition -= new Vector2(0f, RowStep * 2f);
            }

            var rows = new List<ComfortMenuView.Row>(view.rows);
            rows.Add(Copy(view, panel, label, source, ComfortOption.Volume, "Volume", 1));
            rows.Add(Copy(view, panel, label, source, ComfortOption.Tutorial, "Tutorial", 2));
            view.rows = rows.ToArray();
            Debug.Log("Config rows: Volume and Tutorial added.");
            return true;
        }

        static ComfortMenuView.Row Copy(ComfortMenuView view, RectTransform panel, Transform label,
            ComfortMenuView.Row source, ComfortOption option, string title, int below)
        {
            var newLabel = (RectTransform)Object.Instantiate(label.gameObject, panel, false).transform;
            newLabel.name = title;
            newLabel.anchoredPosition = ((RectTransform)label).anchoredPosition - new Vector2(0f, RowStep * below);
            foreach (var text in newLabel.GetComponentsInChildren<TMP_Text>(true)) text.text = title;

            var button = Object.Instantiate(source.button.gameObject, panel, false);
            button.name = title + " button";
            ((RectTransform)button.transform).anchoredPosition =
                ((RectTransform)source.button.transform).anchoredPosition - new Vector2(0f, RowStep * below);

            return new ComfortMenuView.Row
            {
                option = option,
                button = button.GetComponent<UnityEngine.UI.Button>(),
                value = button.GetComponentInChildren<TMP_Text>(true),
            };
        }
    }
}
