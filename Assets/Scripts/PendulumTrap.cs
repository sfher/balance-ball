using UnityEngine;

namespace BalanceBall
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class PendulumTrap : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float period = 6f;
        [SerializeField, Range(0f, 85f)] private float swingAngle = 78f;
        [SerializeField] private Collider head;
        private Rigidbody pivot;
        private Quaternion restRotation;
        private float cycleStartedAt;
        private float Phase => (Time.fixedTime - cycleStartedAt) * (2f * Mathf.PI / period);

        internal Vector3 PushDirection(Collider contact)
        {
            if (contact != head)
                return Vector3.zero;
            Vector3 lateral = Vector3.ProjectOnPlane(restRotation * Vector3.right, Vector3.up).normalized;
            return lateral * Mathf.Sign(Mathf.Sin(Phase));
        }

        private void Awake()
        {
            pivot = GetComponent<Rigidbody>();
            restRotation = pivot.rotation;
            RestartCycle();
        }

        internal void RestartCycle()
        {
            cycleStartedAt = Time.fixedTime;
            if (pivot)
                pivot.rotation = restRotation * Quaternion.AngleAxis(-swingAngle, Vector3.forward);
        }

        private void FixedUpdate()
        {
            float angle = -Mathf.Cos(Phase) * swingAngle;
            pivot.MoveRotation(restRotation * Quaternion.AngleAxis(angle, Vector3.forward));
        }
    }
}
