using BlacksmithMap.Forge;
using BlacksmithMap.Impact;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Makes the ingots forgeable on the anvil beside the forge.
    public static class CraftingSetup
    {
        const string MaterialPath = "Assets/BlacksmithMap/Materials/Marker.mat";
        const float AroundForge = 6f;

        public static void Apply(ForgeFire fire)
        {
            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var ingot in root.GetComponentsInChildren<Ingot>(true))
                    SetUp(ingot.gameObject);

            var anvil = FindAnvil(fire.transform.position);
            if (!anvil)
            {
                Debug.LogWarning("Player: no anvil found near the forge.");
                return;
            }

            var forging = new GameObject("AnvilForging").AddComponent<AnvilForging>();
            forging.transform.SetParent(fire.transform, false);   // replaced together with the forge
            forging.anvil = anvil.bounds;
            forging.fire = fire;
            forging.markerMaterial = MarkerMaterial();
        }

        static void SetUp(GameObject ingot)
        {
            if (!ingot.TryGetComponent<Workpiece>(out var work)) work = ingot.AddComponent<Workpiece>();
            work.kind = KindOf(ingot.name);
            var filter = ingot.GetComponentInChildren<MeshFilter>();
            var uvs = filter.sharedMesh.uv;
            if (uvs.Length > 0) work.colourPoint = uvs[0];

            // So the hammer stops on the metal and sounds like it.
            if (!ingot.TryGetComponent<StrikeTarget>(out var target)) target = ingot.AddComponent<StrikeTarget>();
            target.surface = StrikeSurface.Metal;

            PrefabUtility.RecordPrefabInstancePropertyModifications(work);
            PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }

        // Bars are named like PP_Bar_Copper_01.
        static MetalKind KindOf(string bar)
        {
            foreach (MetalKind kind in System.Enum.GetValues(typeof(MetalKind)))
                if (bar.Contains(kind.ToString())) return kind;
            return MetalKind.Iron;
        }

        static Renderer FindAnvil(Vector3 forge)
        {
            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                    if (renderer.name.StartsWith("PP_Anvil") &&
                        Vector3.Distance(renderer.bounds.center, forge) < AroundForge)
                        return renderer;
            return null;
        }

        static Material MarkerMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material) return material;

            material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(material, MaterialPath);
            return material;
        }
    }
}
