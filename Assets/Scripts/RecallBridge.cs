using System;
using UnityEngine;

namespace BalanceBall
{
    public sealed class RecallBridge : MonoBehaviour
    {
        // Ordered from the negative to the positive local Z bank.
        [SerializeField] private BoxCollider[] treads = Array.Empty<BoxCollider>();
        [SerializeField, Min(0.1f)] private float contactDelay = 1.15f;
        [SerializeField, Min(0.05f)] private float waveInterval = 0.55f;
        [SerializeField, Min(0.02f)] private float minimumInterval = 0.30f;
        [SerializeField, Min(0.1f)] private float recoveryDelay = 2.8f;

        private float[] contactDeadlines;
        private int next, direction, remaining;
        private float waveDeadline, earliestDrop;

        internal void Touch(Collider tread, Vector3 playerCenter)
        {
            int index = Array.IndexOf(treads, tread);
            if (index < 0)
                return;

            float now = Time.fixedTime;
            if (direction == 0)
            {
                direction = transform.InverseTransformPoint(playerCenter).z <= 0f ? 1 : -1;
                next = direction == 1 ? 0 : treads.Length - 1;
                remaining = treads.Length;
                contactDeadlines ??= new float[treads.Length];
                Array.Fill(contactDeadlines, float.PositiveInfinity);
                earliestDrop = waveDeadline = now + contactDelay;
            }
            contactDeadlines[index] = Mathf.Min(contactDeadlines[index], now + contactDelay);
        }

        private void FixedUpdate()
        {
            if (direction == 0)
                return;
            float now = Time.fixedTime;
            if (remaining == 0)
            {
                if (now >= waveDeadline)
                    Restore();
                return;
            }

            // An occupied tread gets its own deadline. The slower wave keeps moving if the player stops.
            if (now < earliestDrop || now < Mathf.Min(waveDeadline, contactDeadlines[next]))
                return;
            treads[next].gameObject.SetActive(false);
            next += direction;
            remaining--;
            earliestDrop = now + minimumInterval;
            waveDeadline = now + (remaining == 0 ? recoveryDelay : waveInterval);
        }

        internal void Restore()
        {
            foreach (BoxCollider tread in treads)
                tread.gameObject.SetActive(true);
            direction = 0;
        }
    }
}
