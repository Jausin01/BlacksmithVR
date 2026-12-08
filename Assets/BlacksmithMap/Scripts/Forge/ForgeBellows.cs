using BlacksmithMap.Player;
using UnityEngine;

namespace BlacksmithMap.Forge
{
    // Squeeze the grip on the handle and push down to blow air into the fire.
    // Lift the hand to fill the bellows again.
    public class ForgeBellows : MonoBehaviour
    {
        [SerializeField] float reach = 0.2f;          // from the handle, to take it
        [SerializeField] float letGoAt = 0.55f;
        [SerializeField] float stroke = 0.3f;         // hand travel of a full squeeze, in metres
        [SerializeField] float reopen = 1.5f;         // per second, when nobody holds it
        [SerializeField] float squash = 0.45f;        // how much the model flattens

        public ForgeFire fire;
        public Vector3 handle;             // in the space of the model
        public AudioClip whoosh;

        AudioSource voice;
        PlayerHand holder, touching;
        Vector3 handlePoint, fullScale;
        float squeeze, lastHeight;

        void Awake()
        {
            fullScale = transform.localScale;
            handlePoint = transform.TransformPoint(handle);

            voice = new GameObject("BellowsVoice").AddComponent<AudioSource>();
            voice.transform.position = handlePoint;
            voice.playOnAwake = false;
            voice.spatialBlend = 1f;
            voice.clip = whoosh;
        }

        void Update()
        {
            if (holder && (!holder.Gripping || holder.Held || Distance(holder) > letGoAt)) holder = null;
            if (!holder) LookForHand();

            float before = squeeze;
            if (holder)
            {
                // Height in tracking space, so moving the rig does not pump.
                float height = holder.transform.localPosition.y;
                squeeze = Mathf.Clamp01(squeeze + (lastHeight - height) / stroke);
                lastHeight = height;
            }
            else
            {
                squeeze = Mathf.MoveTowards(squeeze, 0f, reopen * Time.deltaTime);
            }

            if (holder && squeeze > before) Push(squeeze - before);
            transform.localScale = new Vector3(fullScale.x, fullScale.y * (1f - squash * squeeze), fullScale.z);
        }

        float Distance(PlayerHand hand) => Vector3.Distance(hand.transform.position, handlePoint);

        // Only an empty hand. One pulse when it reaches the handle.
        void LookForHand()
        {
            PlayerHand near = null;
            foreach (var hand in PlayerHand.All)
                if (!hand.Held && !hand.Carried && Distance(hand) < reach) near = hand;

            if (near && near != touching) near.Input.Vibrate(0.4f, 0.05f);
            touching = near;

            if (!near || !near.GripDown) return;
            holder = near;
            lastHeight = near.transform.localPosition.y;
            near.Input.Vibrate(0.6f, 0.08f);
        }

        void Push(float air)
        {
            if (fire) fire.Blow(air);
            holder.Input.Vibrate(0.15f, 0.03f);

            if (whoosh && !voice.isPlaying && air > Time.deltaTime)   // faster than one squeeze per second
                voice.Play();
        }
    }
}
