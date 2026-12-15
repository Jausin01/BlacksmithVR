using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace BlacksmithMap.Editor
{
    // The floor of the forge house and the stone path tiles lie on the ground without being teleport areas,
    // so the teleport ray stops on them and nothing happens. This makes them teleport areas.
    public static class TeleportFloorFix
    {
        const string FloorPath = "Map/House/solid__0002";
        const string PathPrefix = "PP_Stone_Path";
        const float MaxFloorThickness = 0.5f;   // a floor is flat; a taller piece has walls or a roof in it

        [MenuItem("Blacksmith/Make Forge Floor And Paths Teleportable")]
        static void Run()
        {
            var map = GameObject.Find("Map");
            if (!map) { Debug.LogError("Teleport floor: no 'Map' object in the scene."); return; }

            int added = 0;

            var floor = map.transform.Find(FloorPath.Substring("Map/".Length));
            if (!floor) Debug.LogWarning($"Teleport floor: '{FloorPath}' not found.");
            else if (!IsFlat(floor.gameObject))
                Debug.LogWarning($"Teleport floor: '{FloorPath}' is not flat (it has walls or a roof), left alone.");
            else if (Add(floor.gameObject)) added++;

            foreach (var piece in map.GetComponentsInChildren<Transform>(true))
                if (piece.name.StartsWith(PathPrefix) && Add(piece.gameObject)) added++;

            Debug.Log($"Teleport floor: {added} teleport area(s) added. Save the scene.");
        }

        static bool Add(GameObject target)
        {
            if (target.GetComponentInParent<TeleportationArea>()) return false;
            if (!target.GetComponentInChildren<Collider>(true)) return false;

            MapColliders.AddTeleportArea(target);
            EditorSceneManager.MarkSceneDirty(target.scene);
            return true;
        }

        static bool IsFlat(GameObject target)
        {
            var bounds = new Bounds();
            bool any = false;
            foreach (var collider in target.GetComponentsInChildren<Collider>(true))
            {
                if (!any) { bounds = collider.bounds; any = true; }
                else bounds.Encapsulate(collider.bounds);
            }
            return any && bounds.size.y <= MaxFloorThickness;
        }
    }
}
