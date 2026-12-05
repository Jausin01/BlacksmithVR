using BlacksmithMap.Forge;
using UnityEditor;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // The guard and grip variants, built from simple shapes.
    // Part space: x across the blade, y its flat side, z towards the tip.
    public static class SwordPartCatalog
    {
        const string Materials = "Assets/BlacksmithMap/Materials";
        public const int Variants = 4;

        static readonly string[] GuardNames = { "Straight", "Curved", "Disc", "Knobbed" };
        static readonly string[] GripNames = { "Leather", "Wheel", "Ringed", "Red wrap" };

        static Material Bronze => LoadOrCreate("PartMetal", new Color(0.55f, 0.45f, 0.28f));
        static Material Steel => LoadOrCreate("PartSteel", new Color(0.45f, 0.47f, 0.5f));
        static Material Leather => LoadOrCreate("PartWood", new Color(0.28f, 0.15f, 0.07f));
        static Material Oak => LoadOrCreate("PartOak", new Color(0.5f, 0.33f, 0.16f));
        static Material Dark => LoadOrCreate("PartDark", new Color(0.09f, 0.07f, 0.06f));
        static Material Red => LoadOrCreate("PartRed", new Color(0.4f, 0.05f, 0.04f));

        // position: on the table top, the part is raised to rest on it.
        public static void Guard(int variant, Transform table, Vector3 position)
        {
            switch (variant)
            {
                case 0: Straight(table, position); break;
                case 1: Curved(table, position); break;
                case 2: Disc(table, position); break;
                default: Knobbed(table, position); break;
            }
        }

        static void Straight(Transform table, Vector3 position)
        {
            var part = Part(0, PartKind.Guard, table, position,
                Vector3.zero, new Vector3(0.15f, 0.036f, 0.026f));
            Cube(part, Vector3.zero, 0f, new Vector3(0.15f, 0.035f, 0.022f), Bronze);
        }

        static void Curved(Transform table, Vector3 position)
        {
            var part = Part(1, PartKind.Guard, table, position,
                new Vector3(0f, 0f, 0.012f), new Vector3(0.17f, 0.036f, 0.05f));
            Cube(part, Vector3.zero, 0f, new Vector3(0.062f, 0.036f, 0.024f), Steel);
            Cube(part, new Vector3(0.054f, 0f, 0.012f), -25f, new Vector3(0.065f, 0.026f, 0.018f), Steel);
            Cube(part, new Vector3(-0.054f, 0f, 0.012f), 25f, new Vector3(0.065f, 0.026f, 0.018f), Steel);
        }

        static void Disc(Transform table, Vector3 position)
        {
            var part = Part(2, PartKind.Guard, table, position,
                Vector3.zero, new Vector3(0.095f, 0.095f, 0.026f));
            Rod(part, 0f, 0.095f, 0.022f, Dark);
            Rod(part, 0f, 0.052f, 0.026f, Bronze);
        }

        static void Knobbed(Transform table, Vector3 position)
        {
            var part = Part(3, PartKind.Guard, table, position,
                Vector3.zero, new Vector3(0.18f, 0.036f, 0.036f));
            Cube(part, Vector3.zero, 0f, new Vector3(0.13f, 0.034f, 0.021f), Steel);
            Ball(part, new Vector3(0.072f, 0f, 0f), Vector3.one * 0.036f, Bronze);
            Ball(part, new Vector3(-0.072f, 0f, 0f), Vector3.one * 0.036f, Bronze);
        }

        // Each grip comes with its pommel, at -z.
        public static SwordPart Grip(int variant, Transform table, Vector3 position)
        {
            var part = Part(variant, PartKind.Grip, table, position,
                new Vector3(0f, 0f, -0.015f), new Vector3(0.052f, 0.044f, 0.15f));
            switch (variant)
            {
                case 0:   // leather and ball
                    Rod(part, 0f, 0.033f, 0.11f, Leather);
                    Ball(part, new Vector3(0f, 0f, -0.062f), Vector3.one * 0.042f, Bronze);
                    break;
                case 1:   // oak and wheel
                    Rod(part, 0f, 0.032f, 0.11f, Oak);
                    Shape(part, PrimitiveType.Cylinder, new Vector3(0f, 0f, -0.07f), Quaternion.identity,
                        new Vector3(0.05f, 0.011f, 0.05f), Steel);
                    break;
                case 2:   // ringed and faceted
                    Rod(part, 0f, 0.031f, 0.11f, Dark);
                    for (int i = -1; i <= 1; i++) Rod(part, i * 0.028f, 0.036f, 0.006f, Steel);
                    Cube(part, new Vector3(0f, 0f, -0.068f), 45f, new Vector3(0.031f, 0.032f, 0.031f), Steel);
                    break;
                default:  // red cloth and drop
                    Rod(part, 0f, 0.033f, 0.11f, Red);
                    Rod(part, -0.054f, 0.038f, 0.008f, Bronze);
                    Ball(part, new Vector3(0f, 0f, -0.07f), new Vector3(0.036f, 0.036f, 0.044f), Bronze);
                    break;
            }
            return part.GetComponent<SwordPart>();
        }

        static Transform Part(int variant, PartKind kind, Transform table, Vector3 position,
            Vector3 centre, Vector3 size)
        {
            string style = (kind == PartKind.Guard ? GuardNames : GripNames)[variant];
            var part = new GameObject($"{kind} {style}");
            part.transform.SetParent(table, false);
            part.transform.localPosition = position + Vector3.up * (size.y * 0.5f - centre.y + 0.001f);

            var box = part.AddComponent<BoxCollider>();
            box.center = centre;
            box.size = size;
            var body = part.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            var sword = part.AddComponent<SwordPart>();
            sword.kind = kind;
            sword.style = style;
            return part.transform;
        }

        static void Cube(Transform parent, Vector3 position, float turn, Vector3 size, Material material) =>
            Shape(parent, PrimitiveType.Cube, position, Quaternion.Euler(0f, turn, 0f), size, material);

        static void Ball(Transform parent, Vector3 position, Vector3 size, Material material) =>
            Shape(parent, PrimitiveType.Sphere, position, Quaternion.identity, size, material);

        // A cylinder along the blade axis.
        static void Rod(Transform parent, float z, float diameter, float length, Material material) =>
            Shape(parent, PrimitiveType.Cylinder, new Vector3(0f, 0f, z), Quaternion.Euler(90f, 0f, 0f),
                new Vector3(diameter, length * 0.5f, diameter), material);

        static void Shape(Transform parent, PrimitiveType type, Vector3 position, Quaternion rotation,
            Vector3 scale, Material material)
        {
            var shape = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(shape.GetComponent<Collider>());   // the part has its own box
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localRotation = rotation;
            shape.transform.localScale = scale;
            shape.GetComponent<Renderer>().sharedMaterial = material;
        }

        static Material LoadOrCreate(string name, Color colour)
        {
            string path = $"{Materials}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;

            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = colour };
            material.SetFloat("_Smoothness", 0.2f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
