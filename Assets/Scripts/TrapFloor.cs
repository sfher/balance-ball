using UnityEngine;

namespace BalanceBall
{
    [RequireComponent(typeof(Collider), typeof(MeshRenderer))]
    public sealed class TrapFloor : MonoBehaviour
    {
        [SerializeField] private bool recurring;
        [SerializeField, Min(0f)] private float secondsBeforeDrop = 0.25f;
        [SerializeField, Min(0.02f)] private float reappearAfter = 3f;
        private Collider surface;
        private MeshRenderer visual;
        private PolyhedronRig occupant;
        private float? dropAt;
        private float reappearAt;

        private void Awake()
        {
            surface = GetComponent<Collider>();
            visual = GetComponent<MeshRenderer>();
        }

        internal void MarkSupport(PolyhedronRig player) => occupant = player;

        private void FixedUpdate()
        {
            float now = Time.fixedTime;
            if (!surface.enabled)
            {
                if (recurring && now >= reappearAt)
                    Restore();
                return;
            }

            bool supported = occupant && occupant.IsSupportedBy(surface);
            if (supported)
                dropAt ??= now + secondsBeforeDrop;
            else if (recurring)
                dropAt = null;

            if (!dropAt.HasValue || now < dropAt.Value)
                return;

            surface.enabled = false;
            visual.enabled = false;
            occupant = null;
            reappearAt = now + reappearAfter;
        }

        internal void RestoreAfterDeath()
        {
            if (recurring)
                Restore();
        }

        internal void Restore()
        {
            surface ??= GetComponent<Collider>();
            visual ??= GetComponent<MeshRenderer>();
            surface.enabled = true;
            visual.enabled = true;
            occupant = null;
            dropAt = null;
        }
    }
}
