using UnityEngine;

namespace BalanceBall
{
    public sealed class KeyPickup : MonoBehaviour
    {
        internal void TryCollect(PolyhedronRig player)
        {
            if (gameObject.activeInHierarchy && player.TryTakeKey())
                gameObject.SetActive(false);
        }

        internal void ResetPickup() => gameObject.SetActive(true);
    }
}
