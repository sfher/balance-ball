using UnityEngine;

namespace BalanceBall
{
    internal sealed class PolyhedronMover
    {
        private const int GroundMask = 1 << WhiteboxLevel.GroundLayer;
        private const int WallMask = 1 << WhiteboxLevel.WallLayer;
        private const float TurnSample = 0.6f;
        private const float ContactTolerance = 0.001f;
        private const float TurnSpeed = 120f;
        private const float RollingTurnSpeed = 72f;
        private const float TurningRollTorqueScale = 0.72f;
        private const float HammerPushSpeed = 3.6f;
        private const float HammerPushDuration = 1.05f;
        private const float HammerDropSpeed = 0.55f;
        public Vector3 Center => body.position;

        public Vector3 Foot
        {
            get
            {
                Vector3 center = Center;
                center.y = shape.bounds.min.y;
                return center;
            }
        }

        public float Heading { get; private set; }
        private const float TorqueScale = 1.1f * 1.8f;
        private float RollTorque => (shape == cube ? 6.6f : 2.8f) * TorqueScale;

        private readonly PolyhedronRig rig;
        private readonly Rigidbody body;
        private readonly BoxCollider cube;
        private readonly MeshCollider tetrahedron;
        private readonly Transform pointer;
        private readonly Collider[] nearbyWalls = new Collider[16];
        private readonly float[] initialPenetrations = new float[16];
        private Collider shape;
        private Vector3 hammerDirection;
        private float hammerPushRemaining;
        private float hammerDropRemaining;

        public PolyhedronMover(PolyhedronRig rig, Transform pointer)
        {
            this.rig = rig;
            body = rig.body;
            cube = rig.cube;
            tetrahedron = rig.tetrahedron;
            this.pointer = pointer;
            body.centerOfMass = Vector3.zero;
            body.angularDamping = 2.2f;
            body.linearDamping = 0.45f;
            body.maxAngularVelocity = 6;
            body.solverIterations = 12;
            body.solverVelocityIterations = 6;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var grip = new PhysicsMaterial("Polyhedron grip")
            {
                staticFriction = 1.2f,
                dynamicFriction = 1f,
                frictionCombine = PhysicsMaterialCombine.Average,
                bounciness = 0f,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            cube.sharedMaterial = grip;
            tetrahedron.sharedMaterial = grip;
        }

        public void Place(Vector3 foot, float heading, Form form)
        {
            rig.ClearSupport();
            rig.ConsumePush();
            hammerPushRemaining = 0;
            hammerDropRemaining = 0;
            Heading = heading;
            bool isCube = form == Form.Cube;
            cube.gameObject.SetActive(isCube);
            tetrahedron.gameObject.SetActive(!isCube);
            shape = isCube ? cube : tetrahedron;

            body.mass = isCube ? 1f : 0.65f;
            body.ResetInertiaTensor();
            float restHeight = isCube ? cube.size.y * 0.5f - cube.center.y :
                -tetrahedron.sharedMesh.bounds.min.y * tetrahedron.transform.localScale.y + 0.01f;
            body.position = foot + Vector3.up * restHeight;
            body.rotation = Quaternion.Euler(0, isCube ? heading : heading + 180f, 0);
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.WakeUp();
            Physics.SyncTransforms();
        }

        public void ChangeForm(Form form)
        {
            Vector3 position = body.position;
            if (Physics.Raycast(position + Vector3.up, Vector3.down, out RaycastHit ground, 2.5f, GroundMask))
                position.y = ground.point.y;
            Place(position, Heading, form);
        }

        public void Step(int roll, int turn, float delta)
        {
            Vector3 push = rig.ConsumePush();
            if (hammerDropRemaining > 0f)
            {
                hammerDropRemaining -= delta;
                LimitHammerDrop();
                return;
            }
            if (push != Vector3.zero && hammerPushRemaining <= 0f)
            {
                hammerDirection = push;
                hammerPushRemaining = HammerPushDuration;
            }
            if (hammerPushRemaining > 0f)
            {
                ApplyHammerPush(delta);
                return;
            }
            if (!OnGround())
                return;

            if (turn != 0)
            {
                float turnSpeed = roll == 0 ? TurnSpeed : RollingTurnSpeed;
                float yaw = ClearYaw(turn * turnSpeed * delta);
                Heading = Mathf.Repeat(Heading + yaw, 360f);
                Quaternion yawRotation = Quaternion.AngleAxis(yaw, Vector3.up);
                body.MoveRotation(yawRotation * body.rotation);
                Vector3 velocity = body.linearVelocity;
                float braking = Mathf.Exp(-(roll == 0 ? 12f : 1.2f) * delta);
                body.linearVelocity = yawRotation * new Vector3(velocity.x * braking, velocity.y, velocity.z * braking);
                body.angularVelocity = yawRotation * body.angularVelocity;
            }
            if (roll != 0)
            {
                Vector3 axis = Quaternion.Euler(0, Heading, 0) * Vector3.right;
                float torque = turn == 0 ? RollTorque : RollTorque * TurningRollTorqueScale;
                body.AddTorque(axis * (roll * torque), ForceMode.Force);
            }
        }

        private void ApplyHammerPush(float delta)
        {
            hammerPushRemaining -= delta;
            // Stop the shove as soon as the trailing side clears the deck.
            Vector3 trailingSide = body.position - hammerDirection * 0.45f + Vector3.up * 0.1f;
            bool overDeck = Physics.Raycast(trailingSide, Vector3.down, 1.4f, GroundMask);
            if (!overDeck || hammerPushRemaining <= 0f)
            {
                hammerPushRemaining = 0f;
                if (!overDeck)
                    hammerDropRemaining = 1.15f;
                LimitHammerDrop();
                return;
            }
            body.linearVelocity = hammerDirection * HammerPushSpeed + Vector3.up * Mathf.Min(body.linearVelocity.y, 0f);
            body.angularVelocity = Vector3.Cross(Vector3.up, hammerDirection) * 3.5f;
        }

        private void LimitHammerDrop()
        {
            body.linearVelocity = hammerDirection * HammerDropSpeed + Vector3.up * Mathf.Min(body.linearVelocity.y, 0f);
            body.angularVelocity = Vector3.ClampMagnitude(body.angularVelocity, 1.5f);
        }

        private float ClearYaw(float requested)
        {
            Vector3 center = body.position;
            Quaternion initial = body.rotation;
            Bounds bounds = shape.bounds;
            float radius = bounds.extents.magnitude + Vector3.Distance(bounds.center, center);
            int count = Physics.OverlapSphereNonAlloc(center, radius + 0.02f, nearbyWalls,
                WallMask, QueryTriggerInteraction.Ignore);
            if (count == 0)
                return requested;

            for (int i = 0; i < count; i++)
                initialPenetrations[i] = WallPenetration(nearbyWalls[i], center, initial);

            int samples = Mathf.CeilToInt(Mathf.Abs(requested) / TurnSample);
            float accepted = 0f;
            for (int sample = 1; sample <= samples; sample++)
            {
                float yaw = requested * sample / samples;
                Quaternion rotation = Quaternion.AngleAxis(yaw, Vector3.up) * initial;
                for (int i = 0; i < count; i++)
                {
                    if (WallPenetration(nearbyWalls[i], center, rotation) >
                        Mathf.Max(ContactTolerance, initialPenetrations[i]))
                        return accepted;
                }
                accepted = yaw;
            }
            return accepted;
        }

        private float WallPenetration(Collider wall, Vector3 center, Quaternion rotation) =>
            Physics.ComputePenetration(shape, center, rotation, wall, wall.transform.position,
                wall.transform.rotation, out _, out float depth) ? depth : 0f;

        private bool OnGround()
        {
            float reach = body.position.y - shape.bounds.min.y + 0.075f;
            return rig.HasSupportingContact() || Physics.Raycast(body.position, Vector3.down, reach, GroundMask);
        }

        public void UpdatePointer()
        {
            Quaternion yaw = Quaternion.Euler(0, Heading, 0);
            Vector3 ahead = Foot + yaw * Vector3.forward;
            RaycastHit ground = default;
            bool show = OnGround() && Physics.Raycast(ahead + Vector3.up * 0.55f, Vector3.down,
                out ground, 1f, GroundMask);
            pointer.gameObject.SetActive(show);
            if (show)
            {
                Quaternion slope = Quaternion.FromToRotation(Vector3.up, ground.normal);
                pointer.SetPositionAndRotation(ground.point - slope * (yaw * Vector3.forward), slope * yaw);
            }
        }
    }
}
