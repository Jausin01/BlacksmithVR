using BlacksmithMap.Collect;
using BlacksmithMap.Crafting;
using BlacksmithMap.Forge;
using BlacksmithMap.Impact;
using UnityEditor;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // The stump where logs are carved into grips.
    public static class CarvingSetup
    {
        const string RootName = "CarvingStump";
        const string GhostMaterial = "Assets/BlacksmithMap/Materials/Marker.mat";
        static readonly Vector3 Position = new Vector3(8.5f, 0f, 33.4f);

        public static void Apply()
        {
            var old = GameObject.Find(RootName);
            if (old) Object.DestroyImmediate(old);

            var root = new GameObject(RootName).transform;
            root.position = Position;

            var stump = ImpactSetup.Place("PP_Tree_Trunk_01", root, Position, new Vector3(1.7f, 1.45f, 1.7f));
            if (!stump) return;

            stump.AddComponent<StrikeTarget>().surface = StrikeSurface.Wood;
            var renderer = stump.GetComponentInChildren<Renderer>();
            float top = renderer.bounds.max.y;

            // Above the stump: logs let go here stay.
            var zone = root.gameObject.AddComponent<DropZone>();
            zone.area = new Bounds(new Vector3(Position.x, top + 0.12f, Position.z), new Vector3(0.55f, 0.4f, 0.55f));

            var carving = root.gameObject.AddComponent<GripCarving>();
            carving.ghostMaterial = AssetDatabase.LoadAssetAtPath<Material>(GhostMaterial);
            carving.templates = new SwordPart[SwordPartCatalog.Variants];
            for (int i = 0; i < carving.templates.Length; i++)
            {
                carving.templates[i] = SwordPartCatalog.Grip(i, root, Vector3.zero);
                carving.templates[i].gameObject.SetActive(false);
            }
        }
    }
}
