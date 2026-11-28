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

        internal PolyhedronMover CreateMover(Transform pointer) => new(this, pointer);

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

        private void OnCollisionEnter(Collision collision) => UpdateSupport(collision);
        private void OnCollisionStay(Collision collision) => UpdateSupport(collision);
        private void OnCollisionExit(Collision collision) => supports.Remove(collision.collider);
        private void OnDisable() => ClearSupport();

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
                        return;
                    }
                }
            }
            supports.Remove(surface);
        }
    }
}
