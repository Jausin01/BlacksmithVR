using BlacksmithMap.Player;
using TMPro;
using UnityEngine;

namespace BlacksmithMap.Orders
{
    // One request, as a paper pinned on the board. Take it with the grip: release it away from the
    // board to accept the request, or release it back on the board to put it down again.
    // The looks turn to face the player while it is held, so it is easy to read.
    public class OrderPaper : Carryable
    {
        [Header("Parts")]
        [SerializeField] TMP_Text customerText;
        [SerializeField] TMP_Text requestText;
        [SerializeField] TMP_Text rewardText;
        [SerializeField] Renderer sheet;
        [SerializeField] Renderer[] seal = new Renderer[0];
        [SerializeField] GameObject pin;
        [Tooltip("Holds every look of the paper. This is what turns in the hand.")]
        [SerializeField] Transform view;

        [Header("Looks")]
        [Tooltip("Each paper is a little lighter or darker than the others.")]
        [SerializeField, Range(0f, 0.15f)] float tintVariation = 0.06f;
        [Tooltip("Each paper hangs a little crooked on the board.")]
        [SerializeField, Min(0f)] float tiltDegrees = 3f;
        [Tooltip("Seal colour by rarity: common, uncommon, rare, epic, legendary.")]
        [SerializeField] Color[] sealColors =
        {
            new Color(0.49f, 0.42f, 0.34f), new Color(0.31f, 0.54f, 0.24f), new Color(0.23f, 0.43f, 0.65f),
            new Color(0.48f, 0.29f, 0.65f), new Color(0.83f, 0.63f, 0.09f)
        };
        [SerializeField] string richLabelColor = "#7A5A33";

        [Header("In the hand")]
        [SerializeField, Min(1f)] float settleSpeed = 10f;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        OrderBoard board;
        MaterialPropertyBlock block;

        public OrderDefinition Order { get; private set; }
        public Vector3 SlotPosition { get; private set; }
        public bool Accepted { get; set; }
        public bool Rejected { get; private set; }   // taken while another request is already accepted

        public void Setup(OrderBoard owner, OrderDefinition request, Vector3 position, Quaternion rotation)
        {
            board = owner;
            Order = request;
            SlotPosition = position;

            customerText.text = request.customer;
            requestText.text = $"<size=60%><color={richLabelColor}>Wanted</color></size>\n{request.Wanted()}\n\n" +
                               $"<size=60%><color={richLabelColor}>Quality</color></size>\n{request.Quality()}";
            rewardText.text = request.Reward();

            block = new MaterialPropertyBlock();
            Tint(sheet, 1f + Random.Range(-tintVariation, tintVariation), null);
            int level = Mathf.Clamp((int)request.minRarity, 0, sealColors.Length - 1);
            foreach (var part in seal) Tint(part, 1f, sealColors[level]);

            Rest(position, rotation * Quaternion.Euler(0f, 0f, Random.Range(-tiltDegrees, tiltDegrees)));
        }

        // Puts it somewhere and keeps it still there, like pinned. It is also where it returns to if lost.
        public void Rest(Vector3 position, Quaternion rotation)
        {
            if (!body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.None;
            transform.SetPositionAndRotation(position, rotation);
            SetHome(position, rotation);
        }

        // Keeps it where it is now, as its place.
        public void KeepHere() => SetHome();

        public override void PickUp(Transform holder)
        {
            base.PickUp(holder);
            Rejected = !board.CanTake(this);
        }

        public override void Drop()
        {
            bool wasRejected = Rejected;
            Rejected = false;
            base.Drop();
            board.Released(this, wasRejected);
        }

        void Update()
        {
            if (pin) pin.SetActive(!IsHeld && !Accepted);
            if (IsHeld && Rejected) LetGo();
        }

        void LateUpdate()
        {
            float step = 1f - Mathf.Exp(-settleSpeed * Time.deltaTime);
            var camera = Camera.main;
            if (IsHeld && camera)
            {
                // The text is read from its -Z side, so it looks away from the player.
                var facing = Quaternion.LookRotation(view.position - camera.transform.position, Vector3.up);
                view.rotation = Quaternion.Slerp(view.rotation, facing, step);
            }
            else
            {
                view.localRotation = Quaternion.Slerp(view.localRotation, Quaternion.identity, step);
            }
        }

        // The hand drops it by itself when it was not allowed to take it.
        void LetGo()
        {
            foreach (var hand in PlayerHand.All)
                if (hand.Carried == this) hand.Carried = null;
            Drop();
        }

        void Tint(Renderer part, float brightness, Color? colour)
        {
            if (!part) return;
            part.GetPropertyBlock(block);
            Color start = colour ?? part.sharedMaterial.GetColor(BaseColor);
            block.SetColor(BaseColor, new Color(start.r * brightness, start.g * brightness, start.b * brightness, 1f));
            part.SetPropertyBlock(block);
        }
    }
}
