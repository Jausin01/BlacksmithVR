using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Menu entry that assembles the map in a new scene. Other scenes are not touched.
    public static class MapBuilder
    {
        const string Root = "Assets/BlacksmithMap";
        const string LayoutPath = Root + "/Data/map_layout.json";
        const string ModelPath = Root + "/Models/MapCustom.glb";
        const string ScenePath = Root + "/BlacksmithMap.unity";

        [MenuItem("Blacksmith/Build Map Scene")]
        static void Build()
        {
            var layout = MapLayout.Load(LayoutPath);
            if (layout == null)
            {
                Debug.LogError($"Map: layout not found: {LayoutPath}");
                return;
            }

            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Rebuild map",
                    "BlacksmithMap.unity will be replaced. Manual changes in it will be lost.",
                    "Replace", "Cancel"))
                return;

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var camera = Camera.main;
            if (camera) Object.DestroyImmediate(camera.gameObject);   // the XR rig brings its own

            var pieces = new MapPieces();
            int mismatches = pieces.CountBoundsMismatches(layout.assets);

            var map = new GameObject("Map").transform;
            var village = CreateChild("Outside", map);
            var mine = CreateChild("Mine", map);
            var gate = MapGameplay.CreateGate(layout.gate, mine);

            PlacePieces(layout, pieces, village, mine, gate);
            MapPieces.PlaceCustom(ModelPath, map);
            MapGameplay.CreateLakeBlocker(layout.lake, mine);
            foreach (var line in layout.boundaries)
                MapGameplay.CreateWall("Boundary", line, map);
            MapLighting.Build(layout.lights, map, gate);
            MarkStatic(map, gate);
            MapGameplay.PlaceRig(layout.spawn);
            new GameObject("Comfort").AddComponent<Comfort.ComfortController>().menuPrefab =
                AssetDatabase.LoadAssetAtPath<Comfort.ComfortMenuView>(PlayerPlacer.ComfortMenuPath);
            PlayerPlacer.Place();

            EditorSceneManager.SaveScene(scene, ScenePath);
            MapBakeSetup.Prepare();
            Debug.Log($"Map built: {layout.pieces.Length} pieces, {mismatches} bounds mismatches.");
        }

        static Transform CreateChild(string name, Transform parent)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent);
            return child;
        }

        static void PlacePieces(MapLayout layout, MapPieces pieces, Transform village, Transform mine, Transform gate)
        {
            foreach (var piece in layout.pieces)
            {
                var parent = piece.gate ? gate : piece.inMine ? mine : village;
                var instance = pieces.Place(piece, parent);
                if (instance && !string.IsNullOrEmpty(piece.ore))
                    MapGameplay.AddOre(instance, piece);
            }
        }

        // Ore nodes and the gate change at runtime, so they stay dynamic.
        static void MarkStatic(Transform map, Transform gate)
        {
            const StaticEditorFlags flags = StaticEditorFlags.BatchingStatic |
                                            StaticEditorFlags.OccluderStatic |
                                            StaticEditorFlags.OccludeeStatic;

            foreach (var renderer in map.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.transform.IsChildOf(gate) || renderer.GetComponentInParent<OreNode>()) continue;
                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, flags);
            }
        }
    }
}
