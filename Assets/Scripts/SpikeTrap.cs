using UnityEngine;

namespace BalanceBall
{
    public sealed class SpikeTrap : MonoBehaviour
    {
        [SerializeField] private GameObject spikes;
        [SerializeField, Min(0.02f)] private float retractedSeconds = 4f;
        [SerializeField, Min(0.02f)] private float extendedSeconds = 1f;
        private float cycleStartedAt;

        private void Awake() => RestartCycle();

        internal void RestartCycle()
        {
            cycleStartedAt = Time.fixedTime;
            spikes.SetActive(false);
        }

        private void FixedUpdate()
        {
            float phase = Mathf.Repeat(Time.fixedTime - cycleStartedAt, retractedSeconds + extendedSeconds);
            bool extended = phase >= retractedSeconds;
            if (spikes.activeSelf != extended)
                spikes.SetActive(extended);
        }
    }
}
