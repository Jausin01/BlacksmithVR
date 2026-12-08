using BlacksmithMap.Player;
using UnityEditor;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Puts the Player prefab in a freshly built map. The prefab is Prefabs/Player.prefab.
    public static class PlayerPlacer
    {
        public const string PrefabPath = "Assets/BlacksmithMap/Prefabs/Player.prefab";
        public const string ComfortMenuPath = "Assets/BlacksmithMap/Prefabs/UI/ComfortMenu.prefab";

        public static void Place()
        {
            if (Object.FindAnyObjectByType<PlayerController>()) return;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab) PrefabUtility.InstantiatePrefab(prefab);
            else Debug.LogWarning($"Player: prefab not found: {PrefabPath}. Restore it from version control.");
        }
    }
}
