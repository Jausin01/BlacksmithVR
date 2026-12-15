using TMPro;
using UnityEngine;

namespace BlacksmithMap.Days
{
    // The "Saving..." mark of the sleep screen: a small animated pixel picture and a label, at the bottom right
    // of the view. There are four pictures (anvil, sword, bed, flame); one is chosen by chance each time, never the
    // same twice in a row. They are painted in code on a 16x16 texture, so there is no art to import.
    public class SavingIcon : MonoBehaviour
    {
        const int Size = 16;
        const float FramesPerSecond = 15f;

        // Where it sits, in front of the eyes (metres, in the space of the sleep screen).
        const float Depth = 0.30f, CornerX = 0.17f, CornerY = -0.12f, IconSize = 0.07f, LabelWidth = 0.3f;

        static readonly Color32 Clear = new Color32(0, 0, 0, 0);

        delegate void Painter(Pixels pixels, float t);
        static readonly Painter[] Styles = { PaintAnvil, PaintSword, PaintBed, PaintFlame };
        static int last = -1;

        Texture2D texture;
        Pixels pixels;
        TMP_Text label;
        Painter painter;
        float shownAt, nextDraw;

        // Builds the mark under the sleep screen. It starts hidden. The look of its quad is copied from the fade,
        // which is known to draw over everything in front of the eyes.
        public static SavingIcon Create(Transform parent, Renderer fade, TMP_Text message)
        {
            var root = new GameObject("Saving");
            root.transform.SetParent(parent, false);
            var icon = root.AddComponent<SavingIcon>();

            icon.texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            icon.pixels = new Pixels(Size);

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(quad.GetComponent<Collider>());
            quad.name = "Picture";
            quad.transform.SetParent(root.transform, false);
            quad.transform.localPosition = new Vector3(CornerX, CornerY, Depth);
            quad.transform.localScale = Vector3.one * IconSize;

            var material = new Material(fade.sharedMaterial);
            material.SetTexture("_BaseMap", icon.texture);
            material.SetColor("_BaseColor", Color.white);
            material.renderQueue = fade.sharedMaterial.renderQueue + 1;
            quad.GetComponent<Renderer>().sharedMaterial = material;

            var text = new GameObject("Label").AddComponent<TextMeshPro>();
            text.transform.SetParent(root.transform, false);
            text.rectTransform.sizeDelta = new Vector2(LabelWidth, 0.08f);
            text.rectTransform.localPosition = new Vector3(CornerX - IconSize * 0.5f - 0.02f - LabelWidth * 0.5f, CornerY, Depth);
            if (message) text.font = message.font;
            text.fontSize = 0.14f;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.MidlineRight;
            text.color = new Color(0.96f, 0.94f, 0.88f);
            text.fontMaterial.renderQueue = fade.sharedMaterial.renderQueue + 2;
            icon.label = text;

            root.SetActive(false);
            return icon;
        }

        public void Show()
        {
            int pick;
            do pick = Random.Range(0, Styles.Length); while (pick == last && Styles.Length > 1);
            last = pick;
            painter = Styles[pick];

            shownAt = Time.unscaledTime;
            nextDraw = 0f;
            gameObject.SetActive(true);
            Draw();
        }

        public void Hide() => gameObject.SetActive(false);

        void Update()
        {
            if (Time.unscaledTime >= nextDraw) Draw();
        }

        void Draw()
        {
            nextDraw = Time.unscaledTime + 1f / FramesPerSecond;
            float t = Time.unscaledTime - shownAt;

            pixels.Fill(Clear);
            painter(pixels, t);
            texture.SetPixels32(pixels.Colours);
            texture.Apply(false);

            label.text = "Saving" + new string('.', Mathf.FloorToInt(t * 2f) % 4);
        }

        void OnDestroy()
        {
            if (texture) Destroy(texture);
        }

        // ---- A 16x16 canvas. y counts from the top, like the pictures were drawn.

        class Pixels
        {
            public readonly Color32[] Colours;
            readonly int size;

            public Pixels(int size)
            {
                this.size = size;
                Colours = new Color32[size * size];
            }

            public void Fill(Color32 colour)
            {
                for (int i = 0; i < Colours.Length; i++) Colours[i] = colour;
            }

            public void Dot(int x, int y, Color32 colour)
            {
                if (x < 0 || y < 0 || x >= size || y >= size) return;
                Colours[(size - 1 - y) * size + x] = colour;
            }

            public Color32 At(int x, int y) => Colours[(size - 1 - y) * size + x];

            public void Box(int x, int y, int width, int height, Color32 colour)
            {
                for (int j = 0; j < height; j++)
                    for (int i = 0; i < width; i++) Dot(x + i, y + j, colour);
            }
        }

        static Color32 Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        static readonly Color32 Steel = Hex(0xa9b4c2), SteelHigh = Hex(0xe4ecf5), SteelDark = Hex(0x5a6472);
        static readonly Color32 Iron = Hex(0x3b3b46), IronMid = Hex(0x5b5b69), IronHigh = Hex(0x8a8a9a);
        static readonly Color32 Wood = Hex(0x8a5a2b), WoodDark = Hex(0x5e3b18), Gold = Hex(0xe0a82e), GoldDark = Hex(0xa8741a);
        static readonly Color32 Red = Hex(0xb8322c), RedHigh = Hex(0xd9534b), RedDark = Hex(0x7d201d), White = Hex(0xefe9dc);
        static readonly Color32 Spark = Hex(0xffd45a), Orange = Hex(0xff8a1f), Flame = Hex(0xe8431b), Ember = Hex(0xffeaa0);
        static readonly Color32 Coal = Hex(0x2a2522), Blue = Hex(0x7aa7ff), PaleBlue = Hex(0xcfe0ff);

        // 1. The hammer falls on the anvil and sparks fly.
        static void PaintAnvil(Pixels p, float t)
        {
            bool hit = t % 1f > 0.5f;
            p.Box(4, 13, 8, 2, Iron); p.Box(5, 12, 6, 1, IronMid);
            p.Box(6, 9, 4, 3, IronMid); p.Box(7, 9, 1, 3, IronHigh);
            p.Box(2, 6, 12, 3, Iron); p.Box(2, 6, 12, 1, IronHigh);
            p.Box(0, 7, 2, 1, IronMid);

            // The head stands on its end: the face, the flat end, is what hits the anvil. The handle goes out sideways.
            if (!hit)
            {
                Head(p, 1);
                int[,] handle = { { 7, 2 }, { 8, 2 }, { 9, 1 }, { 10, 1 }, { 11, 0 }, { 12, 0 } };
                for (int i = 0; i < handle.GetLength(0); i++) p.Dot(handle[i, 0], handle[i, 1], Wood);
            }
            else
            {
                Head(p, 2);
                p.Box(7, 3, 6, 1, Wood); p.Dot(13, 3, WoodDark);
                int[,] sparks = { { 4, 5 }, { 3, 3 }, { 8, 5 }, { 9, 4 }, { 2, 5 }, { 10, 5 } };
                for (int i = 0; i < sparks.GetLength(0); i++) p.Dot(sparks[i, 0], sparks[i, 1], i % 2 == 1 ? Orange : Spark);
            }
        }

        // The head of the hammer, 4 pixels tall, with its lit face at the bottom.
        static void Head(Pixels p, int top)
        {
            p.Box(5, top, 2, 4, Steel); p.Box(5, top, 1, 4, SteelHigh); p.Box(6, top, 1, 4, SteelDark);
            p.Box(5, top + 3, 2, 1, SteelHigh);
        }

        // 2. A sword that turns on itself, like an item in Minecraft.
        static void PaintSword(Pixels p, float t)
        {
            var blade = new Pixels(Size);
            for (int i = 0; i < 9; i++)
            {
                blade.Dot(13 - i, 2 + i, SteelHigh); blade.Dot(12 - i, 2 + i, Steel); blade.Dot(13 - i, 3 + i, SteelDark);
            }
            blade.Dot(14, 1, SteelHigh);
            for (int i = 0; i < 5; i++) blade.Dot(2 + i, 9 + i, Gold);
            blade.Dot(2, 9, GoldDark); blade.Dot(6, 13, GoldDark);
            blade.Dot(3, 12, Wood); blade.Dot(2, 13, WoodDark); blade.Dot(1, 14, Gold);

            int width = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(Mathf.Cos(t * 2.4f)) * Size));
            int left = 8 - width / 2, bob = Mathf.RoundToInt(Mathf.Sin(t * 4f));
            for (int x = 0; x < width; x++)
            {
                int source = Mathf.Min(Size - 1, x * Size / width);
                for (int y = 0; y < Size; y++)
                {
                    var colour = blade.At(source, y);
                    if (colour.a > 0) p.Dot(left + x, y + bob, colour);
                }
            }
        }

        // 3. A bed, with Zs rising from it.
        static void PaintBed(Pixels p, float t)
        {
            p.Box(1, 11, 14, 2, WoodDark); p.Box(1, 8, 2, 7, Wood); p.Box(13, 10, 2, 5, Wood);
            p.Box(3, 9, 10, 3, Red); p.Box(3, 9, 10, 1, RedHigh); p.Box(3, 11, 10, 1, RedDark);
            p.Box(3, 8, 3, 2, White);

            for (int i = 0; i < 3; i++)
            {
                float rise = (t * 0.6f + i / 3f) % 1f;
                int x = 7 + Mathf.RoundToInt(rise * 5f) + i, y = Mathf.RoundToInt(7f - rise * 8f);
                if (y < 0) continue;
                var colour = i == 0 ? Blue : PaleBlue;
                p.Box(x, y, 3, 1, colour); p.Dot(x + 2, y + 1, colour); p.Dot(x + 1, y + 2, colour); p.Box(x, y + 3, 3, 1, colour);
            }
        }

        // 4. A small forge fire on coals.
        static void PaintFlame(Pixels p, float t)
        {
            int step = Mathf.FloorToInt(t * 8f);
            p.Box(2, 13, 12, 2, Coal);
            int[] glowX = { 3, 6, 9, 12 };
            for (int i = 0; i < glowX.Length; i++) p.Dot(glowX[i], 13, (Mathf.FloorToInt(t * 6f) + i) % 2 == 1 ? Orange : Flame);

            int[] heights = { 3, 5, 7, 8, 7, 6, 4 };
            for (int i = 0; i < heights.Length; i++)
            {
                int h = heights[i] + (step * 7 + i * 3) % 3 - 1;
                int x = 4 + i, top = 13 - h;
                p.Box(x, top, 1, h, Flame);
                p.Box(x, top + Mathf.FloorToInt(h * 0.35f), 1, Mathf.CeilToInt(h * 0.65f), Orange);
                if (i >= 2 && i <= 4) p.Box(x, top + Mathf.FloorToInt(h * 0.6f), 1, Mathf.CeilToInt(h * 0.4f), Spark);
            }
            p.Box(7, 11, 2, 2, Ember);
            if (step % 3 == 0) p.Dot(5 + step % 5, 3 + step % 4, Spark);
        }
    }
}
