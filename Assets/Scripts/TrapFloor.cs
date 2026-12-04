using UnityEngine;

namespace BalanceBall
{
    [RequireComponent(typeof(Collider), typeof(MeshRenderer), typeof(MeshFilter))]
    public sealed class TrapFloor : MonoBehaviour
    {
        [SerializeField] private bool recurring;
        [SerializeField] private bool restoreOnDeath;
        [SerializeField, Min(0f)] private float secondsBeforeDrop = 0.2f;
        [SerializeField, Min(0.02f)] private float reappearAfter = 2f;
        [SerializeField] private Mesh[] crackedStages;
        [SerializeField] private Mesh breakingStage;
        [SerializeField] private Mesh[] fragments;

        // Rolling over an edge can briefly lose contact between physics steps.
        private const float ReleaseInterval = 0.14f;
        private Collider surface;
        private MeshRenderer visual;
        private MeshFilter filter;
        private Mesh intact;
        private GameObject fallingPieces;
        private PolyhedronRig occupant;
        private int presses;
        private bool pressed;
        private float lastSupportedAt;
        private float? dropAt;
        private float reappearAt;

        private void Awake() => CacheSurface();

        private void CacheSurface()
        {
            if (surface)
                return;
            surface = GetComponent<Collider>();
            visual = GetComponent<MeshRenderer>();
            filter = GetComponent<MeshFilter>();
            intact = filter.sharedMesh;
        }

        internal void MarkSupport(PolyhedronRig player)
        {
            if (!surface.enabled || dropAt.HasValue)
                return;
            occupant = player;
            lastSupportedAt = Time.fixedTime;
            if (pressed)
                return;

            pressed = true;
            if (!recurring && presses < (crackedStages?.Length ?? 0))
            {
                filter.sharedMesh = crackedStages[presses++];
                return;
            }
            if (!recurring && breakingStage)
                filter.sharedMesh = breakingStage;
            dropAt = Time.fixedTime + secondsBeforeDrop;
        }

        private void FixedUpdate()
        {
            float now = Time.fixedTime;
            if (!surface.enabled)
            {
                if (recurring && now >= reappearAt)
                    Restore();
                return;
            }

            if (occupant && occupant.IsSupportedBy(surface))
                lastSupportedAt = now;
            else if (now - lastSupportedAt >= ReleaseInterval)
                pressed = false;

            if (!dropAt.HasValue || now < dropAt.Value)
                return;
            surface.enabled = false;
            visual.enabled = false;
            occupant = null;
            reappearAt = now + reappearAfter;
            if (!recurring)
                ScatterFragments();
        }

        private void ScatterFragments()
        {
            if (fragments == null || fragments.Length == 0)
                return;
            fallingPieces = new GameObject("Falling stone");
            Transform frame = fallingPieces.transform;
            frame.SetParent(transform, false);
            Vector3 scale = transform.lossyScale;
            frame.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
            for (int i = 0; i < fragments.Length; i++)
            {
                Mesh fragment = fragments[i];
                if (!fragment)
                    continue;
                Vector3 offset = Vector3.Scale(fragment.bounds.center, scale);
                var piece = new GameObject(fragment.name);
                piece.transform.SetParent(frame, false);
                piece.transform.localPosition = offset;
                var model = new GameObject("Stone");
                model.transform.SetParent(piece.transform, false);
                model.transform.localScale = scale;
                model.transform.localPosition = -offset;
                model.AddComponent<MeshFilter>().sharedMesh = fragment;
                model.AddComponent<MeshRenderer>().sharedMaterial = visual.sharedMaterial;

                // Visual debris falls through the gap without catching the player.
                var body = piece.AddComponent<Rigidbody>();
                body.linearVelocity = frame.TransformDirection(new Vector3(offset.x * 0.8f, 0.25f - 0.12f * (i % 4), offset.z * 0.8f));
                body.angularVelocity = frame.TransformDirection(new Vector3(offset.z * 2f, 0.45f, -offset.x * 2f));
            }
            Destroy(fallingPieces, 1.65f);
        }

        internal void RestoreAfterDeath()
        {
            if (recurring || restoreOnDeath)
                Restore();
        }

        internal void Restore()
        {
            CacheSurface();
            if (fallingPieces)
            {
                fallingPieces.SetActive(false);
                Destroy(fallingPieces);
            }
            filter.sharedMesh = intact;
            surface.enabled = true;
            visual.enabled = true;
            occupant = null;
            pressed = false;
            presses = 0;
            dropAt = null;
        }
    }
}
