using BlacksmithMap.Guide;
using BlacksmithMap.Impact;
using BlacksmithMap.Player;
using BlacksmithMap.Style;
using TMPro;
using UnityEngine;

namespace BlacksmithMap.Progress
{
    // The next level of one tool, standing on the shop table with its price in front.
    // Taking it with the grip buys it: the display lets go at once and shows the level after it.
    // When the tool is at its top level the display disappears.
    public class ShopDisplay : Carryable
    {
        [SerializeField] ToolKind kind;
        [Tooltip("Holds the model. It is turned so the head of the tool points up.")]
        [SerializeField] Transform view;
        [SerializeField] TMP_Text label;
        [Tooltip("Where the model sits in the space of the tool, copied from the tool of the player.")]
        [SerializeField] Vector3 modelPosition;
        [SerializeField] Quaternion modelRotation = Quaternion.identity;
        [SerializeField] Vector3 modelScale = Vector3.one;
        [SerializeField, Min(0.5f)] float noticeSeconds = 2f;

        ToolShop shop;
        GameObject model;
        ToolTier offered;
        Vector3 restPosition;
        Quaternion restRotation;
        float noticeUntil;
        bool bought;

        protected override void Awake()
        {
            base.Awake();
            restPosition = transform.localPosition;
            restRotation = transform.localRotation;
        }

        // Shows the next level of the tool, or hides the display when there is none.
        public void Refresh()
        {
            var tier = ToolProgress.Main ? ToolProgress.Main.Next(kind) : null;
            if (!tier)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);
            offered = tier;
            noticeUntil = 0f;
            ShowPrice();

            if (model) Destroy(model);
            model = null;
            if (!tier.model) return;

            model = Instantiate(tier.model, view);
            model.transform.SetLocalPositionAndRotation(modelPosition, modelRotation);
            model.transform.localScale = modelScale;
            foreach (var collider in model.GetComponentsInChildren<Collider>()) Destroy(collider);
        }

        public override void PickUp(Transform holder)
        {
            base.PickUp(holder);
            bought = true;
        }

        // It never stays in the hand: it goes back to the table where it was.
        public override void Drop()
        {
            base.Drop();
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.None;
            transform.SetLocalPositionAndRotation(restPosition, restRotation);
        }

        void Update()
        {
            if (bought)
            {
                bought = false;
                LetGo();
                Buy();
            }
            else if (noticeUntil > 0f && Time.time >= noticeUntil)
            {
                noticeUntil = 0f;
                ShowPrice();
            }
        }

        void Buy()
        {
            if (!shop) shop = GetComponentInParent<ToolShop>();
            if (!offered || !shop) return;

            if (shop.TryBuy(offered))   // the shop refreshes every display
            {
                UiSounds.Purchase();
                TutorialSignals.Raise(TutorialEvent.ToolBought);
                return;
            }

            UiSounds.Wrong();
            label.text = "<color=#E0A080>Not enough coins</color>";
            noticeUntil = Time.time + noticeSeconds;
        }

        void ShowPrice() => label.text = $"{offered.Title}\n<size=75%>{offered.price} coins</size>";

        void LetGo()
        {
            foreach (var hand in PlayerHand.All)
                if (hand.Carried == this) hand.Carried = null;
            Drop();
        }
    }
}
