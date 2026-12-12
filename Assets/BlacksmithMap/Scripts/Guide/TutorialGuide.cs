using System.Collections.Generic;
using BlacksmithMap.Player;
using BlacksmithMap.Style;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlacksmithMap.Guide
{
    // The tutorial of a new game: one step at a time in a panel that floats in front of the player and
    // follows the head slowly. A step is done when the player does what it says. A step whose action was
    // already done is passed at once. Holding both grips for two seconds skips the whole tutorial.
    public class TutorialGuide : MonoBehaviour
    {
        struct Step
        {
            public string text;
            public TutorialEvent? until;   // none: it just stays for a few seconds
            public float seconds;

            public Step(string text, TutorialEvent until) { this.text = text; this.until = until; seconds = 0f; }
            public Step(string text, float seconds) { this.text = text; until = null; this.seconds = seconds; }
        }

        static readonly Step[] Steps =
        {
            new Step("Welcome to the forge!\nFollow these steps to make your first sword.", 7f),
            new Step("Take the <b>pickaxe</b> from your belt and break an ore rock in the cave.", TutorialEvent.OreMined),
            new Step("Pick up the ore and let go of it: it goes into your <b>bag</b>.", TutorialEvent.Stored),
            new Step("Take the <b>axe</b> from your belt and chop down a tree for logs.", TutorialEvent.TreeFelled),
            new Step("Take ore out of your bag and drop it on the <b>smelter</b>. Enough ore melts into a bar.", TutorialEvent.BarPoured),
            new Step("Hold the bar with the <b>tongs</b> in the forge fire until it glows. Squeeze the bellows to heat it faster. Then hammer it on the anvil, on the marked spot.", TutorialEvent.Hammered),
            new Step("Keep hammering the marker with good timing until the blade is shaped.", TutorialEvent.BladeFinished),
            new Step("Cool the finished blade in the <b>water tub</b>.", TutorialEvent.Quenched),
            new Step("Fit a <b>guard</b> on the end of the blade. Forge one, or take one from the table.", TutorialEvent.GuardFitted),
            new Step("Now fit a <b>grip</b> over the tang. Carve one from a log at the stump, or take one from the table.", TutorialEvent.GripFitted),
            new Step("Take a <b>request</b> from the board.", TutorialEvent.OrderTaken),
            new Step("Put a sword that fits the request in the <b>delivery box</b>.", TutorialEvent.Delivered),
            new Step("Go to <b>bed</b> and sleep: a new day starts and your coins arrive.", TutorialEvent.Slept),
            new Step("Spend your coins on a better tool in the <b>shop</b>.", TutorialEvent.ToolBought),
            new Step("That is all. Good luck, blacksmith!", 6f),
        };

        const float Distance = 1.1f, Drop = 0.3f;
        const float SkipHold = 2f;
        const float Follow = 1.5f;   // how quickly the panel catches up with where you look

        static TutorialGuide instance;

        readonly HashSet<TutorialEvent> seen = new HashSet<TutorialEvent>();
        TMP_Text title, body;
        int index = -1;
        float stepStart, skipHeld, yaw, height;
        bool placed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear() => instance = null;

        public static void Begin()
        {
            if (instance) return;
            instance = new GameObject("TutorialGuide").AddComponent<TutorialGuide>();
        }

        void OnEnable() => TutorialSignals.Raised += OnSignal;
        void OnDisable() => TutorialSignals.Raised -= OnSignal;
        void OnDestroy() { if (instance == this) instance = null; }

        void OnSignal(TutorialEvent what) => seen.Add(what);

        void Start()
        {
            BuildPanel();
            Next(false);
        }

        void Update()
        {
            if (index < 0) return;

            // Both grips held: skip.
            skipHeld = BothGripping() ? skipHeld + Time.unscaledDeltaTime : 0f;
            if (skipHeld >= SkipHold) { Destroy(gameObject); return; }

            var step = Steps[index];
            bool done = step.until.HasValue ? seen.Contains(step.until.Value) : Time.time >= stepStart + step.seconds;
            if (done) Next(step.until.HasValue && Time.time > stepStart + 0.5f);   // a sound only for what was just done

            Place();
        }

        static bool BothGripping()
        {
            if (PlayerHand.All.Count < 2) return false;
            foreach (var hand in PlayerHand.All)
                if (!hand.Gripping) return false;
            return true;
        }

        void Next(bool sound)
        {
            if (sound) UiSounds.Purchase();
            index++;
            stepStart = Time.time;
            if (index >= Steps.Length) { Destroy(gameObject); return; }

            title.text = index == 0 || index == Steps.Length - 1 ? "Tutorial" : $"Tutorial  {index}/{Steps.Length - 2}";
            body.text = Steps[index].text;
        }

        // ---- The panel

        void BuildPanel()
        {
            var style = UiStyle.Current;

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = Camera.main;
            var rect = canvas.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(760f, 300f);
            rect.localScale = Vector3.one * 0.001f;

            var back = new GameObject("Back", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            back.transform.SetParent(transform, false);
            Stretch(back.rectTransform);
            var plate = style.panel;
            plate.a = Mathf.Max(plate.a, 0.6f);   // the menus may have no plate: this one needs it to be read
            back.color = plate;
            back.raycastTarget = false;
            var edge = back.gameObject.AddComponent<Outline>();
            edge.effectColor = style.edge;
            edge.effectDistance = new Vector2(2f, -2f);

            title = Label("Title", new Vector2(0f, 0.8f), new Vector2(1f, 1f), 30, TextAlignmentOptions.Left, style, 0.8f);
            body = Label("Body", new Vector2(0f, 0.2f), new Vector2(1f, 0.8f), 38, TextAlignmentOptions.TopLeft, style, 1f);
            var hint = Label("Hint", new Vector2(0f, 0f), new Vector2(1f, 0.2f), 26, TextAlignmentOptions.BottomRight, style, 0.6f);
            hint.text = "Hold both grips to skip";
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        TMP_Text Label(string name, Vector2 min, Vector2 max, float size, TextAlignmentOptions alignment,
            UiStyle style, float alpha)
        {
            var label = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            label.transform.SetParent(transform, false);
            label.rectTransform.anchorMin = min;
            label.rectTransform.anchorMax = max;
            label.rectTransform.offsetMin = new Vector2(28f, 14f);
            label.rectTransform.offsetMax = new Vector2(-28f, -14f);
            if (style.font) label.font = style.font;
            label.fontSize = size;
            label.fontStyle = FontStyles.Bold;
            label.alignment = alignment;
            label.color = new Color(style.text.r, style.text.g, style.text.b, alpha);
            label.raycastTarget = false;
            return label;
        }

        // In front of the player, a little low. It turns after the head, a moment later.
        void Place()
        {
            var head = Camera.main ? Camera.main.transform : null;
            if (!head) return;

            float k = 1f - Mathf.Exp(-Follow * Time.deltaTime);
            if (!placed) { yaw = head.eulerAngles.y; height = head.position.y; placed = true; k = 1f; }
            yaw = Mathf.LerpAngle(yaw, head.eulerAngles.y, k);
            height = Mathf.Lerp(height, head.position.y, k);

            var facing = Quaternion.Euler(0f, yaw, 0f);
            var position = new Vector3(head.position.x, height - Drop, head.position.z) + facing * Vector3.forward * Distance;
            transform.SetPositionAndRotation(position, facing);
        }
    }
}
