using System.Collections;
using TMPro;
using UnityEngine;

namespace BlacksmithMap.Days
{
    // Black screen with a message, for the time between falling asleep and waking up.
    // It is carried on the head while it plays, and drawn over the whole view.
    public class SleepScreen : MonoBehaviour
    {
        [Tooltip("A quad in front of the eyes with the black fade material.")]
        [SerializeField] Renderer fade;
        [SerializeField] TMP_Text message;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        MaterialPropertyBlock block;
        SavingIcon saving;
        Transform home;
        float alpha;

        // Puts it on the head, clear.
        public void Attach(Transform head)
        {
            home = transform.parent;
            transform.SetParent(head, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            gameObject.SetActive(true);
            message.gameObject.SetActive(false);
            HideSaving();
            Apply(0f);
        }

        public void Detach()
        {
            transform.SetParent(home, false);
            gameObject.SetActive(false);
        }

        public IEnumerator FadeTo(float target, float seconds)
        {
            float start = alpha;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                Apply(Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t / seconds)));
                yield return null;
            }
            Apply(target);
        }

        public void ShowMessage(string text)
        {
            message.text = text;
            message.gameObject.SetActive(true);
        }

        public void HideMessage() => message.gameObject.SetActive(false);

        // The "Saving..." mark, a different picture each time.
        public void ShowSaving()
        {
            if (!saving) saving = SavingIcon.Create(transform, fade, message);
            saving.Show();
        }

        public void HideSaving()
        {
            if (saving) saving.Hide();
        }

        void Apply(float value)
        {
            alpha = value;
            block ??= new MaterialPropertyBlock();
            fade.GetPropertyBlock(block);
            block.SetColor(BaseColor, new Color(0f, 0f, 0f, value));
            fade.SetPropertyBlock(block);
        }
    }
}
