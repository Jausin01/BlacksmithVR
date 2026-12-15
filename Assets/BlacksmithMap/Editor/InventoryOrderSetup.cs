using System.Collections.Generic;
using BlacksmithMap.Collect;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Puts the materials of the inventory board in a fixed order: metals from the weakest to the best,
    // then the woods, then the gems. Materials added later (cobalt, jade) used to land at the end.
    // Saved games keep working: they store the materials by name.
    public static class InventoryOrderSetup
    {
        static readonly string[] Order =
        {
            "IronOre", "CopperOre", "SilverOre", "GoldOre", "CobaltOre", "JadeOre",
            "OakWood", "BirchWood", "PineWood",
            "Ruby", "Sapphire",
        };

        [MenuItem("Blacksmith/Sort Inventory Order")]
        static void Run()
        {
            var inventory = Object.FindAnyObjectByType<Inventory>(FindObjectsInactive.Include);
            if (!inventory) { Debug.LogError("Inventory order: no Inventory in the scene."); return; }

            var serialized = new SerializedObject(inventory);
            var list = serialized.FindProperty("items");

            var current = new List<Object>();
            for (int i = 0; i < list.arraySize; i++) current.Add(list.GetArrayElementAtIndex(i).objectReferenceValue);

            var sorted = new List<Object>();
            foreach (var name in Order)
            {
                var item = current.Find(o => o && o.name == name);
                if (item) sorted.Add(item);
                else Debug.LogWarning($"Inventory order: '{name}' is not in the inventory list.");
            }
            foreach (var item in current)
                if (item && !sorted.Contains(item)) sorted.Add(item);   // anything unknown goes last

            for (int i = 0; i < sorted.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = sorted[i];
            serialized.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(inventory.gameObject.scene);
            Debug.Log("Inventory order: " + string.Join(", ", sorted.ConvertAll(o => o.name)) + ". Save the scene.");
        }
    }
}
