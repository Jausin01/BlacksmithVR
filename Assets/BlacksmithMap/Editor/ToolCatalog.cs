using BlacksmithMap.Impact;
using BlacksmithMap.Player;
using UnityEngine;

namespace BlacksmithMap.Editor
{
    // The tools of the game: which model each one uses and how the hand holds it.
    public static class ToolCatalog
    {
        const string Tools = "Assets/PurePoly/Mining_Pack/Prefabs/Tools/";
        const string Props = "Assets/PurePoly/Mining_Pack/Prefabs/Props/";
        const string Models = "Assets/BlacksmithMap/Models/";

        public static BeltTool Hammer() => Striking(ToolKind.Hammer, new ToolSpec
            { name = "Hammer", path = Tools + "PP_Hammer_New_01_Iron.prefab", length = 0.4f });

        public static BeltTool Pickaxe() => Striking(ToolKind.Pickaxe, new ToolSpec
            { name = "Pickaxe", path = Tools + "PP_Pickaxe_New_06_Iron.prefab", length = 0.62f });

        public static BeltTool Axe() => Striking(ToolKind.Axe, new ToolSpec
            { name = "Axe", path = Tools + "PP_Axe_New_01_Iron.prefab", length = 0.6f });

        static BeltTool Striking(ToolKind kind, ToolSpec spec)
        {
            var tool = ToolFactory.Create(spec);
            ToolFactory.AddStriker(tool, kind);
            return tool;
        }

        // Held near the pivot, where the two handles are close enough for one fist.
        public static BeltTool Tongs()
        {
            var tool = ToolFactory.Create(new ToolSpec
            {
                name = "Tongs", path = Props + "PP_Forging_Tongs_02.prefab", length = 0.55f,
                gripFraction = 0.42f, headIsNarrow = true, maxThickness = 0f, widthScale = 0.65f
            });
            if (!tool) return null;

            tool.heldAngles = new Vector3(0f, 0f, 90f);   // one handle on the palm, one on the fingers
            tool.fingerCurl = 0.55f;
            tool.indexCurl = 0.55f;
            return tool;
        }

        public static BeltTool Flashlight()
        {
            var tool = ToolFactory.Create(new ToolSpec
            {
                name = "Flashlight", path = Models + "Flashlight.glb", length = 0.2f,
                gripFraction = 0.35f, headPart = "Material.002",   // the lens
                maxThickness = 0.04f
            });
            if (!tool) return null;

            tool.heldAngles = new Vector3(30f, 0f, 0f);   // tilted so the beam points ahead
            tool.fingerCurl = 0.6f;
            tool.indexCurl = 0.6f;
            AddBeam(tool);
            return tool;
        }

        static void AddBeam(BeltTool tool)
        {
            var beam = new GameObject("Beam").AddComponent<Light>();
            beam.transform.SetParent(tool.transform, false);
            beam.transform.localPosition = Vector3.forward * (tool.headDistance + 0.01f);

            beam.type = LightType.Spot;
            beam.spotAngle = 60f;
            beam.innerSpotAngle = 28f;
            beam.range = 14f;
            beam.intensity = 6f;
            beam.color = new Color(1f, 0.95f, 0.82f);
            beam.shadows = LightShadows.None;            // shadows are too costly on Quest
            beam.lightmapBakeType = LightmapBakeType.Realtime;
            beam.enabled = false;

            tool.gameObject.AddComponent<Player.Flashlight>().beam = beam;
        }
    }
}
