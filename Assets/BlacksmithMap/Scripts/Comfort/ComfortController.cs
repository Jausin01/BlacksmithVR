using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace BlacksmithMap.Comfort
{
    // Scene entry point: loads the choices, applies them to the rig and opens the menu.
    // Menu button of the left controller, or F1 on the keyboard.
    public class ComfortController : MonoBehaviour
    {
        const float FirstOpenDelay = 1.5f;   // waits for head tracking

        [Tooltip("The panel prefab (Prefabs/UI/ComfortMenu).")]
        public ComfortMenuView menuPrefab;

        ComfortSettings settings;
        LocomotionApplier applier;
        HeightAdjuster height;
        ComfortMenu menu;
        InputAction toggle;
        Transform head;

        public bool MenuOpen => menu != null && menu.IsOpen;

        // Opens the panel in front of the player. The main menu uses it for Settings.
        public void OpenMenu()
        {
            if (menu != null && head) menu.Open(head);
        }

        IEnumerator Start()
        {
            var rig = Camera.main ? Camera.main.GetComponentInParent<XROrigin>() : null;
            if (!rig)
            {
                Debug.LogError("Comfort: no XR Origin with a main camera in the scene.");
                yield break;
            }

            if (!EventSystem.current)
                new GameObject("EventSystem", typeof(EventSystem), typeof(XRUIInputModule));

            head = rig.Camera.transform;
            settings = ComfortSettings.Load();
            applier = new LocomotionApplier(rig);
            height = rig.gameObject.AddComponent<HeightAdjuster>();
            if (menuPrefab) menu = new ComfortMenu(settings, Commit, ResetToDefaults, menuPrefab);
            else Debug.LogError("Comfort: no menu prefab assigned.");
            Apply();
            CreateToggleAction();

            // First launch: show the options so the player can choose before moving.
            // With a main menu the options are reached from its Settings button instead.
            if (menu != null && !ComfortSettings.HasSaved && !FindAnyObjectByType<Menu.MainMenu>())
            {
                yield return new WaitForSeconds(FirstOpenDelay);
                menu.Open(head);
            }
        }

        void CreateToggleAction()
        {
            toggle = GameInput.Action(GameInput.ComfortMenu);
            toggle.performed += OnToggle;
        }

        void Apply()
        {
            applier.Apply(settings);
            height.Offset = settings.heightOffset;
            AudioListener.volume = settings.volume;   // everything: music, effects and menu sounds
        }

        void Commit()
        {
            Apply();
            settings.Save();
        }

        void ResetToDefaults()
        {
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new ComfortSettings()), settings);
            menu?.Refresh();
            Commit();
        }

        void OnToggle(InputAction.CallbackContext context) => menu?.Toggle(head);

        void OnDestroy()
        {
            if (toggle != null) toggle.performed -= OnToggle;
        }
    }
}
