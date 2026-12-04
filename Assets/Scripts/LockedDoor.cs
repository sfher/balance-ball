using UnityEngine;

namespace BalanceBall
{
    [RequireComponent(typeof(PermanentDoor))]
    public sealed class LockedDoor : MonoBehaviour
    {
        private bool open;
        internal bool IsOpen => open;

        internal void TryOpen(PolyhedronRig player)
        {
            if (open || !player.TrySpendKey())
                return;
            open = true;
            GetComponent<PermanentDoor>().SetOpen(true);
        }

        internal void ResetDoor()
        {
            open = false;
            GetComponent<PermanentDoor>().SetOpen(false);
        }
    }
}
