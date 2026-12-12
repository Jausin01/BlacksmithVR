using BlacksmithMap.Guide;

using BlacksmithMap.Collect;
using UnityEngine;

namespace BlacksmithMap.Forge
{
    public enum Rarity { Common, Uncommon, Rare, Epic, Legendary }

    // The crafting state of one ingot: how far it is shaped, how well, and the final rarity.
    [RequireComponent(typeof(Ingot), typeof(MetalHeat), typeof(BoxCollider))]
    public class Workpiece : MonoBehaviour
    {
        [SerializeField] float coldQuench = 0.8f;      // quality multiplier when quenched too cold to harden
        [SerializeField] float damagePerSecond = 0.03f, maxDamage = 0.4f;
        [SerializeField] float luckFrom = 0.74f, luckChance = 0.1f;   // good work may turn out a masterwork
        [Tooltip("Quality needed for Uncommon, Rare, Epic and Legendary.")]
        [SerializeField] float[] rarityFrom = { 0.45f, 0.6f, 0.74f, 0.87f };

        public Vector2 colourPoint;   // read from the model in the editor
        public MetalDefinition metal;
        [Tooltip("The pattern used until the anvil picks another.")]
        public ForgePattern defaultStyle;

        ForgedShape shape;
        ForgePattern style;
        MetalHeat heat;
        float progress, scoreSum, damage;
        int hits;

        public Ingot Ingot { get; private set; }
        public MetalDefinition Metal => metal;
        public bool Overheating => !IsFinished && Celsius > Metal.damagedAbove;
        public bool IsMasterwork { get; private set; }
        public float Celsius => heat.Celsius;
        public float Progress => progress;
        public bool IsShaped => progress >= 1f;
        public bool IsFinished { get; private set; }
        Rarity baseRarity;
        public ItemDefinition Gem { get; set; }   // set into the pommel of a finished sword
        // The quality of the work, raised by the gem when there is one.
        public Rarity Rarity => (Rarity)Mathf.Min((int)Rarity.Legendary, (int)baseRarity + (Gem ? Gem.rarityBoost : 0));
        public float GemPayBonus => Gem ? Gem.payBonus : 0f;
        public ForgePattern Style { get => style ? style : defaultStyle; set => style = value; }   // fixed by the first blow
        public float FinishedAt { get; private set; }
        public bool HasGuard { get; set; }
        public bool HasGrip { get; set; }     // the last part: with it the sword is complete

        // What the save needs to put a part back on a sword: loose parts by their style, forged guards by
        // metal and pattern and the place they have on the sword.
        [System.Serializable]
        public class PartRecord
        {
            public bool forged;
            public int kind;           // PartKind
            public string style;       // a loose part's style, or the pattern of a forged guard
            public string wood;        // what a grip was carved from
            public string metal;       // the metal of a forged guard
            public Vector3 position, scale = Vector3.one;
            public Quaternion rotation = Quaternion.identity;
        }

        [System.Serializable]
        public class State
        {
            public string pattern;     // empty while the bar is untouched
            public float progress, scoreSum, damage, celsius;
            public int hits, rarity;
            public bool finished, masterwork, hasGuard, hasGrip;
            public string gem;
            public PartRecord guard, grip;
        }

        public PartRecord GuardRecord { get; set; }
        public PartRecord GripRecord { get; set; }

        public State Capture() => new State
        {
            pattern = progress > 0f ? Style.name : "",
            progress = progress, scoreSum = scoreSum, damage = damage, hits = hits, celsius = Celsius,
            rarity = (int)baseRarity, finished = IsFinished, masterwork = IsMasterwork,
            hasGuard = HasGuard, hasGrip = HasGrip, gem = Gem ? Gem.name : "",
            guard = GuardRecord, grip = GripRecord
        };

        // On a fresh bar of the right metal: shapes it as far as it was and gives it its result.
        public void Restore(State state, ForgePattern pattern)
        {
            progress = state.progress;
            scoreSum = state.scoreSum;
            damage = state.damage;
            hits = state.hits;
            baseRarity = (Rarity)state.rarity;
            IsMasterwork = state.masterwork;
            IsFinished = state.finished;
            FinishedAt = Time.time - 1000f;   // not a result that has just come out
            heat.SetTemperature(state.celsius);

            if (progress <= 0f || !pattern) return;
            Style = pattern;
            StartShape();
            shape.Build(progress);
            Refit();
        }

        // Where a part goes on the tang (metres from its end), in world space.
        public void Socket(float fromTangEnd, out Vector3 position, out Quaternion rotation)
        {
            position = transform.TransformPoint(shape.SpinePoint(fromTangEnd));
            rotation = transform.rotation * shape.SpineRotation;
        }

        // Where a forged guard goes so that its middle sits on a socket of a blade.
        public void GuardPose(Vector3 socket, Quaternion sword, out Vector3 position, out Quaternion rotation)
        {
            rotation = sword * Quaternion.Inverse(shape.GuardRotation);
            position = socket - rotation * Vector3.Scale(shape.Centre, transform.lossyScale);
        }

        void Awake()
        {
            Ingot = GetComponent<Ingot>();
            heat = GetComponent<MetalHeat>();
            heat.Chilled += Quench;
        }

        void OnDestroy() => heat.Chilled -= Quench;

        // Leaving the metal too hot spoils it, and the harm stays.
        void Update()
        {
            if (Overheating) damage = Mathf.Min(maxDamage, damage + damagePerSecond * Time.deltaTime);
        }

        // amount: share of the whole shaping; score: 0 to 1, how good the blow was.
        public void Work(float amount, float score)
        {
            if (IsShaped) return;
            if (shape == null) StartShape();

            progress = Mathf.Min(1f, progress + amount);
            scoreSum += score;
            hits++;

            shape.Build(progress);
            Refit();
            GetComponent<Rigidbody>().WakeUp();   // so a resting piece settles on its new shape
        }

        // The collider follows the shape.
        void Refit()
        {
            var box = GetComponent<BoxCollider>();
            box.center = shape.Mesh.bounds.center;
            box.size = shape.Mesh.bounds.size;
        }

        void StartShape()
        {
            var filter = GetComponentInChildren<MeshFilter>();
            shape = CreateShape(Style);
            filter.sharedMesh = shape.Mesh;
        }

        // A piece made from this bar, only valid before it is worked.
        public ForgedShape CreateShape(ForgePattern style)
        {
            var box = GetComponent<BoxCollider>();
            return new ForgedShape(new Bounds(box.center, box.size), transform.lossyScale, colourPoint, style);
        }

        void Quench(float celsius)
        {
            if (!IsShaped || IsFinished) return;

            float quality = scoreSum / Mathf.Max(1, hits) - damage;
            if (celsius < Metal.WorkableFrom) quality *= coldQuench;

            int rank = 0;
            while (rank < rarityFrom.Length && quality >= rarityFrom[rank]) rank++;
            // Luck only ever helps.
            if (quality >= luckFrom && rank < rarityFrom.Length && Random.value < luckChance)
            {
                rank++;
                IsMasterwork = true;
            }
            baseRarity = (Rarity)rank;
            IsFinished = true;
            FinishedAt = Time.time;
            if (!Style.IsGuard) TutorialSignals.Raise(TutorialEvent.BladeFinished);
        }
    }
}
