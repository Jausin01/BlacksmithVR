using BlacksmithMap.Guide;
using BlacksmithMap.Impact;
using BlacksmithMap.Progress;
using UnityEngine;

namespace BlacksmithMap.Forge
{
    // Hammering on the anvil. A marker shows where to hit and pulses with the beat.
    // Any hammer blow on hot metal shapes it; aim and rhythm decide the quality.
    public class AnvilForging : MonoBehaviour
    {
        [SerializeField] float tooColdScore = 0.7f, tooHotScore = 0.8f, damagedScore = 0.5f;   // outside the ideal range
        [SerializeField] float slowBeat = 1.1f, fastBeat = 0.85f;         // times the metal's beat, cold to hot
        [SerializeField] float slowShaping = 0.9f, fastShaping = 1.25f;   // hotter metal moves more
        [SerializeField] float perfectTime = 0.13f, goodTime = 0.27f;
        [SerializeField] float perfectAim = 0.05f, goodAim = 0.1f;
        [SerializeField] float onPiece = 0.06f;                           // a blow this close to the metal counts
        [SerializeField] float feedbackTime = 0.7f;
        [SerializeField] float resultTime = 8f;
        [SerializeField] float[] spots = { -0.32f, 0f, 0.32f };   // along the piece, as fractions of its length

        [Tooltip("Place a BoxCollider (Is Trigger) over the top of the anvil.")]
        [SerializeField] BoxCollider area;
        [Tooltip("The patterns the A button goes through, in order.")]
        public ForgePattern[] patterns = new ForgePattern[0];
        public ForgeFire fire;
        public Material markerMaterial;


        HitMarker marker;
        ForgeReadout readout;
        PatternPicker picker;
        Workpiece piece;              // the one on the anvil
        int spot = 1;
        float phase, feedbackUntil;
        string feedback;
        Color feedbackColour;

        void Awake()
        {
            if (markerMaterial) marker = new HitMarker(transform, markerMaterial);
            readout = new ForgeReadout(transform);
            picker = new PatternPicker(markerMaterial, patterns);
        }

        // What the pattern panel talks to.
        public Crafting.IPatternChooser Chooser => picker;

        void OnDestroy() => picker?.Dispose();

        void OnEnable() => StrikeTarget.AnyStruck += OnStrike;
        void OnDisable() => StrikeTarget.AnyStruck -= OnStrike;

        void Update()
        {
            Workpiece found = null;
            Workpiece other = null;     // in the coals, in the hand or just finished
            foreach (var ingot in Ingot.All)
            {
                if (!ingot.TryGetComponent<Workpiece>(out var work)) continue;

                bool onAnvil = IsOnAnvil(ingot.Bounds);
                ingot.SetSolid(onAnvil);
                if (onAnvil) found = work;
                else if (WorthReading(work)) other = work;
            }

            if (found != piece)
            {
                piece = found;
                phase = 0f;
            }
            // Accumulated, so a change of pace never makes the ring jump.
            if (piece) phase = Mathf.Repeat(phase + Time.deltaTime / Period, 1f);

            picker.Tick(piece);
            ShowMarker();
            ShowText(piece ? piece : other);
        }

        bool IsOnAnvil(Bounds metal)
        {
            var top = area.bounds;
            return Mathf.Abs(metal.center.x - top.center.x) < top.extents.x + 0.05f &&
                   Mathf.Abs(metal.center.z - top.center.z) < top.extents.z + 0.05f &&
                   metal.min.y > top.max.y - 0.09f && metal.min.y < top.max.y + 0.1f;
        }

        bool WorthReading(Workpiece work)
        {
            if (work.IsFinished) return work.Ingot.IsHeld || Time.time - work.FinishedAt < resultTime;
            if (work.Celsius < 200f) return false;
            return work.Ingot.IsHeld || (fire && fire.Covers(work.Ingot.Bounds.center));
        }

        bool Workable => piece && !piece.IsShaped && piece.Celsius >= piece.Metal.WorkableFrom;

        // 0 at the bottom of the ideal range, 1 at the top.
        float HeatLevel => Mathf.InverseLerp(piece.Metal.idealFrom, piece.Metal.idealTo, piece.Celsius);

        // Seconds between blows: depends on the metal and gets faster with the heat.
        float Period => piece.Metal.beat * Mathf.Lerp(slowBeat, fastBeat, HeatLevel);

        // Seconds to the nearest beat.
        float TimingError => Mathf.Min(phase, 1f - phase) * Period;

        // Fast rhythms get proportionally tighter windows, so they are not easier.
        // A better hammer widens every window (see ToolTier.power).
        static float Slack => ToolProgress.PowerOf(ToolKind.Hammer);

        float PerfectWindow => Mathf.Min(perfectTime, Period * 0.15f) * Slack;
        float GoodWindow => Mathf.Min(goodTime, Period * 0.3f) * Slack;

        void ShowMarker()
        {
            if (marker == null) return;
            if (!Workable)
            {
                marker.Hide();
                return;
            }

            var bounds = piece.Ingot.Bounds;
            var position = bounds.center + piece.Ingot.Spine * spots[spot];
            position.y = bounds.max.y + 0.004f;

            var colour = Time.time < feedbackUntil ? feedbackColour
                : TimingError < PerfectWindow ? Color.white : new Color(1f, 0.85f, 0.5f);
            marker.Show(position, phase, colour);
        }

        void OnStrike(StrikeSurface surface, Strike strike)
        {
            if (!piece || strike.tool != ToolKind.Hammer || piece.IsShaped) return;
            if (piece.Ingot.Bounds.SqrDistance(strike.point) > onPiece * onPiece) return;

            var metal = piece.Metal;
            if (piece.Celsius < metal.WorkableFrom)
            {
                Feedback("Too cold", new Color(0.6f, 0.75f, 1f));
                return;
            }

            float aim = 0.25f;
            if (marker != null)
            {
                Vector3 off = strike.point - marker.Position;
                off.y = 0f;
                aim = Grade(off.magnitude, perfectAim * Slack, goodAim * Slack);
            }
            float timing = Grade(TimingError, PerfectWindow, GoodWindow);
            float score = (aim + timing) * 0.5f;

            Judge(score);
            // A better hammer also takes less off the score for working the metal at the wrong heat.
            float relief = Mathf.Clamp01((Slack - 1f) * 0.5f);
            if (piece.Celsius < metal.idealFrom) score *= Mathf.Lerp(tooColdScore, 1f, relief);
            else if (piece.Overheating) score *= damagedScore;
            else if (piece.Celsius > metal.idealTo) score *= Mathf.Lerp(tooHotScore, 1f, relief);

            float shaping = Mathf.Lerp(slowShaping, fastShaping, HeatLevel);
            piece.Work(1f / piece.Style.Hits * Mathf.Lerp(0.7f, 1.2f, strike.power) * shaping, score);
            TutorialSignals.Raise(TutorialEvent.Hammered);
            spot = (spot + Random.Range(1, spots.Length)) % spots.Length;   // never the same twice
        }

        static float Grade(float error, float perfect, float good) =>
            error <= perfect ? 1f : error <= good ? 0.65f : 0.25f;

        void Judge(float score)
        {
            if (score >= 0.9f) Feedback("Perfect!", new Color(0.4f, 1f, 0.4f));
            else if (score >= 0.6f) Feedback("Good", new Color(1f, 0.9f, 0.3f));
            else Feedback("Miss", new Color(1f, 0.45f, 0.35f));
        }

        void Feedback(string text, Color colour)
        {
            feedback = text;
            feedbackColour = colour;
            feedbackUntil = Time.time + feedbackTime;
        }

        // Green inside the ideal range, blue below it, orange above and red when it spoils.
        static string Temperature(Workpiece shown)
        {
            var metal = shown.Metal;
            float celsius = shown.Celsius;
            string colour = celsius < metal.idealFrom ? "#9FC4FF"
                : celsius <= metal.idealTo ? "#6CFF6C"
                : shown.Overheating ? "#FF5040" : "#FFB040";
            return $"<color={colour}>{Mathf.RoundToInt(celsius / 10f) * 10} \u00B0C</color>";
        }

        // The "blacksmith vision": temperature, progress and result.
        void ShowText(Workpiece shown)
        {
            if (!shown)
            {
                readout.Hide();
                return;
            }

            string text;
            var metal = shown.Metal;
            if (shown.IsFinished)
            {
                string made = shown.HasGrip ? shown.Style.Weapon : shown.Style.Kind;
                text = $"{shown.Rarity} {metal.name} {made}\n{shown.Style.Name} pattern";
                if (shown.IsMasterwork) text = "Masterwork!\n" + text;
                if (shown.Gem) text += $"\nSet with {shown.Gem.displayName}";
            }
            else
            {
                text = $"{metal.name}  {metal.idealFrom:0}-{metal.idealTo:0} \u00B0C\n{Temperature(shown)}";
                if (shown.IsShaped) text = "Shaped - quench it\n" + text;
                else if (shown.Progress > 0f) text = $"Shape {Mathf.FloorToInt(shown.Progress * 100f)}%\n" + text;
                if (shown.Overheating) text = "<color=#FF5040>Overheating!</color>\n" + text;
                if (picker.IsChoosingFor(shown)) text = $"{shown.Style.Name} {shown.Style.Kind}  (A to change)\n" + text;
            }
            if (shown == piece && Time.time < feedbackUntil) text = feedback + "\n" + text;

            var bounds = shown.Ingot.Bounds;
            readout.Show(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z), text);
        }
    }
}
