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
        const int Chops = 4;
        const float OnLog = 0.08f;                  // a blow this close to the log counts
        const float Aside = 0.16f, Above = 0.06f;   // where the silhouette floats

        public SwordPart[] templates;   // one per grip style, inactive in the scene
        public Material ghostMaterial;

        DropZone zone;
        ForgeReadout readout;
        Pickup log;
        GameObject preview;
        int selected;                   // kept from one log to the next
        int chops;

        public bool IsChoosing => log && chops == 0;   // the first chop fixes the style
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
            selected = (selected + 1) % templates.Length;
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
            if (!log || templates == null || templates.Length == 0)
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
                if (item is Pickup pickup && !pickup.IsHeld && !pickup.IsStored && IsWood(pickup.kind) &&
                    zone.area.Contains(pickup.transform.position))
                    return pickup;
            }
            return null;
        }

        static bool IsWood(ItemKind kind) =>
            kind == ItemKind.OakWood || kind == ItemKind.PineWood || kind == ItemKind.BirchWood;

        void OnStrike(StrikeSurface surface, Strike strike)
        {
            if (!log || strike.tool != ToolKind.Axe) return;
            if (log.Bounds.SqrDistance(strike.point) > OnLog * OnLog) return;
            if (++chops >= Chops) Finish();
        }

        void Finish()
        {
            var grip = Instantiate(templates[selected], log.transform.position + Vector3.up * 0.04f,
                Quaternion.LookRotation(LogDirection()));
            grip.gameObject.SetActive(true);
            grip.wood = log.kind;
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
                foreach (Transform shape in templates[selected].transform)
                {
                    var copy = Instantiate(shape.gameObject, preview.transform, false);
                    if (ghostMaterial) copy.GetComponent<Renderer>().sharedMaterial = ghostMaterial;
                }
            }

            var camera = Camera.main;
            Vector3 away = camera ? log.transform.position - camera.transform.position : Vector3.forward;
            away.y = 0f;
            preview.transform.SetPositionAndRotation(
                log.transform.position + away.normalized * Aside + Vector3.up * Above,
                Quaternion.LookRotation(LogDirection()));
        }

        void ClearPreview()
        {
            if (preview) Destroy(preview);
            preview = null;
        }

        void ShowText()
        {
            string style = templates[selected].style;
            string text = chops == 0
                ? $"Grip: {style}  (A to change)\n{ItemNames.Of(log.kind)} - chop with the axe"
                : $"Grip: {style}\nCarving {chops}/{Chops}";

            var bounds = log.Bounds;
            readout.Show(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z), text);
        }
    }
}
