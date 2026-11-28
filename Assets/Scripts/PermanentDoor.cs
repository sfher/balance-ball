using UnityEngine;

namespace BalanceBall
{
    public sealed class PermanentDoor : MonoBehaviour
    {
        public Transform doorPanel;
        public Vector3 openOffset = new(0, 1.85f, 0);
        private Vector3? closedPosition;
        private Collider panelCollider;

        public void SetOpen(bool open)
        {
            closedPosition ??= doorPanel.localPosition;
            panelCollider ??= doorPanel.GetComponent<Collider>();
            doorPanel.localPosition = closedPosition.Value + (open ? openOffset : Vector3.zero);
            panelCollider.enabled = !open;
        }
    }
}
