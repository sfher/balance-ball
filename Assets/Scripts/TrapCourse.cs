using UnityEngine;

namespace BalanceBall
{
    public sealed class TrapCourse : MonoBehaviour
    {
        internal void RestoreRecurringFloors()
        {
            foreach (TrapFloor floor in GetComponentsInChildren<TrapFloor>())
                floor.RestoreAfterDeath();
        }

        internal void RestartCourse()
        {
            foreach (RecallBridge bridge in GetComponentsInChildren<RecallBridge>())
                bridge.Restore();
            foreach (TrapFloor floor in GetComponentsInChildren<TrapFloor>())
                floor.Restore();
            foreach (SpikeTrap trap in GetComponentsInChildren<SpikeTrap>())
                trap.RestartCycle();
            foreach (PendulumTrap trap in GetComponentsInChildren<PendulumTrap>())
                trap.RestartCycle();
        }
    }
}
