using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BlacksmithMap
{
    // Holds the Input Actions asset of the game (Input/Blacksmith.inputactions) and turns it on.
    // Change a button by editing the asset: no code is needed. One of these must be in the scene.
    [DefaultExecutionOrder(-200)]
    public class GameInput : MonoBehaviour
    {
        // Paths of the actions that are not tied to one hand: "Map/Action".
        public const string Pattern = "Game/Pattern";
        public const string Inventory = "Game/Inventory";
        public const string ComfortMenu = "Game/ComfortMenu";

        [SerializeField] InputActionAsset actions;

        static GameInput instance;

        void Awake()
        {
            instance = this;
            actions.Enable();
        }

        void OnDestroy()
        {
            if (instance != this) return;
            actions.Disable();
            instance = null;
        }

        // The action at a path such as "Game/Pattern" or "Left/Grip".
        public static InputAction Action(string path)
        {
            if (!instance) throw new InvalidOperationException("Add a GameInput to the scene.");
            return instance.actions.FindAction(path, true);
        }

        // Same, but null when there is no GameInput (used while shutting down).
        public static InputAction Find(string path) => instance ? instance.actions.FindAction(path) : null;
    }
}
