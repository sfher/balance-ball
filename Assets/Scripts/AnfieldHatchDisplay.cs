using UnityEngine;

namespace BalanceBall
{
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class AnfieldHatchDisplay : MonoBehaviour
    {
        Collider hatch;
        MeshRenderer panel;

        void Awake()
        {
            hatch = transform.parent.GetComponent<Collider>();
            panel = GetComponent<MeshRenderer>();
            LateUpdate();
        }

        // SpiralRuins toggles the collider after the ball clears the shaft.
        void LateUpdate()
        {
            panel.enabled = hatch && hatch.enabled;
        }
    }
}
