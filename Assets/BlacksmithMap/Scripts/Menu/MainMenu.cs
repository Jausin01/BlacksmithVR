using BlacksmithMap.Guide;
using System.Collections;
using System.Collections.Generic;
using BlacksmithMap.Comfort;
using BlacksmithMap.Days;
using BlacksmithMap.Player;
using BlacksmithMap.Saving;
using BlacksmithMap.Style;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;

namespace BlacksmithMap.Menu
{
    // The menu shown when the game starts: New Game, Load and Settings, with three save slots to pick from.
    // Walking and turning stay off until a game is started. Settings reuses the comfort panel.
    public class MainMenu : MonoBehaviour
    {
        enum Pick { NewGame, Load }

        const float OpenDelay = 1.5f;   // waits for head tracking

        [SerializeField] MainMenuView viewPrefab;
        [Tooltip("Where the player wakes up when a saved game is loaded.")]
        [SerializeField] Bed bed;
        [Tooltip("Where the player waits while the menu is open: a high spot with a view of the map. Empty keeps the player where they are.")]
        [SerializeField] Transform viewpoint;

        public static bool IsOpen { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear() => IsOpen = false;

        readonly List<LocomotionProvider> paused = new List<LocomotionProvider>();
        MainMenuView view;
        ComfortController comfort;
        Pick pick;
        int confirmSlot = -1;   // a slot with a game in it that was tapped once to start over
        bool inSettings;
        bool atViewpoint;
        Vector3 returnPosition;
        Vector3 returnForward;

        IEnumerator Start()
        {
            yield return new WaitForSeconds(OpenDelay);

            var head = Camera.main ? Camera.main.transform : null;
            if (!head || !viewPrefab)
            {
                Debug.LogError("MainMenu: needs a main camera and the view prefab.");
                yield break;
            }

            comfort = FindAnyObjectByType<ComfortController>();
            GoToViewpoint(head);
            view = Instantiate(viewPrefab);
            view.GetComponent<Canvas>().worldCamera = Camera.main;
            UiSounds.Hook(view.gameObject);
            Place(head);

            view.newGameButton.onClick.AddListener(() => ShowSlots(Pick.NewGame));
            view.loadButton.onClick.AddListener(() => ShowSlots(Pick.Load));
            view.settingsButton.onClick.AddListener(OpenSettings);
            view.backButton.onClick.AddListener(ShowHome);
            if (view.creditsButton) view.creditsButton.onClick.AddListener(ShowCredits);
            if (view.creditsBackButton) view.creditsBackButton.onClick.AddListener(ShowHome);
            for (int i = 0; i < view.slotButtons.Length; i++)
            {
                int slot = i;
                view.slotButtons[i].onClick.AddListener(() => OnSlot(slot));
            }

            IsOpen = true;
            PauseLocomotion();
            ShowHome();
        }

        void Update()
        {
            // Back from the comfort panel: the menu comes back where it was.
            if (inSettings && view && comfort && !comfort.MenuOpen)
            {
                inSettings = false;
                view.gameObject.SetActive(true);
                PauseLocomotion();   // changing a setting can switch walking back on
            }
        }

        void ShowHome()
        {
            confirmSlot = -1;
            view.homePanel.SetActive(true);
            view.slotsPanel.SetActive(false);
            if (view.creditsPanel) view.creditsPanel.SetActive(false);
            view.loadButton.interactable = AnySave();
        }

        void ShowCredits()
        {
            view.homePanel.SetActive(false);
            view.slotsPanel.SetActive(false);
            view.creditsPanel.SetActive(true);
            if (view.creditsText) view.creditsText.text = CreditsText();
        }

        // The credits file as it is shown: the licence codes stay in the file, and links lose their https://.
        string CreditsText()
        {
            if (!view.credits) return "";

            var lines = new List<string>();
            foreach (var line in view.credits.text.Split('\n'))
            {
                var text = line.TrimEnd('\r');
                if (text.StartsWith("License code")) continue;
                lines.Add(text.Replace("https://", ""));
            }
            return string.Join("\n", lines).Trim();
        }

        void ShowSlots(Pick mode)
        {
            pick = mode;
            confirmSlot = -1;
            view.homePanel.SetActive(false);
            view.slotsPanel.SetActive(true);
            view.heading.text = mode == Pick.NewGame ? "New Game: pick a slot" : "Load: pick a slot";
            RefreshSlots();
        }

        void RefreshSlots()
        {
            for (int i = 0; i < view.slotButtons.Length; i++)
            {
                var info = SaveSystem.Peek(i);
                view.slotLabels[i].text = !info.exists
                    ? $"Slot {i + 1}\n<size=70%>Empty</size>"
                    : confirmSlot == i
                        ? $"Slot {i + 1}\n<size=70%>Start over? Tap again</size>"
                        : $"Slot {i + 1}  -  Day {info.day}\n<size=70%>{info.savedAt}</size>";
                view.slotButtons[i].interactable = pick == Pick.NewGame || info.exists;
            }
        }

        void OnSlot(int slot)
        {
            if (pick == Pick.Load)
            {
                if (SaveSystem.Load(slot)) Begin(true);
                return;
            }

            // A slot with a game in it is only overwritten on the second tap.
            if (SaveSystem.Peek(slot).exists && confirmSlot != slot)
            {
                confirmSlot = slot;
                RefreshSlots();
                return;
            }
            SaveSystem.NewGame(slot);
            Begin(false);
        }

        void OpenSettings()
        {
            if (!comfort) return;
            inSettings = true;
            view.gameObject.SetActive(false);
            comfort.OpenMenu();
        }

        // The game starts: the menu goes away and the player can move.
        void Begin(bool wakeInBed)
        {
            if (atViewpoint) PlayerTeleport.To(returnPosition, returnForward);
            if (wakeInBed && bed && bed.WakePoint) PlayerTeleport.To(bed.WakePoint);

            IsOpen = false;
            if (!wakeInBed) TutorialGuide.Begin();   // a new game starts with the tutorial
            foreach (var provider in paused)
                if (provider) provider.enabled = true;
            paused.Clear();
            Destroy(view.gameObject);
            enabled = false;
        }

        // Takes the player to the viewpoint, remembering the spot to come back to when the game starts.
        void GoToViewpoint(Transform head)
        {
            if (!viewpoint) return;
            var rig = head.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>();
            if (!rig) return;

            returnPosition = new Vector3(head.position.x, rig.transform.position.y, head.position.z);
            returnForward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (returnForward.sqrMagnitude < 0.01f) returnForward = rig.transform.forward;

            // The viewpoint is where the head goes, and PlayerTeleport wants the floor.
            float headHeight = head.position.y - rig.transform.position.y;
            PlayerTeleport.To(viewpoint.position - Vector3.up * headHeight,
                Vector3.ProjectOnPlane(viewpoint.forward, Vector3.up));
            atViewpoint = true;
        }

        void PauseLocomotion()
        {
            var rig = Camera.main ? Camera.main.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>() : null;
            if (!rig) return;
            foreach (var provider in rig.GetComponentsInChildren<LocomotionProvider>())
            {
                if (!provider.enabled) continue;
                provider.enabled = false;
                paused.Add(provider);
            }
        }

        void Place(Transform head)
        {
            var forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (forward == Vector3.zero) forward = Vector3.forward;
            view.transform.SetPositionAndRotation(
                head.position + forward * view.distance + Vector3.down * view.drop, Quaternion.LookRotation(forward));
        }

        static bool AnySave()
        {
            for (int i = 0; i < SaveSystem.Slots; i++)
                if (SaveSystem.Peek(i).exists) return true;
            return false;
        }

        void OnDestroy()
        {
            IsOpen = false;
        }
    }
}
