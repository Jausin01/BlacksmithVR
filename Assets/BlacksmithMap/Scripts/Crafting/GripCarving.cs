using System.Collections.Generic;
using BlacksmithMap.Collect;
using BlacksmithMap.Forge;
using BlacksmithMap.Impact;
using BlacksmithMap.Player;
using UnityEngine;

namespace BlacksmithMap.Crafting
{
    // The carving stump: put a log on it, choose a grip with the A button and chop it into shape.
    [RequireComponent(typeof(DropZone))]
    public class GripCarving : MonoBehaviour, IPatternChooser
    {
        [SerializeField, Min(1)] int requiredChops = 4;
        [SerializeField] float onLog = 0.08f;                  // a blow this close to the log counts
        [SerializeField] float aside = 0.16f, above = 0.06f;   // where the silhouette floats

        [Tooltip("The grips the A button goes through, in order.")]
        [UnityEngine.Serialization.FormerlySerializedAs("templates")]
        public SwordPart[] grips = new SwordPart[0];
        public Material ghostMaterial;

        readonly List<PatternChoice> choices = new List<PatternChoice>();
        DropZone zone;
        ForgeReadout readout;
        Pickup log;
        GameObject preview;
        int selected;                   // kept from one log to the next
        int chops;

        public bool IsChoosing => log && chops == 0;   // the first chop fixes the style
        public int ChoiceIndex => selected;

        public IReadOnlyList<PatternChoice> Choices
        {
            get
            {
                if (choices.Count != grips.Length)
                {
                    choices.Clear();
                    foreach (var grip in grips) choices.Add(new PatternChoice(grip.style, grip.kind == PartKind.Shaft ? "Shaft" : "Grip"));
                }
                return choices;
            }
        }

        public void Choose(int index)
        {
            if (!IsChoosing || index < 0 || index >= grips.Length) return;
            selected = index;
            ClearPreview();
        }
        public Vector3 ChoicePoint => log.transform.position;

        void Awake()
        {
            zone = GetComponent<DropZone>();
            readout = new ForgeReadout(transform);
        }

        void OnEnable()
        {
            StrikeTarget.AnyStruck += OnStrike;
            PatternButton.Add(this);
        }

        void OnDisable()
        {
            StrikeTarget.AnyStruck -= OnStrike;
            PatternButton.Remove(this);
        }

        public void NextPattern()
        {
            if (!IsChoosing) return;
            selected = (selected + 1) % grips.Length;
            ClearPreview();
        }

        void Update()
        {
            var found = FindLog();
            if (found != log)
            {
                log = found;
                chops = 0;
                ClearPreview();
            }
            if (!log || grips == null || grips.Length == 0)
            {
                readout.Hide();
                return;
            }

            ShowPreview();
            ShowText();
        }

        // A log resting on the stump.
        Pickup FindLog()
        {
            foreach (var item in Carryable.Carryables)
            {
                if (item is Pickup pickup && !pickup.IsHeld && !pickup.IsStored && IsWood(pickup.item) &&
                    zone.Area.Contains(pickup.transform.position))
                    return pickup;
            }
            return null;
        }

        static bool IsWood(ItemDefinition item) => item && item.isWood;

        void OnStrike(StrikeSurface surface, Strike strike)
        {
            if (!log || strike.tool != ToolKind.Axe) return;
            if (log.Bounds.SqrDistance(strike.point) > onLog * onLog) return;
            if (++chops >= requiredChops) Finish();
        }

        void Finish()
        {
            var grip = Instantiate(grips[selected], log.transform.position + Vector3.up * 0.04f,
                Quaternion.LookRotation(LogDirection()));
            grip.gameObject.SetActive(true);
            grip.wood = log.item;
            grip.Toss(Vector3.up * 0.4f);

            Destroy(log.gameObject);
            log = null;
            chops = 0;
            ClearPreview();
        }

        Vector3 LogDirection()
        {
            var direction = log.transform.forward;
            direction.y = 0f;
            return direction.sqrMagnitude > 0.01f ? direction.normalized : Vector3.forward;
        }

        // A white silhouette of the chosen grip, on the far side of the log.
        void ShowPreview()
        {
            if (!preview)
            {
                preview = new GameObject("GripPattern");
                foreach (Transform shape in grips[selected].transform)
                {
                    var copy = Instantiate(shape.gameObject, preview.transform, false);
                    if (ghostMaterial) copy.GetComponent<Renderer>().sharedMaterial = ghostMaterial;
                }
            }

            var camera = Camera.main;
            Vector3 away = camera ? log.transform.position - camera.transform.position : Vector3.forward;
            away.y = 0f;
            preview.transform.SetPositionAndRotation(
                log.transform.position + away.normalized * aside + Vector3.up * above,
                Quaternion.LookRotation(LogDirection()));
        }

        void ClearPreview()
        {
            if (preview) Destroy(preview);
            preview = null;
        }

        void ShowText()
        {
            string style = grips[selected].style;
            string part = grips[selected].kind == PartKind.Shaft ? "Shaft" : "Grip";
            string text = chops == 0
                ? $"{part}: {style}  (A to change)\n{log.item.displayName} - chop with the axe"
                : $"{part}: {style}\nCarving {chops}/{requiredChops}";

            var bounds = log.Bounds;
            readout.Show(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z), text);
        }
    }
}
