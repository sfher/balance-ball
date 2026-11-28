using UnityEngine;

namespace BalanceBall
{
    public sealed class PolyhedronRig : MonoBehaviour
    {
        public Rigidbody body;
        public BoxCollider cube;
        public MeshCollider tetrahedron;

        internal PolyhedronMover CreateMover(Transform pointer) => new(body, cube, tetrahedron, pointer);
    }
}
