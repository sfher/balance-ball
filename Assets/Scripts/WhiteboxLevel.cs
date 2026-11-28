using UnityEngine;

namespace BalanceBall
{
    public sealed class WhiteboxLevel : MonoBehaviour
    {
        public const int GroundLayer = 6;
        public const int WallLayer = 7;

        public bool gameplayTest;
        public Transform start;
        public PolyhedronRig player;
        public Transform headingIndicator;
        public GameplayZone plate;
        public GameplayZone converter;
        public GameplayZone checkpoint;
        public GameplayZone goal;
        public GameplayZone passageEntry;
        public GameplayZone passageExit;
        public GameplayZone passageInterior;
        public PermanentDoor door;

        public void Refresh(bool doorOpen, bool checkpointActive)
        {
            door.SetOpen(doorOpen);
            plate.SetFeedback(doorOpen);
            checkpoint.SetFeedback(checkpointActive);
        }

        internal PolyhedronMover CreatePlayer() => player.CreateMover(headingIndicator);
    }
}
