using UnityEngine;

namespace BalanceBall
{
    public sealed class GameplayZone : MonoBehaviour
    {
        public BoxCollider region;
        public Transform respawnPoint;
        public GameObject feedback;
        [SerializeField] private Transform pedal;
        [SerializeField] private float raisedAngle = 6f;

        public bool Contains(Vector3 point)
        {
            Vector3 offset = region.transform.InverseTransformPoint(point) - region.center;
            Vector3 half = region.size * 0.5f;
            return Mathf.Abs(offset.x) <= half.x && Mathf.Abs(offset.y) <= half.y &&
                Mathf.Abs(offset.z) <= half.z;
        }

        public void SetFeedback(bool active)
        {
            if (feedback != null)
                feedback.SetActive(active);
            if (pedal != null)
                pedal.localRotation = Quaternion.Euler(active ? 0f : raisedAngle, 0f, 0f);
        }
    }
}
