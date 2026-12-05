using BlacksmithMap.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Adds the player object (wall blocking, hands, tool belt) to the open scene.
    // The map is not rebuilt, so the baked lighting is kept.
    public static class PlayerSetup
    {
        const string HandsPath = "Assets/BlacksmithMap/Models/Hands.glb";
        const string MobilePipelinePath = "Assets/Settings/Project Configuration/Performance URP Config.asset";
        const string MaterialsFolder = "Assets/BlacksmithMap/Materials";
        const string HintShaderPath = "Assets/BlacksmithMap/Shaders/SlotHint.shader";
        const float WallHeight = 5f;

        [MenuItem("Blacksmith/Add Hands And Tool Belt")]
        static void AddToOpenScene()
        {
            Create();
            RaiseLakeWall();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("Player: hands and tool belt added to the scene.");
        }

        public static void Create()
        {
            var old = GameObject.Find("Player");
            if (old && old.GetComponent<PlayerController>()) Object.DestroyImmediate(old);

            var player = new GameObject("Player").AddComponent<PlayerController>();
            player.handsModel = AssetDatabase.LoadAssetAtPath<GameObject>(HandsPath);
            if (!player.handsModel) Debug.LogWarning($"Player: hands model not found: {HandsPath}");

            player.hintMaterial = LoadOrCreateHintMaterial();

            player.hammer = Keep(player, ToolCatalog.Hammer());
            player.pickaxe = Keep(player, ToolCatalog.Pickaxe());
            player.axe = Keep(player, ToolCatalog.Axe());
            player.tongs = Keep(player, ToolCatalog.Tongs());
            player.flashlight = Keep(player, ToolCatalog.Flashlight());

            AllowOneExtraLight();
            ImpactSetup.Apply(player.gameObject);
            ForgeSetup.Apply(player.gameObject);
            CollectionSetup.Apply(player.gameObject);
            CarvingSetup.Apply();
            SmeltingSetup.Apply();
        }

        // Saved as an asset so the shader is included in the build. Edit it to tune the dot.
        static Material LoadOrCreateHintMaterial()
        {
            string path = $"{MaterialsFolder}/SlotHint.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;

            var shader = AssetDatabase.LoadAssetAtPath<Shader>(HintShaderPath);
            if (!shader)
            {
                Debug.LogWarning($"Player: shader not found: {HintShaderPath}");
                return null;
            }

            if (!AssetDatabase.IsValidFolder(MaterialsFolder))
                AssetDatabase.CreateFolder("Assets/BlacksmithMap", "Materials");

            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        // Tools wait under the player object until the belt takes them at runtime.
        static BeltTool Keep(PlayerController player, BeltTool tool)
        {
            if (tool) tool.transform.SetParent(player.transform, false);
            return tool;
        }

        // The Quest pipeline had extra lights off; the flashlight needs one per object.
        static void AllowOneExtraLight()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<ScriptableObject>(MobilePipelinePath);
            if (!pipeline)
            {
                Debug.LogWarning($"Player: pipeline asset not found: {MobilePipelinePath}");
                return;
            }

            var settings = new SerializedObject(pipeline);
            settings.FindProperty("m_AdditionalLightsRenderingMode").intValue = 1;   // per pixel
            settings.FindProperty("m_AdditionalLightsPerObjectLimit").intValue = 1;
            settings.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
        }

        // Scenes built earlier have a low lake wall that the head can lean over.
        static void RaiseLakeWall()
        {
            var lake = GameObject.Find("LakeBlocker");
            if (!lake) return;

            var scale = lake.transform.localScale;
            var position = lake.transform.position;
            float bottom = position.y - scale.y;     // a Unity cylinder is 2 units tall
            lake.transform.localScale = new Vector3(scale.x, WallHeight * 0.5f, scale.z);
            lake.transform.position = new Vector3(position.x, bottom + WallHeight * 0.5f, position.z);
        }
    }
}
