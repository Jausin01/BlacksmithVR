using BlacksmithMap.Guide;
using System.Collections;
using BlacksmithMap.Player;
using UnityEngine;

namespace BlacksmithMap.Collect
{
    // A gathered material lying in the world. Pick it up and let go: it goes to the inventory.
    public class Pickup : Carryable
    {
        const float VanishTime = 0.3f;

        public ItemDefinition item;
        public Material glowMaterial;
        public AudioClip storeSound;

        PickupGlow glow;
        Inventory inventory;
        bool stored;
        bool keepOnce;    // just taken out of the inventory: the next release leaves it in the world

        public override float Reach => 0.18f;   // easier to take from the ground
        public override bool ByHand => !stored;
        public override bool PullFromAnywhere => true;

        protected override void Awake()
        {
            base.Awake();
            if (glowMaterial) glow = new PickupGlow(glowMaterial);
        }

        void OnDestroy() => glow?.Destroy();

        public void Setup(Inventory owner, bool fromInventory)
        {
            inventory = owner;
            keepOnce = fromInventory;
        }

        public Bounds Bounds => box.bounds;
        public bool IsStored => stored;

        public override void Drop()
        {
            if (keepOnce || !inventory || DropZone.Covers(transform.position))
            {
                keepOnce = false;
                SetHome();
                base.Drop();
                return;
            }
            Store();
        }

        void Update() => glow?.Show(box.bounds.center, !IsHeld && !stored);

        void Store()
        {
            stored = true;
            transform.SetParent(null, true);
            box.enabled = false;
            body.isKinematic = true;
            inventory.Add(item);
            TutorialSignals.Raise(TutorialEvent.Stored);
            if (storeSound) AudioSource.PlayClipAtPoint(storeSound, transform.position, 0.5f);
            StartCoroutine(Vanish());
        }

        // Flies to the body and shrinks away.
        IEnumerator Vanish()
        {
            var camera = Camera.main;
            Vector3 from = transform.position, size = transform.localScale;
            for (float t = 0f; t < 1f; t += Time.deltaTime / VanishTime)
            {
                if (camera)
                    transform.position = Vector3.Lerp(from, camera.transform.position + Vector3.down * 0.35f, t * t);
                transform.localScale = size * (1f - t);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
