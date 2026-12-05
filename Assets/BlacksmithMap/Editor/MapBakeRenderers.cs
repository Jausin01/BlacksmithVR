using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlacksmithMap.Editor
{
    // Decides how each static renderer takes part in the bake.
    // Large surfaces get lightmaps; small props use light probes, which keeps lightmap memory low.
    public static class MapBakeRenderers
    {
        const float LightmapMinSize = 2.5f;   // metres, largest side of the bounds
        const float HugeSize = 40f;           // terrain
        const float HugeScale = 0.5f;
        const float MountainScale = 0.15f;    // far scenery

        public static void Configure(Transform map)
        {
            var needUvs = new HashSet<string>();
            var lightmappedRenderers = new List<MeshRenderer>();

            foreach (var renderer in map.GetComponentsInChildren<MeshRenderer>(true))
            {
                // Ores and the gate change at runtime, so they are not baked.
                var flags = GameObjectUtility.GetStaticEditorFlags(renderer.gameObject);
                if (flags == 0 || !renderer.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh)
                    continue;

                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, flags | StaticEditorFlags.ContributeGI);

                string path = AssetDatabase.GetAssetPath(filter.sharedMesh);
                bool custom = path.EndsWith(".glb");
                // Custom meshes such as the mine ceiling are single sided and must block light from above.
                if (custom) renderer.shadowCastingMode = ShadowCastingMode.TwoSided;

                var size = renderer.bounds.size;
                float largest = Mathf.Max(size.x, size.y, size.z);
                bool lightmapped = largest >= LightmapMinSize && !IsTrack(filter.sharedMesh.name);
                renderer.receiveGI = lightmapped ? ReceiveGI.Lightmaps : ReceiveGI.LightProbes;

                if (lightmapped)
                {
                    bool mountain = filter.sharedMesh.name.Contains("Mountain");
                    renderer.scaleInLightmap = mountain ? MountainScale : largest > HugeSize ? HugeScale : 1f;
                    needUvs.Add(path);
                    lightmappedRenderers.Add(renderer);
                }

                EditorUtility.SetDirty(renderer);
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }

            GenerateLightmapUvs(needUvs);
            UseProbesWithoutUvs(lightmappedRenderers);
        }

        // Sleepers and rails are too thin for lightmap texels and come out blotchy. The ballast stays baked.
        static bool IsTrack(string mesh) => mesh.StartsWith("Trilho_") && !mesh.StartsWith("Trilho_leito");

        // Unity can fail to unwrap a heavy mesh. A lightmap on it would look wrong, so use probes and report it.
        static void UseProbesWithoutUvs(List<MeshRenderer> renderers)
        {
            foreach (var renderer in renderers)
            {
                var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                if (mesh.HasVertexAttribute(VertexAttribute.TexCoord1)) continue;

                renderer.receiveGI = ReceiveGI.LightProbes;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                Debug.LogWarning($"Map: no lightmap UVs on {mesh.name} ({renderer.name}), using light probes.", renderer);
            }
        }

        // Pack meshes share one palette UV, so lightmaps need a second UV set.
        static void GenerateLightmapUvs(HashSet<string> paths)
        {
            int done = 0;
            foreach (var path in paths)
            {
                EditorUtility.DisplayProgressBar("Lightmap UVs", path, (float)done++ / paths.Count);
                var importer = AssetImporter.GetAtPath(path);

                if (importer is ModelImporter model)
                {
                    if (model.generateSecondaryUV) continue;
                    model.generateSecondaryUV = true;
                    model.SaveAndReimport();
                }
                else if (importer)   // glTFast importer for MapCustom.glb
                {
                    var serialized = new SerializedObject(importer);
                    var property = serialized.FindProperty("editorImportSettings.generateSecondaryUVSet");
                    if (property == null || property.boolValue) continue;
                    property.boolValue = true;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    importer.SaveAndReimport();
                }
            }
            EditorUtility.ClearProgressBar();
        }
    }
}
