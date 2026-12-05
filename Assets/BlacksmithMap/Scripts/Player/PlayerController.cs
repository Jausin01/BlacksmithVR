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

        [Header("Tools")]
        public BeltTool hammer;
        public BeltTool pickaxe;
        public BeltTool axe;
        public BeltTool tongs;
        public BeltTool flashlight;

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

        // Positions are defined in BeltLayout.
        void CreateBelt(XROrigin rig, PlayerHand[] hands)
        {
            var belt = new GameObject("ToolBelt").AddComponent<ToolBelt>();
            belt.Setup(rig, hands, hintMaterial);

            belt.AddSlot(hammer, BeltLayout.Hammer);
            belt.AddSlot(tongs, BeltLayout.Tongs);
            belt.AddSlot(pickaxe, BeltLayout.Pickaxe);
            belt.AddSlot(axe, BeltLayout.Axe);
            belt.AddSlot(flashlight, BeltLayout.Flashlight);
        }
    }
}
