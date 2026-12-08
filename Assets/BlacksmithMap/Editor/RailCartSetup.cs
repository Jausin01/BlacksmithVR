using BlacksmithMap.Rails;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Adds the rails data and the cart that rides on them. The mine carts that were standing still at the
    // three stops are switched off, since the moving cart takes their place.
    public static class RailCartSetup
    {
        const string DataPath = "Assets/BlacksmithMap/Data/rail_network.json";
        const string CartModel = "Assets/PurePoly/Mining_Pack/Prefabs/Rails and Mine Carts/PP_Mine_Cart_01.prefab";
        const string PrefabPath = "Assets/BlacksmithMap/Prefabs/Rails/RailCart.prefab";

        [MenuItem("Blacksmith/Add Rail Cart")]
        static void Run()
        {
            var data = AssetDatabase.LoadAssetAtPath<TextAsset>(DataPath);
            if (!data)
            {
                Debug.LogError($"Rails: {DataPath} not found.");
                return;
            }

            var network = Object.FindAnyObjectByType<RailNetwork>();
            if (!network)
            {
                network = new GameObject("Rails").AddComponent<RailNetwork>();
                var so = new SerializedObject(network);
                so.FindProperty("data").objectReferenceValue = data;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            if (!AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)) BuildPrefab();

            if (!Object.FindAnyObjectByType<RailCart>())
                PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));

            SwitchOffParkedCarts(network);
            EditorSceneManager.MarkSceneDirty(network.gameObject.scene);
            Selection.activeGameObject = network.gameObject;
            Debug.Log("Rails: RailNetwork and RailCart are in the scene. Select Rails to see the track and the stops.");
        }

        static void BuildPrefab()
        {
            var root = new GameObject("RailCart");
            var cart = root.AddComponent<RailCart>();

            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CartModel), root.transform);
            model.name = "View";
            // The cart moves every frame, so its model has no colliders.
            foreach (var collider in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(collider);

            // Where a head must be to get on: the cart and a little around it.
            var area = root.AddComponent<BoxCollider>();
            area.isTrigger = true;
            area.size = new Vector3(2.4f, 2.2f, 2f);
            area.center = new Vector3(0f, 1.1f, 0f);

            var so = new SerializedObject(cart);
            so.FindProperty("boardArea").objectReferenceValue = area;
            so.ApplyModifiedPropertiesWithoutUndo();

            EnsureFolder("Assets/BlacksmithMap/Prefabs/Rails");
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
        }

        // Turns off the standing carts that are on a stop, so the cart does not stop inside them.
        static void SwitchOffParkedCarts(RailNetwork network)
        {
            foreach (var transform in Object.FindObjectsByType<Transform>())
            {
                if (!transform.name.StartsWith("PP_Mine_Cart_") || transform.GetComponentInParent<RailCart>()) continue;
                foreach (var stop in network.Stops)
                {
                    var spot = stop.segment.PointAt(stop.distance);
                    var flat = new Vector2(transform.position.x - spot.x, transform.position.z - spot.z);
                    if (flat.magnitude > 1.5f) continue;

                    transform.gameObject.SetActive(false);
                    Debug.Log($"Rails: switched off {transform.name} at {stop.name}.");
                }
            }
        }

        static void EnsureFolder(string path)
        {
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
