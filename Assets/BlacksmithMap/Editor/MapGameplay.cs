using UnityEditor;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Gameplay objects: ore nodes, gem room gate, boundaries, lake blocker and the XR rig.
    public static class MapGameplay
    {
        const string RigPath = "Assets/VRTemplateAssets/Prefabs/Setup/Complete XR Origin Set Up Variant.prefab";
        const float GateHeight = 5f;       // tall enough to stop the teleport arc
        const float LakeHeight = 5f;

        public static void AddOre(GameObject target, Piece piece)
        {
            target.AddComponent<OreNode>().Configure(ParseOre(piece.ore), piece.oreLevel);
        }

        static OreType ParseOre(string name)
        {
            switch (name)
            {
                case "cobre": return OreType.Copper;
                case "prata": return OreType.Silver;
                case "ouro": return OreType.Gold;
                case "rubi": return OreType.Ruby;
                case "azul": return OreType.Sapphire;
                case "cobalto": return OreType.Cobalt;
                case "jade": return OreType.Jade;
                default: return OreType.Iron;
            }
        }

        // The fence, lamp and light are parented here, so one SetActive opens the room.
        public static Transform CreateGate(Gate gate, Transform parent)
        {
            var root = new GameObject("GemRoomGate");
            root.transform.SetParent(parent);
            root.AddComponent<RankGate>();

            CreateWall("Blocker", gate, root.transform);
            return root.transform;
        }

        // Invisible wall along a fence, so neither walking nor the teleport arc gets past it.
        public static void CreateWall(string name, Gate line, Transform parent)
        {
            var wall = new GameObject(name);
            wall.transform.SetParent(parent);
            wall.transform.SetPositionAndRotation(
                MapLayout.ToVector(line.position) + Vector3.up * (GateHeight * 0.5f),
                Quaternion.Euler(0f, line.yaw, 0f));
            wall.AddComponent<BoxCollider>().size = new Vector3(line.width, GateHeight, 0.3f);
        }

        // Invisible cylinder that keeps the player out of the water.
        public static void CreateLakeBlocker(Disc lake, Transform parent)
        {
            var cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cylinder.name = "LakeBlocker";
            cylinder.transform.SetParent(parent);
            cylinder.transform.position = MapLayout.ToVector(lake.position) + Vector3.up * (LakeHeight * 0.5f);
            cylinder.transform.localScale = new Vector3(lake.radius * 2f, LakeHeight * 0.5f, lake.radius * 2f);

            var mesh = cylinder.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(cylinder.GetComponent<Collider>());
            Object.DestroyImmediate(cylinder.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(cylinder.GetComponent<MeshFilter>());

            var collider = cylinder.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            collider.convex = true;
        }

        public static void PlaceRig(Spawn spawn)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RigPath);
            if (!prefab)
            {
                Debug.LogWarning($"Map: XR rig not found, add one by hand: {RigPath}");
                return;
            }

            var rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            rig.transform.SetPositionAndRotation(
                MapLayout.ToVector(spawn.position), Quaternion.Euler(0f, spawn.yaw, 0f));
        }
    }
}
