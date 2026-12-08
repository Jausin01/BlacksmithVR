using System;
using BlacksmithMap.Comfort;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace BlacksmithMap.Player
{
    // Scene entry point for the player's body: wall blocking, hands and tool belt.
    public class PlayerController : MonoBehaviour
    {
        public GameObject handsModel;   // Hands.glb

        public Material hintMaterial;   // dot that marks a tool slot

        [Serializable]
        public class BeltSlot
        {
            public BeltTool tool;
            public SlotLayout layout;
        }

        [Header("Tool belt")]
        [Tooltip("The belt object of the scene. Its numbers (reach, height) can be tuned in play mode.")]
        public ToolBelt belt;
        [Tooltip("One entry per tool: where on the body it waits.")]
        public BeltSlot[] slots = new BeltSlot[0];


        void Start()
        {
            var rig = Camera.main ? Camera.main.GetComponentInParent<XROrigin>() : null;
            if (!rig)
            {
                Debug.LogError("Player: no XR Origin with a main camera in the scene.");
                return;
            }

            rig.gameObject.AddComponent<HeadBlocker>();
            rig.gameObject.AddComponent<FallRecovery>();

            if (!handsModel)
            {
                Debug.LogError("Player: hands model is missing, run Blacksmith > Add Hands And Tool Belt.");
                return;
            }

            HideControllerModels(rig);
            var trackingSpace = rig.CameraFloorOffsetObject.transform;
            var hands = new[]
            {
                PlayerHand.Create(Hand.Left, trackingSpace, handsModel),
                PlayerHand.Create(Hand.Right, trackingSpace, handsModel)
            };
            CreateBelt(rig, hands);
            gameObject.AddComponent<PointerRays>().Setup(rig);
        }

        // The template rig shows controller meshes and button labels; the hands replace them.
        static void HideControllerModels(XROrigin rig)
        {
            foreach (var child in rig.GetComponentsInChildren<Transform>(true))
                if (child.name.Contains("Controller Visual") || child.name.StartsWith("Affordance Callouts"))
                    child.gameObject.SetActive(false);
        }

        // Positions are set per tool in the Slots list.
        void CreateBelt(XROrigin rig, PlayerHand[] hands)
        {
            var body = belt ? belt : new GameObject("ToolBelt").AddComponent<ToolBelt>();
            body.Setup(rig, hands, hintMaterial);

            foreach (var slot in slots)
                body.AddSlot(slot.tool, slot.layout);
        }
    }
}
