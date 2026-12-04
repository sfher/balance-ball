using UnityEngine;

namespace BalanceBall
{
    public enum Form { Cube, Tetrahedron, Octahedron, Dodecahedron, Icosahedron, Football }

    internal sealed class LevelProgress
    {
        public Form CurrentForm { get; private set; }
        public bool TetrahedronUnlocked { get; private set; }
        public bool DoorOpen { get; private set; }
        public bool ClearedPassage { get; private set; }
        public bool Complete { get; private set; }
        public bool ClimbSealed { get; private set; }
        public bool SpanSealed { get; private set; }
        public Vector3 Checkpoint { get; private set; }
        public float CheckpointHeading { get; private set; }
        private Form checkpointForm;

        public void Restart(Vector3 start, float heading, Form initialForm = Form.Cube)
        {
            CurrentForm = initialForm;
            TetrahedronUnlocked = DoorOpen = ClearedPassage = Complete = false;
            ClimbSealed = SpanSealed = false;
            SaveCheckpoint(start, heading);
        }

        public void SaveCheckpoint(Vector3 position, float heading)
        {
            Checkpoint = position;
            CheckpointHeading = heading;
            checkpointForm = CurrentForm;
        }

        public void Respawn() => CurrentForm = checkpointForm;

        public void SelectForm(Form form) => CurrentForm = form;

        public void ToggleWireForm() => CurrentForm = CurrentForm == Form.Football ? Form.Icosahedron : Form.Football;

        public void UnlockTetrahedron() => TetrahedronUnlocked = true;

        public void ToggleForm(bool allForms, bool formTrials = false)
        {
            if (formTrials)
                CurrentForm = CurrentForm switch
                {
                    Form.Cube => Form.Dodecahedron,
                    Form.Dodecahedron => Form.Icosahedron,
                    _ => Form.Cube
                };
            else if (allForms)
                CurrentForm = CurrentForm == Form.Icosahedron ? Form.Cube : (Form)((int)CurrentForm + 1);
            else if (TetrahedronUnlocked)
                CurrentForm = CurrentForm == Form.Cube ? Form.Tetrahedron : Form.Cube;
        }

        // Additional door-opening conditions can call OpenDoor without sharing pressure-plate rules.
        public void PressPlate()
        {
            if (CurrentForm == Form.Cube)
                OpenDoor();
        }

        public void OpenDoor() => DoorOpen = true;

        public void CrossPassage()
        {
            if (CurrentForm == Form.Tetrahedron)
                ClearedPassage = true;
        }

        public void RecordClimb() => ClimbSealed |= DoorOpen && CurrentForm == Form.Dodecahedron;

        public void RecordSpan() => SpanSealed |= ClimbSealed && CurrentForm == Form.Icosahedron;

        public void EnterGoal(bool formTrials = false) =>
            Complete = DoorOpen && (formTrials ? ClimbSealed && SpanSealed : ClearedPassage);

        public void FinishPractice() => Complete = true;
    }
}
