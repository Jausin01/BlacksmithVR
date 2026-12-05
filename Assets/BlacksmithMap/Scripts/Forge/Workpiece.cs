using UnityEngine;

namespace BlacksmithMap.Forge
{
    public enum Rarity { Common, Uncommon, Rare, Epic, Legendary }

    // The crafting state of one ingot: how far it is shaped, how well, and the final rarity.
    [RequireComponent(typeof(Ingot), typeof(MetalHeat), typeof(BoxCollider))]
    public class Workpiece : MonoBehaviour
    {
        const float ColdQuench = 0.8f;      // quenched too cold to harden
        const float DamagePerSecond = 0.03f, MaxDamage = 0.4f;
        const float LuckFrom = 0.74f, LuckChance = 0.1f;   // good work may turn out a masterwork
        static readonly float[] RarityFrom = { 0.45f, 0.6f, 0.74f, 0.87f };

        public Vector2 colourPoint;   // read from the model in the editor
        public MetalKind kind;

        ForgedShape shape;
        MetalHeat heat;
        float progress, scoreSum, damage;
        int hits;

        public Ingot Ingot { get; private set; }
        public Metal Metal => Metal.Of(kind);
        public bool Overheating => !IsFinished && Celsius > Metal.damagedAbove;
        public bool IsMasterwork { get; private set; }
        public float Celsius => heat.Celsius;
        public float Progress => progress;
        public bool IsShaped => progress >= 1f;
        public bool IsFinished { get; private set; }
        public Rarity Rarity { get; private set; }
        public ForgePattern Style { get; set; } = ForgePattern.All[0];   // fixed by the first blow
        public float FinishedAt { get; private set; }
        public bool HasGuard { get; set; }
        public bool HasGrip { get; set; }     // the last part: with it the sword is complete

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
            if (Overheating) damage = Mathf.Min(MaxDamage, damage + DamagePerSecond * Time.deltaTime);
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
            var box = GetComponent<BoxCollider>();
            box.center = shape.Mesh.bounds.center;
            box.size = shape.Mesh.bounds.size;
            GetComponent<Rigidbody>().WakeUp();   // so a resting piece settles on its new shape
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
            if (celsius < Metal.WorkableFrom) quality *= ColdQuench;

            int rank = 0;
            while (rank < RarityFrom.Length && quality >= RarityFrom[rank]) rank++;
            // Luck only ever helps.
            if (quality >= LuckFrom && rank < RarityFrom.Length && Random.value < LuckChance)
            {
                rank++;
                IsMasterwork = true;
            }
            Rarity = (Rarity)rank;
            IsFinished = true;
            FinishedAt = Time.time;
        }
    }
}
