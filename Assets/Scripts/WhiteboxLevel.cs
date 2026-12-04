using UnityEngine;

namespace BalanceBall
{
    public sealed class WhiteboxLevel : MonoBehaviour
    {
        public const int GroundLayer = 6;
        public const int WallLayer = 7;

        public bool gameplayTest;
        public bool keyDoorTest;
        public bool trapTest;
        public bool formTest;
        public Transform launchArrow;
        public PhysicsMaterial launchTurf;
        public PhysicsMaterial wireSurface;
        public SpiralRuins spiralRuins;
        internal bool SupportsFootball => launchArrow != null;
        internal bool IsFootballTrial => SupportsFootball && !spiralRuins;
        public TrapCourse trapCourse;
        internal bool IsPracticeCourse => keyDoorTest || trapTest || formTest || IsFootballTrial;
        public KeyPickup[] keys;
        public LockedDoor[] lockedDoors;
        public Transform start;
        public PolyhedronRig player;
        public Transform headingIndicator;
        public GameplayZone plate;
        public GameplayZone converter;
        public GameplayZone checkpoint;
        public GameplayZone[] earlierCheckpoints;
        public GameplayZone goal;
        public GameplayZone passageEntry;
        public GameplayZone passageExit;
        public GameplayZone passageInterior;
        public Transform returnDescent;
        public PermanentDoor door;
        public GameplayZone upperConverter;
        public GameplayZone climbSeal;
        public GameplayZone spanSeal;
        public PermanentDoor climbDoor;
        internal bool HasFormTrials => climbSeal != null;

        internal GameplayZone CheckpointAt(Vector3 point)
        {
            if (checkpoint && checkpoint.Contains(point))
                return checkpoint;
            if (earlierCheckpoints != null)
                foreach (GameplayZone zone in earlierCheckpoints)
                    if (zone && zone.Contains(point))
                        return zone;
            return null;
        }

        public void Refresh(bool doorOpen, GameplayZone activeCheckpoint)
        {
            door.SetOpen(doorOpen);
            plate.SetFeedback(doorOpen);
            RefreshCheckpoints(activeCheckpoint);
        }

        internal void RefreshCheckpoints(GameplayZone activeCheckpoint)
        {
            if (checkpoint)
                checkpoint.SetFeedback(activeCheckpoint == checkpoint);
            if (earlierCheckpoints != null)
                foreach (GameplayZone zone in earlierCheckpoints)
                    if (zone)
                        zone.SetFeedback(zone == activeCheckpoint);
        }

        internal PolyhedronMover CreatePlayer() => new(player, headingIndicator, launchTurf, wireSurface, spiralRuins != null);

        internal void ResetKeysAndDoors()
        {
            player.ClearKey();
            if (keys != null)
                foreach (KeyPickup key in keys)
                    key.ResetPickup();
            if (lockedDoors != null)
                foreach (LockedDoor lockedDoor in lockedDoors)
                    lockedDoor.ResetDoor();
        }
    }
}
