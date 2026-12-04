using System;
using UnityEngine;

namespace BalanceBall
{
    public sealed class SpiralRuins : MonoBehaviour
    {
        [Serializable]
        public struct Converter
        {
            public GameplayZone zone;
            public Form form;
        }

        public Converter[] converters;
        public GameplayZone liftLanding;
        public GameplayZone climbTop;
        public GameplayZone slideMouth;
        public Collider liftHatch;
        public LockedDoor liftDoor;
        public float fallDepth = 5f;
        public Vector3[] chutePath;
        public Vector3 chuteDropTarget;
        public GameplayZone[] relics;
        public GameplayZone[] mazeJumpPads;

        internal int RelicsCollected { get; private set; }
        internal int RelicCount => relics?.Length ?? 0;
        internal bool IsDescending => descending;
        private int chuteSegment;

        private bool liftCleared;
        private bool climbCleared;
        private bool slideEntered;
        private bool descending;
        private bool dropping;

        internal void Restart()
        {
            liftCleared = climbCleared = slideEntered = false;
            ResetAttempt(Vector3.zero);
            RelicsCollected = 0;
            if (relics != null)
                foreach (GameplayZone relic in relics)
                    relic.gameObject.SetActive(true);
        }

        internal void ResetAttempt(Vector3 checkpoint)
        {
            liftHatch.enabled = liftCleared && checkpoint.y >= liftHatch.transform.position.y;
            descending = dropping = false;
            chuteSegment = 0;
        }

        internal GameplayZone ConverterAt(Vector3 foot)
        {
            foreach (Converter converter in converters)
                if (converter.zone.Contains(foot))
                    return converter.zone;
            return null;
        }

        internal bool AtMazeJump(Vector3 foot)
        {
            if (mazeJumpPads != null)
                foreach (GameplayZone pad in mazeJumpPads)
                    if (pad.Contains(foot))
                        return true;
            return false;
        }

        internal Form TargetForm(GameplayZone zone)
        {
            foreach (Converter converter in converters)
                if (converter.zone == zone)
                    return converter.form;
            throw new ArgumentException("Unknown converter", nameof(zone));
        }

        internal bool Fell(Vector3 foot, Vector3 checkpoint) =>
            foot.y < -5f || foot.y < checkpoint.y - fallDepth && !descending;

        internal bool Advance(Form form, Vector3 previous, Vector3 foot, bool settled, bool atGoal)
        {
            Vector3 liftOffset = foot - liftLanding.transform.position;
            if (settled && liftOffset.y < -6f && Mathf.Abs(liftOffset.x) < 2f && Mathf.Abs(liftOffset.z) < 2f)
                liftHatch.enabled = false;

            if (form == Form.Football && liftDoor.IsOpen && liftLanding.Contains(foot))
            {
                // The shaft stays clear until the entire ball has passed above the hatch.
                if (previous.y < liftLanding.transform.position.y && foot.y >= liftLanding.transform.position.y)
                    liftHatch.enabled = true;
                if (settled && liftHatch.enabled)
                    liftCleared = true;
            }

            climbCleared |= settled && form == Form.Dodecahedron && climbTop.Contains(foot);
            descending |= form == Form.Football && previous.y >= slideMouth.transform.position.y &&
                foot.y < slideMouth.transform.position.y && slideMouth.Contains(foot);
            slideEntered |= descending;
            CollectRelic(foot);
            return atGoal && settled && form == Form.Football && liftCleared && climbCleared && slideEntered;
        }

        internal void GuideDescent(Rigidbody ball, Vector3 foot)
        {
            if (!descending || chutePath == null || chutePath.Length < 2)
                return;

            Vector3 lip = chutePath[^1];
            dropping |= chuteSegment >= chutePath.Length - 5 && foot.y < lip.y - 0.38f;
            if (dropping)
            {
                // Brake sideways drift while gravity carries the ball down the open shaft.
                Vector3 offset = Vector3.ProjectOnPlane(chuteDropTarget - foot, Vector3.up);
                Vector3 drift = Vector3.ProjectOnPlane(ball.linearVelocity, Vector3.up);
                ball.AddForce(Vector3.ClampMagnitude(offset * 13f - drift * 7f, 35f), ForceMode.Acceleration);
                return;
            }

            // Keep the search local to the current turn of the helix.
            float closest = float.PositiveInfinity;
            Vector3 center = default;
            Vector3 tangent = default;
            for (int i = Mathf.Max(0, chuteSegment - 1); i <= Mathf.Min(chutePath.Length - 2, chuteSegment + 4); i++)
            {
                Vector3 start = chutePath[i];
                Vector3 axis = chutePath[i + 1] - start;
                Vector3 point = start + axis * Mathf.Clamp01(Vector3.Dot(foot - start, axis) / axis.sqrMagnitude);
                float distance = (foot - point).sqrMagnitude;
                if (distance >= closest)
                    continue;
                closest = distance;
                center = point;
                tangent = axis;
            }

            if (closest > 2.4f * 2.4f)
                return;

            // Progress to the next segment once the ball reaches the shared end.
            while (chuteSegment < chutePath.Length - 2 &&
                Vector3.Dot(foot - chutePath[chuteSegment + 1], chutePath[chuteSegment + 1] - chutePath[chuteSegment]) >= 0)
                chuteSegment++;

            Vector3 forward = Vector3.ProjectOnPlane(tangent, Vector3.up).normalized;
            Vector3 sideways = Vector3.Cross(Vector3.up, forward);
            Vector3 velocity = ball.linearVelocity;
            float along = 6.5f - Vector3.Dot(velocity, forward);
            float across = Vector3.Dot(center - foot, sideways) * 28f - Vector3.Dot(velocity, sideways) * 7f;
            ball.AddForce(forward * Mathf.Clamp(along * 5f, -22f, 22f) +
                sideways * Mathf.Clamp(across, -24f, 24f), ForceMode.Acceleration);
        }

        private void CollectRelic(Vector3 foot)
        {
            if (relics == null)
                return;

            foreach (GameplayZone relic in relics)
            {
                if (!relic.gameObject.activeSelf || !relic.Contains(foot))
                    continue;
                relic.gameObject.SetActive(false);
                RelicsCollected++;
            }
        }
    }
}
