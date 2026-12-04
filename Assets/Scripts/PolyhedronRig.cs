using System.Collections.Generic;
using UnityEngine;

namespace BalanceBall
{
    public sealed class PolyhedronRig : MonoBehaviour
    {
        private const float MinimumSupportNormalY = 0.5f;
        private readonly HashSet<Collider> supports = new();

        public Rigidbody body;
        public BoxCollider cube;
        public MeshCollider tetrahedron;
        public MeshCollider octahedron;
        public MeshCollider dodecahedron;
        public MeshCollider icosahedron;
        public MeshCollider football;
        public bool HasKey { get; private set; }
        private bool respawnRequested;
        private Vector3 pendingPush;

        internal Vector3 ConsumePush()
        {
            Vector3 push = pendingPush;
            pendingPush = Vector3.zero;
            return push;
        }

        internal bool ConsumeRespawnRequest()
        {
            bool requested = respawnRequested;
            respawnRequested = false;
            return requested;
        }

        internal bool IsSupportedBy(Collider surface) => supports.Contains(surface);

        internal Collider FindSupport(PhysicsMaterial material)
        {
            foreach (Collider surface in supports)
                if (surface && surface.enabled && surface.gameObject.activeInHierarchy && surface.sharedMaterial == material)
                    return surface;
            return null;
        }

        internal bool TryTakeKey()
        {
            if (HasKey)
                return false;
            HasKey = true;
            return true;
        }

        internal bool TrySpendKey()
        {
            if (!HasKey)
                return false;
            HasKey = false;
            return true;
        }

        internal void ClearKey() => HasKey = false;

        internal bool HasSupportingContact()
        {
            foreach (Collider surface in supports)
            {
                if (surface && surface.enabled && surface.gameObject.activeInHierarchy)
                    return true;
            }
            return false;
        }

        internal void ClearSupport() => supports.Clear();

        private void OnCollisionEnter(Collision collision)
        {
            HandleCollision(collision);
            if (collision.rigidbody && collision.rigidbody.TryGetComponent(out PendulumTrap pendulum))
                pendingPush = pendulum.PushDirection(collision.collider);
        }
        private void OnCollisionStay(Collision collision) => HandleCollision(collision);
        private void OnCollisionExit(Collision collision) => supports.Remove(collision.collider);
        private void OnDisable() => ClearSupport();

        private void OnTriggerEnter(Collider other) => HandleTrigger(other);
        private void OnTriggerStay(Collider other) => HandleTrigger(other);

        private void HandleTrigger(Collider other)
        {
            if (other.TryGetComponent<LethalTrap>(out _))
                respawnRequested = true;
            if (other.TryGetComponent(out KeyPickup key))
                key.TryCollect(this);
        }

        private void HandleCollision(Collision collision)
        {
            UpdateSupport(collision);
            if (collision.collider.gameObject.layer == WhiteboxLevel.WallLayer)
                collision.collider.GetComponentInParent<LockedDoor>()?.TryOpen(this);
        }

        private void UpdateSupport(Collision collision)
        {
            Collider surface = collision.collider;
            int layer = surface.gameObject.layer;
            if (layer == WhiteboxLevel.GroundLayer || layer == WhiteboxLevel.WallLayer)
            {
                for (int i = 0; i < collision.contactCount; i++)
                {
                    if (collision.GetContact(i).normal.y >= MinimumSupportNormalY)
                    {
                        supports.Add(surface);
                        if (surface.TryGetComponent(out TrapFloor floor))
                            floor.MarkSupport(this);
                        else if (surface.transform.parent && surface.transform.parent.TryGetComponent(out RecallBridge bridge))
                            bridge.Touch(surface, body.position);
                        return;
                    }
                }
            }
            supports.Remove(surface);
        }
    }
}
