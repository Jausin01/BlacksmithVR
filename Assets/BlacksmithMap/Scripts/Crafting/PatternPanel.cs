using System.Collections.Generic;
using BlacksmithMap.Style;
using UnityEngine;
using UnityEngine.UI;

namespace BlacksmithMap.Crafting
{
    // A panel that floats above a work place (the anvil, the carving stump) while a pattern can be chosen.
    // The player points at a pattern with the ray and presses the trigger. The A button still goes to the next one.
    // This class only talks to the chooser through IPatternChooser, so every work place can have one.
    public class PatternPanel : MonoBehaviour
    {
        const int PerPage = 8;

        [SerializeField] PatternPanelView viewPrefab;
        [SerializeField] string heading = "Choose a pattern";
        [Tooltip("How high above the piece the panel floats, in metres.")]
        [SerializeField] float above = 0.42f;
        [Tooltip("How far it sits behind the piece, away from the player, so hands stay clear of it.")]
        [SerializeField] float behind = 0.2f;

        static Color Normal => UiStyle.Current.button;
        static Color Chosen => UiStyle.Current.chosen;
        static Color TabOff => UiStyle.Current.tabOff;

        static int openPanels;

        // True while any panel is on screen: the pointer rays are only drawn then.
        public static bool AnyOpen => openPanels > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear() => openPanels = 0;

        readonly List<string> groups = new List<string>();
        readonly List<List<int>> members = new List<List<int>>();   // choice indexes of each group
        PatternPanelView view;
        IPatternChooser chooser;
        bool shown;
        int tab, page, lastIndex = -1, lastCount = -1;

        void Start()
        {
            var anvil = GetComponentInParent<Forge.AnvilForging>();
            chooser = anvil ? anvil.Chooser : GetComponentInParent<GripCarving>();
            if (chooser == null || !viewPrefab)
            {
                Debug.LogError("PatternPanel: needs a work place with patterns and the view prefab.");
                enabled = false;
                return;
            }

            view = Instantiate(viewPrefab);
            view.GetComponent<Canvas>().worldCamera = Camera.main;
            view.heading.text = heading;
            UiSounds.Hook(view.gameObject);

            for (int i = 0; i < view.items.Length; i++)
            {
                int slot = i;
                view.items[i].onClick.AddListener(() => Pick(slot));
            }
            for (int i = 0; i < view.tabs.Length; i++)
            {
                int index = i;
                view.tabs[i].onClick.AddListener(() => { tab = index; page = 0; Draw(); });
            }
            view.previousButton.onClick.AddListener(() => { page--; Draw(); });
            view.nextButton.onClick.AddListener(() => { page++; Draw(); });
            view.gameObject.SetActive(false);
        }

        void OnDisable()
        {
            if (shown) Show(false);
        }

        void OnDestroy()
        {
            if (view) Destroy(view.gameObject);
        }

        void Update()
        {
            if (chooser == null) return;

            bool want = chooser.IsChoosing;
            if (want != shown) Show(want);
            if (!shown) return;

            if (chooser.ChoiceIndex != lastIndex || chooser.Choices.Count != lastCount) Rebuild();
            Follow();
        }

        void Show(bool on)
        {
            shown = on;
            openPanels += on ? 1 : -1;
            if (view) view.gameObject.SetActive(on);
            if (on)
            {
                lastIndex = -1;   // opens on the chosen pattern
                PlaceNow();
            }
        }

        // The choice changed (here or with the A button): groups the list again and opens on the chosen one.
        void Rebuild()
        {
            var choices = chooser.Choices;
            lastIndex = chooser.ChoiceIndex;
            lastCount = choices.Count;

            groups.Clear();
            members.Clear();
            for (int i = 0; i < choices.Count; i++)
            {
                int group = groups.IndexOf(choices[i].Group);
                if (group < 0)
                {
                    groups.Add(choices[i].Group);
                    members.Add(new List<int>());
                    group = groups.Count - 1;
                }
                members[group].Add(i);
            }

            tab = 0;
            page = 0;
            for (int g = 0; g < members.Count; g++)
            {
                int at = members[g].IndexOf(chooser.ChoiceIndex);
                if (at < 0) continue;
                tab = g;
                page = at / PerPage;
            }
            Draw();
        }

        void Draw()
        {
            if (groups.Count == 0) return;
            tab = Mathf.Clamp(tab, 0, groups.Count - 1);
            var list = members[tab];
            int pages = Mathf.Max(1, Mathf.CeilToInt(list.Count / (float)PerPage));
            page = Mathf.Clamp(page, 0, pages - 1);

            for (int i = 0; i < view.tabs.Length; i++)
            {
                bool used = groups.Count > 1 && i < groups.Count;
                view.tabs[i].gameObject.SetActive(used);
                if (!used) continue;
                view.tabLabels[i].text = groups[i];
                Tint(view.tabs[i], i == tab ? Normal : TabOff);
            }

            for (int slot = 0; slot < view.items.Length; slot++)
            {
                int at = page * PerPage + slot;
                bool used = at < list.Count;
                view.items[slot].gameObject.SetActive(used);
                if (!used) continue;
                int choice = list[at];
                view.itemLabels[slot].text = chooser.Choices[choice].Title;
                Tint(view.items[slot], choice == chooser.ChoiceIndex ? Chosen : Normal);
            }

            bool paged = pages > 1;
            view.previousButton.gameObject.SetActive(paged);
            view.nextButton.gameObject.SetActive(paged);
            view.previousButton.interactable = page > 0;
            view.nextButton.interactable = page < pages - 1;
            view.pageLabel.text = paged ? $"{page + 1} / {pages}" : "";
        }

        void Pick(int slot)
        {
            if (groups.Count == 0) return;
            int at = page * PerPage + slot;
            if (at >= members[tab].Count) return;
            chooser.Choose(members[tab][at]);
        }

        static void Tint(Button button, Color color)
        {
            var colors = button.colors;
            colors.normalColor = color;
            colors.selectedColor = color;
            colors.highlightedColor = Color.Lerp(color, UiStyle.Current.hover, 0.6f);
            button.colors = colors;
        }

        void PlaceNow()
        {
            if (!view) return;
            GetPose(out var position, out var rotation);
            view.transform.SetPositionAndRotation(position, rotation);
        }

        // Keeps up with the piece and turns slowly to face the player, so it does not shake with the head.
        void Follow()
        {
            GetPose(out var position, out var rotation);
            float k = 1f - Mathf.Exp(-8f * Time.deltaTime);
            view.transform.SetPositionAndRotation(
                Vector3.Lerp(view.transform.position, position, k),
                Quaternion.Slerp(view.transform.rotation, rotation, k));
        }

        void GetPose(out Vector3 position, out Quaternion rotation)
        {
            Vector3 point = chooser.ChoicePoint;
            Vector3 toPlayer = Vector3.forward;
            var camera = Camera.main;
            if (camera) toPlayer = Vector3.ProjectOnPlane(camera.transform.position - point, Vector3.up);
            toPlayer = toPlayer.sqrMagnitude > 0.0001f ? toPlayer.normalized : Vector3.forward;

            position = point + Vector3.up * above - toPlayer * behind;
            rotation = Quaternion.LookRotation(-toPlayer);   // the canvas reads from behind its forward
        }
    }
}
