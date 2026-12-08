using System.Collections.Generic;
using BlacksmithMap.Player;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;

namespace BlacksmithMap.Rails
{
    // The player on a cart: while aboard the rig rides along and walking and turning are off.
    public class CartRider
    {
        readonly Transform cart;
        readonly List<LocomotionProvider> paused = new List<LocomotionProvider>();
        XROrigin rig;
        Transform previousParent;
        CharacterController body;

        public CartRider(Transform cart) => this.cart = cart;

        public bool Aboard => rig != null;

        // The way the player looks, flat on the ground.
        public Vector3 HeadForward
        {
            get
            {
                var camera = Camera.main;
                if (!camera) return Vector3.forward;
                var forward = camera.transform.forward;
                forward.y = 0f;
                return forward.sqrMagnitude > 0.01f ? forward.normalized : cart.forward;
            }
        }

        public bool IsInside(Collider area)
        {
            var camera = Camera.main;
            if (!camera || !area) return false;
            var head = camera.transform.position;
            return (area.ClosestPoint(head) - head).sqrMagnitude < 0.0001f;
        }

        // Puts the player in the middle of the cart, looking the same way.
        public void Board(float floorHeight)
        {
            var camera = Camera.main;
            rig = camera ? camera.GetComponentInParent<XROrigin>() : null;
            if (!rig) return;

            PlayerTeleport.To(cart.position + Vector3.up * floorHeight, HeadForward);

            body = rig.GetComponent<CharacterController>();
            if (body) body.enabled = false;

            paused.Clear();
            foreach (var provider in rig.GetComponentsInChildren<LocomotionProvider>())
            {
                if (!provider.enabled) continue;
                provider.enabled = false;
                paused.Add(provider);
            }

            previousParent = rig.transform.parent;
            rig.transform.SetParent(cart, true);
        }

        // Puts the player on the ground beside the cart, on the side of their right hand.
        public void GetOff(float sideDistance)
        {
            if (!rig) return;

            Vector3 look = HeadForward;
            Vector3 side = Vector3.Cross(Vector3.up, look);                        // the player's right
            Vector3 across = Vector3.Dot(cart.forward, side) > Vector3.Dot(cart.right, side) ? cart.forward : cart.right;
            if (Vector3.Dot(across, side) < 0f) across = -across;

            Vector3 spot = cart.position + across * sideDistance;
            if (Physics.Raycast(spot + Vector3.up * 3f, Vector3.down, out var ground, 10f, ~0, QueryTriggerInteraction.Ignore))
                spot.y = ground.point.y;
            else
                spot.y = 0f;

            rig.transform.SetParent(previousParent, true);
            PlayerTeleport.To(spot, look);

            if (body) body.enabled = true;
            foreach (var provider in paused)
                if (provider) provider.enabled = true;
            paused.Clear();
            rig = null;
        }
    }
}
