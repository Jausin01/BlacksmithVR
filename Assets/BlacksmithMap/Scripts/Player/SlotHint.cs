using System.Collections.Generic;
using UnityEngine;

namespace BlacksmithMap.Player
{
    // A faint white dot on the tool slot the player is looking at. There is only one dot,
    // so only one slot is ever marked. Empty slots are not marked.
    public class SlotHint : MonoBehaviour
    {
        const float Size = 0.035f;
        const float ViewAngle = 45f;      // from the centre of the view
        const float SwitchMargin = 8f;    // another slot must be this much more centred
        const float FadeTime = 0.15f;

        struct Spot
        {
            public Transform point;
            public BeltTool tool;
        }

        readonly List<Spot> spots = new List<Spot>();
        MeshRenderer view;
        Material material;
        Color color;
        int shown = -1;
        float fade;

        public static SlotHint Create(Material source, Transform parent)
        {
            var root = new GameObject("SlotHint");
            root.transform.SetParent(parent, false);
            root.transform.localScale = Vector3.one * Size;
            root.AddComponent<MeshFilter>().sharedMesh = Quad();

            var hint = root.AddComponent<SlotHint>();
            hint.material = new Material(source);   // a copy, so fading does not edit the asset
            hint.color = source.color;
            hint.view = root.AddComponent<MeshRenderer>();
            hint.view.sharedMaterial = hint.material;
            hint.view.enabled = false;
            return hint;
        }

        public void Add(Transform point, BeltTool tool) => spots.Add(new Spot { point = point, tool = tool });

        // Fades out before moving, so the dot never jumps across the view.
        public void Refresh(Transform head)
        {
            int wanted = Choose(head);
            if (fade <= 0f) shown = wanted;

            float target = shown >= 0 && shown == wanted ? 1f : 0f;
            fade = Mathf.MoveTowards(fade, target, Time.deltaTime / FadeTime);

            view.enabled = fade > 0f && shown >= 0;
            if (!view.enabled) return;

            transform.position = spots[shown].point.position;
            transform.rotation = Quaternion.LookRotation(transform.position - head.position);
            material.color = new Color(color.r, color.g, color.b, color.a * fade);
        }

        // The occupied slot closest to the centre of the view, or -1.
        int Choose(Transform head)
        {
            int best = -1;
            float bestAngle = ViewAngle;
            for (int i = 0; i < spots.Count; i++)
            {
                if (!spots[i].tool.IsStowed) continue;

                float angle = Vector3.Angle(head.forward, spots[i].point.position - head.position);
                if (i == shown) angle -= SwitchMargin;
                if (angle >= bestAngle) continue;

                best = i;
                bestAngle = angle;
            }
            return best;
        }

        static Mesh Quad()
        {
            var mesh = new Mesh { name = "HintQuad" };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f), new Vector3(-0.5f, 0.5f),
                new Vector3(0.5f, 0.5f), new Vector3(0.5f, -0.5f)
            };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            return mesh;
        }

        void OnDestroy()
        {
            if (material) Destroy(material);
        }
    }
}
