using UnityEngine;

namespace BlacksmithMap.Player
{
    // Safety net: a player who somehow leaves the map is put back at the starting point.
    public class FallRecovery : MonoBehaviour
    {
        const float FallLimit = -15f;

        CharacterController body;
        Vector3 start;

        void Awake()
        {
            body = GetComponent<CharacterController>();
            start = transform.position;
        }

        void Update()
        {
            if (transform.position.y > FallLimit) return;

            // A CharacterController ignores position changes while it is enabled.
            if (body) body.enabled = false;
            transform.position = start;
            if (body) body.enabled = true;
        }
    }
}
