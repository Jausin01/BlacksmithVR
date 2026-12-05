using BlacksmithMap.Collect;
using BlacksmithMap.Crafting;
using BlacksmithMap.Forge;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // A hopper and a stone for the bars in front of the old kiln, which becomes the smelter.
    public static class SmeltingSetup
    {
        const string RootName = "Smelter";
        const string Materials = "Assets/BlacksmithMap/Materials";
        const string DoneSound = "Assets/BlacksmithMap/Audio/metal_1.wav";
        const float Top = 0.75f;     // waist height, no need to crouch

        static readonly Vector3 Kiln = new Vector3(7.4f, 0f, 37.4f);
        static readonly Vector3 Hopper = new Vector3(7.85f, 0f, 35.7f);
        static readonly Vector3 Stone = new Vector3(7.05f, 0f, 35.7f);

        public static void Apply()
        {
            var old = GameObject.Find(RootName);
            if (old) Object.DestroyImmediate(old);

            var root = new GameObject(RootName).transform;
            var stone = LoadOrCreate("SmelterStone", new Color(0.23f, 0.21f, 0.2f));
            var wood = LoadOrCreate("PartOak", new Color(0.5f, 0.33f, 0.16f));

            BuildHopper(root, stone, wood);
            Block(root, Stone + Vector3.up * (Top * 0.5f), new Vector3(0.35f, Top, 0.5f), stone);

            var zone = root.gameObject.AddComponent<DropZone>();
            zone.area = new Bounds(Hopper + Vector3.up * (Top + 0.15f), new Vector3(0.5f, 0.5f, 0.5f));

            var smelter = root.gameObject.AddComponent<Smelter>();
            smelter.output = Stone + Vector3.up * Top;
            smelter.chimney = Kiln + Vector3.up * 3.85f;
            smelter.sign = Hopper + new Vector3(-0.4f, Top + 0.1f, 0f);
            smelter.smokeMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{Materials}/Steam.mat");
            smelter.done = AssetDatabase.LoadAssetAtPath<AudioClip>(DoneSound);
            smelter.templates = Templates(root);
        }

        // A stone base with a low wooden tray on top.
        static void BuildHopper(Transform root, Material stone, Material wood)
        {
            const float Size = 0.45f, Wall = 0.04f, Depth = 0.12f;
            float floor = Top - Depth;

            Block(root, Hopper + Vector3.up * (floor * 0.5f), new Vector3(Size, floor, Size), stone);
            for (int side = -1; side <= 1; side += 2)
            {
                float edge = side * (Size - Wall) * 0.5f;
                Block(root, Hopper + new Vector3(edge, floor + Depth * 0.5f, 0f), new Vector3(Wall, Depth, Size), wood);
                Block(root, Hopper + new Vector3(0f, floor + Depth * 0.5f, edge), new Vector3(Size, Depth, Wall), wood);
            }
        }

        static void Block(Transform root, Vector3 position, Vector3 size, Material material)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.transform.SetParent(root, false);
            block.transform.position = position;
            block.transform.localScale = size;
            block.GetComponent<Renderer>().sharedMaterial = material;
        }

        // A hidden copy of one bar of each metal, with everything the other steps gave it.
        static Ingot[] Templates(Transform root)
        {
            var templates = new Ingot[System.Enum.GetValues(typeof(MetalKind)).Length];
            foreach (var scene in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var work in scene.GetComponentsInChildren<Workpiece>(false))
                {
                    int kind = (int)work.kind;
                    if (templates[kind]) continue;

                    var copy = Object.Instantiate(work.gameObject);
                    copy.name = $"SmeltedBar_{work.kind}";
                    copy.transform.localScale = work.transform.lossyScale;
                    copy.transform.SetParent(root, true);
                    copy.SetActive(false);
                    templates[kind] = copy.GetComponent<Ingot>();
                }

            for (int i = 0; i < templates.Length; i++)
                if (!templates[i]) Debug.LogWarning($"Player: no {(MetalKind)i} bar to copy for the smelter.");
            return templates;
        }

        static Material LoadOrCreate(string name, Color colour)
        {
            string path = $"{Materials}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;

            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = colour };
            material.SetFloat("_Smoothness", 0.15f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
