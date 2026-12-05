using System;
using UnityEngine;

namespace BlacksmithMap.Impact
{
    // Something that can be struck. Needs a collider on this object or a child.
    public class StrikeTarget : MonoBehaviour
    {
        public StrikeSurface surface;

        public event Action<Strike> Struck;                         // this object
        public static event Action<StrikeSurface, Strike> AnyStruck;   // sound and sparks

        public void Receive(Strike strike)
        {
            AnyStruck?.Invoke(surface, strike);
            Struck?.Invoke(strike);
        }
    }
}
