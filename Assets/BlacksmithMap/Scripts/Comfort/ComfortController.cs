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

        ComfortSettings settings;
        LocomotionApplier applier;
        HeightAdjuster height;
        ComfortMenu menu;
        InputAction toggle;
        Transform head;

        public bool MenuOpen => menu != null && menu.IsOpen;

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
            menu = new ComfortMenu(settings, Commit, ResetToDefaults);
            Apply();
            CreateToggleAction();

            // First launch: show the options so the player can choose before moving.
            if (!ComfortSettings.HasSaved)
            {
                yield return new WaitForSeconds(FirstOpenDelay);
                menu.Open(head);
            }
        }

        void CreateToggleAction()
        {
            toggle = new InputAction("ComfortMenu", InputActionType.Button);
            toggle.AddBinding("<XRController>{LeftHand}/{MenuButton}");
            toggle.AddBinding("<Keyboard>/f1");
            toggle.performed += _ => menu.Toggle(head);
            toggle.Enable();
        }

        void Apply()
        {
            applier.Apply(settings);
            height.Offset = settings.heightOffset;
        }

        void Commit()
        {
            Apply();
            settings.Save();
        }

        void ResetToDefaults()
        {
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new ComfortSettings()), settings);
            menu.Refresh();
            Commit();
        }

        void OnDestroy() => toggle?.Dispose();
    }
}
