using BlacksmithMap.Guide;
using System.Collections.Generic;
using BlacksmithMap.Forge;
using BlacksmithMap.Saving;
using TMPro;
using UnityEngine;

namespace BlacksmithMap.Orders
{
    // The board of requests. Each open order is a paper the player can take. Only one request can be
    // accepted at a time: the accepted paper rests by the delivery box until the sword is delivered.
    // There is no time limit. When one is delivered, a new paper is pinned in its place.
    // A better sword than asked for pays a bonus. Pay arrives the next day.
    public class OrderBoard : MonoBehaviour, ISaveable
    {
        [Tooltip("The hand made requests. With Generate on they only supply the metals, patterns and customers.")]
        [SerializeField] OrderDefinition[] pool = new OrderDefinition[0];
        [Tooltip("Make new requests by chance, within what the tools of the player allow, instead of drawing from the pool.")]
        [SerializeField] bool generate = true;
        [SerializeField] OrderGenerationRules rules = new OrderGenerationRules();
        [SerializeField] OrderPaper paperPrefab;
        [Tooltip("Where the papers hang, in the order they fill up.")]
        [SerializeField] Transform[] slots = new Transform[0];
        [Tooltip("How many requests are open at once. Cannot be more than the slots.")]
        [SerializeField, Min(1)] int openOrders = 6;
        [SerializeField] TMP_Text coinsText;
        [SerializeField] Wallet wallet;

        [Header("Taking a paper")]
        [Tooltip("A paper let go this close to its place goes back on the board instead of being accepted.")]
        [SerializeField, Min(0.1f)] float returnDistance = 0.4f;
        [SerializeField, Min(0.5f)] float noticeSeconds = 2.5f;

        [Header("Pay")]
        [Tooltip("Extra pay for each rarity above the one asked for.")]
        [SerializeField] float rarityBonus = 0.2f;
        [SerializeField] float masterworkBonus = 0.25f;

        OrderPaper[] papers;
        OrderGenerator generator;
        OrderPaper active;
        Transform paperSpot;
        ForgeReadout readout;
        string notice;
        float noticeUntil;

        public Wallet Wallet => wallet;
        public bool HasActive => active;
        public OrderPaper Active => active;

        [System.Serializable]
        struct Saved
        {
            public string[] open;   // the order of each slot, empty when there is none
            public int active;      // the slot of the accepted request, or -1
        }

        public string SaveKey => "orders";

        void Awake()
        {
            readout = new ForgeReadout(transform);
            generator = new OrderGenerator(pool, rules);
        }
        void OnEnable() => SaveSystem.Register(this);
        void OnDisable() => SaveSystem.Unregister(this);

        public string Capture()
        {
            var saved = new Saved { open = new string[papers.Length], active = System.Array.IndexOf(papers, active) };
            for (int i = 0; i < papers.Length; i++) saved.open[i] = papers[i] ? papers[i].Order.Id : "";
            return JsonUtility.ToJson(saved);
        }

        // Replaces the papers on the board, and puts the accepted one back by the delivery box.
        public void Restore(string json)
        {
            if (papers == null) return;
            var saved = JsonUtility.FromJson<Saved>(json);

            foreach (var paper in papers)
                if (paper) Destroy(paper.gameObject);
            active = null;

            for (int i = 0; i < papers.Length; i++)
            {
                papers[i] = null;
                var order = i < saved.open.Length ? Find(saved.open[i]) : null;
                if (order) Place(i, order);
            }

            if (saved.active >= 0 && saved.active < papers.Length && papers[saved.active])
            {
                active = papers[saved.active];
                active.Accepted = true;
                if (paperSpot) active.Rest(paperSpot.position, paperSpot.rotation);
            }
        }

        OrderDefinition Find(string id)
        {
            foreach (var order in pool)
                if (order && order.Id == id) return order;
            return generator.Rebuild(id);   // a generated request is saved as text
        }

        void Start()
        {
            papers = new OrderPaper[Mathf.Min(openOrders, slots.Length)];
            for (int i = 0; i < papers.Length; i++) Pin(i, null);
            wallet.Changed += ShowCoins;
            ShowCoins();
        }

        void OnDestroy()
        {
            if (wallet) wallet.Changed -= ShowCoins;
        }

        void Update()
        {
            if (Time.time < noticeUntil) readout.Show(transform.position + Vector3.up * 0.55f, notice);
            else readout.Hide();
        }

        // Where the accepted paper is put. The delivery box sets it.
        public void SetPaperSpot(Transform spot) => paperSpot = spot;

        // A paper was taken in hand. Only the accepted one can be taken when there is one.
        public bool CanTake(OrderPaper paper)
        {
            if (!active || active == paper) return true;
            Say("Finish your current order first");
            return false;
        }

        // A paper was let go: put back on the board, or accepted.
        public void Released(OrderPaper paper, bool wasRejected)
        {
            if (wasRejected) { Return(paper); return; }

            bool nearBoard = Vector3.Distance(paper.transform.position, paper.SlotPosition) < returnDistance;
            if (paper == active)
            {
                if (!nearBoard) return;   // it stays where it was left
                active = null;
                paper.Accepted = false;
                Return(paper);
                Say("Request given back");
            }
            else if (nearBoard) Return(paper);
            else Accept(paper);
        }

        // Pays for a finished sword if it fits the accepted request.
        public bool TryDeliver(Workpiece sword, out int reward)
        {
            reward = 0;
            if (!active || !active.Order.Accepts(sword)) return false;

            var order = active.Order;
            int levelsAbove = sword.Rarity - order.minRarity;
            float factor = 1f + levelsAbove * rarityBonus + (sword.IsMasterwork ? masterworkBonus : 0f) + sword.GemPayBonus;
            reward = Mathf.RoundToInt(order.payment * factor);
            wallet.AddPending(reward);

            int slot = System.Array.IndexOf(papers, active);
            Destroy(active.gameObject);
            active = null;
            if (slot >= 0) Pin(slot, order);
            if ((order.hideFlags & HideFlags.DontSave) != 0) Destroy(order);   // a generated request has no asset
            return true;
        }

        void Accept(OrderPaper paper)
        {
            active = paper;
            paper.Accepted = true;
            TutorialSignals.Raise(TutorialEvent.OrderTaken);
            if (paperSpot) paper.Rest(paperSpot.position, paperSpot.rotation);
            else paper.KeepHere();
            Say("Request accepted\nBring the sword to the box");
        }

        void Return(OrderPaper paper)
        {
            int slot = System.Array.IndexOf(papers, paper);
            if (slot < 0) return;
            paper.Rest(slots[slot].position, slots[slot].rotation);
        }

        // Pins a new paper in a slot, with an order that is not open. The one just delivered waits a turn.
        void Pin(int slot, OrderDefinition justDelivered)
        {
            papers[slot] = null;
            var order = Draw(justDelivered);
            if (order) Place(slot, order);
        }

        void Place(int slot, OrderDefinition order)
        {
            var paper = Instantiate(paperPrefab, slots[slot].position, slots[slot].rotation);
            paper.Setup(this, order, slots[slot].position, slots[slot].rotation);
            papers[slot] = paper;
        }

        // A new order that is not already open: made up, or drawn from the pool when nothing can be made up.
        OrderDefinition Draw(OrderDefinition skip)
        {
            if (generate && generator.CanGenerate)
            {
                var made = generator.Make(order => Alike(order, skip));
                if (made) return made;
            }

            var options = new List<OrderDefinition>();
            foreach (var order in pool)
            {
                if (!order || order == skip || IsOpen(order)) continue;
                options.Add(order);
            }
            return options.Count > 0 ? options[Random.Range(0, options.Count)] : null;
        }

        // The same thing as one that is open or was just delivered: same metal and pattern.
        bool Alike(OrderDefinition order, OrderDefinition justDelivered)
        {
            if (justDelivered && Same(order, justDelivered)) return true;
            foreach (var paper in papers)
                if (paper && Same(order, paper.Order)) return true;
            return false;
        }

        static bool Same(OrderDefinition a, OrderDefinition b) => a.metal == b.metal && a.pattern == b.pattern;

        bool IsOpen(OrderDefinition order)
        {
            foreach (var paper in papers)
                if (paper && paper.Order == order) return true;
            return false;
        }

        void Say(string text)
        {
            notice = text;
            noticeUntil = Time.time + noticeSeconds;
        }

        void ShowCoins()
        {
            if (!coinsText) return;
            coinsText.text = wallet.Pending > 0
                ? $"Coins: {wallet.Coins}   (+{wallet.Pending} tomorrow)"
                : $"Coins: {wallet.Coins}";
        }
    }
}
