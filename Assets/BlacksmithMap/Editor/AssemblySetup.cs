using BlacksmithMap.Forge;
using BlacksmithMap.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // A table with guards and grips, and what is needed to fit them on finished blades.
    // The parts come ready made until they are crafted from wood and metal in the game.
    public static class AssemblySetup
    {
        const string RootName = "AssemblyTable";
        const string ClickPath = "Assets/BlacksmithMap/Audio/wood_1.wav";
        const int PartCount = 8;                // two of each variant
        const float PartSpacing = 0.158f;
        const float TableTop = 0.833f;
        static readonly Vector3 TablePosition = new Vector3(8.1f, 0f, 32.6f);
        const float TableYaw = 45f;

        public static void Apply(GameObject player)
        {
            player.AddComponent<HandCarrier>();
            player.AddComponent<HandPuller>();

            var click = AssetDatabase.LoadAssetAtPath<AudioClip>(ClickPath);
            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var work in root.GetComponentsInChildren<Workpiece>(true))
                {
                    if (!work.TryGetComponent<SwordAssembly>(out var assembly))
                        assembly = work.gameObject.AddComponent<SwordAssembly>();
                    assembly.click = click;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(assembly);
                }

            BuildTable();
        }

        static void BuildTable()
        {
            var old = GameObject.Find(RootName);
            if (old) Object.DestroyImmediate(old);

            var root = new GameObject(RootName).transform;
            root.SetPositionAndRotation(TablePosition, Quaternion.Euler(0f, TableYaw, 0f));

            var table = ImpactSetup.Place("PP_Wooden_Table_01", root, TablePosition, Vector3.one);
            if (table) table.transform.rotation = root.rotation;

            for (int i = 0; i < PartCount; i++)
            {
                float x = (i - (PartCount - 1) * 0.5f) * PartSpacing;
                int variant = i % SwordPartCatalog.Variants;
                SwordPartCatalog.Guard(variant, root, new Vector3(x, TableTop, 0.18f));
                SwordPartCatalog.Grip(variant, root, new Vector3(x, TableTop, -0.16f));
            }
        }
    }
}
