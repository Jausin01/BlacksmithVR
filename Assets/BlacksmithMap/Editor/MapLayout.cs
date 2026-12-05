using System;
using UnityEditor;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // Mirrors Data/map_layout.json, written by the Blender exporter.
    [Serializable]
    public class MapLayout
    {
        public Piece[] pieces;
        public AssetBounds[] assets;
        public LightRecord[] lights;
        public Disc lake;
        public Gate gate;
        public Gate[] boundaries;   // invisible walls, such as the map exit
        public Spawn spawn;

        public static MapLayout Load(string path)
        {
            var text = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            return text ? JsonUtility.FromJson<MapLayout>(text.text) : null;
        }

        public static Vector3 ToVector(float[] v) => new Vector3(v[0], v[1], v[2]);
        public static Quaternion ToRotation(float[] q) => new Quaternion(q[0], q[1], q[2], q[3]);
    }

    [Serializable]
    public class Piece
    {
        public string asset;
        public float[] position, rotation, scale;
        public string group;   // walk, solid or decor
        public string ore;     // empty when the piece is not an ore node
        public int oreLevel;
        public bool gate, inMine;
    }

    [Serializable] public class AssetBounds { public string asset; public float[] min, max; }

    [Serializable]
    public class LightRecord
    {
        public bool sun, inMine, gate;
        public float[] position, direction, color;
        public float energy;
    }

    [Serializable] public class Disc { public float[] position; public float radius; }
    [Serializable] public class Gate { public float[] position; public float yaw, width; }
    [Serializable] public class Spawn { public float[] position; public float yaw; }
}
