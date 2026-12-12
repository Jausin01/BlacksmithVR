using UnityEngine;

namespace BlacksmithMap.Forge
{
    // Every ready made part (guard, grip, shaft) the game has, so the save can find the prefab again by its
    // kind and style. The setup menu fills it from the parts folder.
    public class PartLibrary : MonoBehaviour
    {
        [SerializeField] SwordPart[] prefabs = new SwordPart[0];

        public SwordPart Find(PartKind kind, string style)
        {
            foreach (var prefab in prefabs)
                if (prefab && prefab.kind == kind && prefab.style == style) return prefab;
            return null;
        }
    }
}
