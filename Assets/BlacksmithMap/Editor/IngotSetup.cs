using BlacksmithMap.Forge;
using BlacksmithMap.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Turns the bars near the forge into ingots that can be carried and heated,
    // and teaches the tongs to grab them.
    public static class IngotSetup
    {
        const string BarPrefix = "PP_Bar_";
        const string MaterialPath = "Assets/BlacksmithMap/Materials/HotMetal.mat";
        const string ShaderPath = "Assets/BlacksmithMap/Shaders/HotMetal.shader";
        const float AroundForge = 6f;   // metres; bars elsewhere on the map stay as scenery

        public static void Apply(GameObject player, ForgeFire fire)
        {
            var material = HotMaterial();
            int count = 0;
            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var child in root.GetComponentsInChildren<Transform>(true))
                {
                    if (!IsBar(child) || Vector3.Distance(child.position, fire.transform.position) > AroundForge)
                        continue;

                    SetUp(child.gameObject, fire, material);
                    count++;
                }

            if (count == 0) Debug.LogWarning("Player: no metal bars found near the forge.");

            if (player.TryGetComponent<PlayerController>(out var controller) && controller.tongs)
                TongsSetup.Apply(controller.tongs);
        }

        // The prefab instance itself, not a mesh inside it with the same name.
        static bool IsBar(Transform target) =>
            target.name.StartsWith(BarPrefix) && !(target.parent && target.parent.name.StartsWith(BarPrefix));

        static void SetUp(GameObject bar, ForgeFire fire, Material material)
        {
            // Moves and changes colour: no batching or baking.
            foreach (var part in bar.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.SetStaticEditorFlags(part.gameObject, 0);
                PrefabUtility.RecordPrefabInstancePropertyModifications(part.gameObject);
            }

            // A moving body cannot use the concave mesh colliders of the map; a box replaces them.
            foreach (var mesh in bar.GetComponentsInChildren<MeshCollider>(true))
            {
                mesh.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(mesh);
            }
            if (!bar.TryGetComponent<BoxCollider>(out var box)) box = bar.AddComponent<BoxCollider>();
            var bounds = LocalBounds(bar.transform);
            box.center = bounds.center;
            box.size = bounds.size;

            if (!bar.TryGetComponent<Rigidbody>(out var body)) body = bar.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            if (!bar.TryGetComponent<Ingot>(out _)) bar.AddComponent<Ingot>();
            if (!bar.TryGetComponent<MetalHeat>(out var heat)) heat = bar.AddComponent<MetalHeat>();
            heat.fire = fire;
            heat.hotMaterial = material;
            PrefabUtility.RecordPrefabInstancePropertyModifications(heat);
        }

        static Bounds LocalBounds(Transform root)
        {
            var bounds = new Bounds();
            bool first = true;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                foreach (var vertex in filter.sharedMesh.vertices)
                {
                    var point = root.InverseTransformPoint(filter.transform.TransformPoint(vertex));
                    if (first) bounds = new Bounds(point, Vector3.zero);
                    else bounds.Encapsulate(point);
                    first = false;
                }
            return bounds;
        }

        // Saved as an asset so the shader is included in the build.
        static Material HotMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material) return material;

            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (!shader)
            {
                Debug.LogWarning($"Player: shader not found: {ShaderPath}");
                return null;
            }

            material = new Material(shader);
            AssetDatabase.CreateAsset(material, MaterialPath);
            return material;
        }
    }
}
