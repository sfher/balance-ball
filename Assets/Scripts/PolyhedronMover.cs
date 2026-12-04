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
        private const float NormalAngularDamping = 2.2f;
        private const float NormalLinearDamping = 0.45f;
        private const float DownhillSpinAllowance = 12f;
        private const float RollingSpeedMultiplier = 1.5f;
        private float normalSpinLimit;
        private float downhillBlend;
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
        private float rollTorque;

        private readonly PolyhedronRig rig;
        private readonly Rigidbody body;
        private readonly BoxCollider cube;
        private readonly Collider[] shapes;
        private readonly Transform pointer;
        private readonly PhysicsMaterial launchTurf;
        private readonly PhysicsMaterial wireSurface;
        private readonly bool followCurvedWire;
        private readonly Collider[] nearbyWalls = new Collider[16];
        private readonly float[] initialPenetrations = new float[16];
        private Collider shape;
        private Vector3 hammerDirection;
        private float hammerPushRemaining;
        private float hammerDropRemaining;
        private bool footballInFlight;
        private float footballImpactRemaining;
        private const float FootballImpactDuration = 0.28f;

        internal bool IsSettled => !footballInFlight && OnGround();
        internal bool CanLaunch => rig.football && shape == rig.football && launchTurf && IsSettled &&
            Physics.Raycast(Center, Vector3.down, out RaycastHit ground, Center.y - Foot.y + 0.075f,
                GroundMask, QueryTriggerInteraction.Ignore) && ground.collider.sharedMaterial == launchTurf;
        internal Quaternion LaunchRotation(float elevation) => Quaternion.Euler(-elevation, Heading, 0f);

        internal void LaunchFootball(float elevation)
        {
            if (!CanLaunch)
                return;
            footballInFlight = true;
            rig.ClearSupport();
            body.linearDamping = 0f;
            body.linearVelocity = LaunchRotation(elevation) * Vector3.forward * Mathf.Sqrt(Physics.gravity.magnitude * 20f);
        }

        public PolyhedronMover(PolyhedronRig rig, Transform pointer, PhysicsMaterial launchTurf,
            PhysicsMaterial wireSurface, bool followCurvedWire = false)
        {
            this.rig = rig;
            body = rig.body;
            cube = rig.cube;
            shapes = new Collider[] { cube, rig.tetrahedron, rig.octahedron, rig.dodecahedron, rig.icosahedron, rig.football };
            this.pointer = pointer;
            this.launchTurf = launchTurf;
            this.wireSurface = wireSurface;
            this.followCurvedWire = followCurvedWire;
            body.centerOfMass = Vector3.zero;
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
            foreach (Collider collider in shapes)
                if (collider != null)
                    collider.sharedMaterial = grip;

            if (rig.dodecahedron)
            {
                // Model the traction of the broad pentagonal faces on steep ground.
                var climbingGrip = Object.Instantiate(grip);
                climbingGrip.name = "Pentagonal face grip";
                climbingGrip.staticFriction = 2.2f;
                climbingGrip.dynamicFriction = 1.9f;
                rig.dodecahedron.sharedMaterial = climbingGrip;
            }
        }

        public void Place(Vector3 foot, float heading, Form form)
        {
            rig.ClearSupport();
            rig.ConsumePush();
            hammerPushRemaining = 0;
            hammerDropRemaining = 0;
            footballInFlight = false;
            footballImpactRemaining = 0;
            Heading = heading;
            shape = shapes[(int)form];
            foreach (Collider collider in shapes)
                if (collider != null)
                    collider.gameObject.SetActive(collider == shape);

            (float mass, float torque, float maxSpin) = form switch
            {
                Form.Tetrahedron => (0.65f, 2.8f, 6f),
                Form.Octahedron => (1f, 6.6f, 6f),
                Form.Dodecahedron => (3.8f, 48f, 1.8f),
                Form.Icosahedron => (2.1f, 35f, 3.2f),
                Form.Football => (0.55f, 3.5f, 6f),
                _ => (1f, 6.6f, 6f)
            };
            body.mass = mass;
            normalSpinLimit = maxSpin * RollingSpeedMultiplier;
            SetDownhillBlend(0f);
            float driveMultiplier = form == Form.Cube || form == Form.Tetrahedron ? 1.2f : RollingSpeedMultiplier;
            rollTorque = torque * TorqueScale * driveMultiplier;
            body.ResetInertiaTensor();
            float restHeight = shape is MeshCollider mesh ?
                -mesh.sharedMesh.bounds.min.y * mesh.transform.localScale.y + 0.01f : cube.size.y * 0.5f - cube.center.y;
            body.position = foot + Vector3.up * restHeight;
            body.rotation = Quaternion.Euler(0, form == Form.Tetrahedron ? heading + 180f : heading, 0);
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.WakeUp();
            Physics.SyncTransforms();
        }

        public void ChangeForm(Form form)
        {
            Vector3 position = Foot;
            if (Physics.Raycast(position + Vector3.up, Vector3.down, out RaycastHit ground, 2.5f, GroundMask))
                position.y = ground.point.y;
            Place(position, Heading, form);
        }

        public void Step(int roll, int turn, float delta)
        {
            Vector3 push = rig.ConsumePush();
            if (push != Vector3.zero && rig.football && shape == rig.football && footballImpactRemaining <= 0f)
            {
                footballInFlight = true;
                rig.ClearSupport();
                hammerDirection = push;
                footballImpactRemaining = FootballImpactDuration;
            }
            if (footballImpactRemaining > 0f)
            {
                float elapsed = FootballImpactDuration - footballImpactRemaining;
                float lift = 2.5f - Physics.gravity.magnitude * elapsed;
                body.linearVelocity = hammerDirection * 3.2f + Vector3.up * lift;
                footballImpactRemaining -= delta;
                return;
            }
            if (footballInFlight)
            {
                if (body.linearVelocity.y > 0f || !rig.HasSupportingContact())
                    return;
                footballInFlight = false;
                SetDownhillBlend(0f);
            }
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
            bool grounded = OnGround();
            UpdateDownhillRolling(grounded, roll, delta);
            if (!grounded)
                return;

            Collider wire = wireSurface && rig.football && shape == rig.football ? rig.FindSupport(wireSurface) : null;
            if (wire)
            {
                Vector3 sideways = Vector3.Cross(Vector3.up, wire.transform.up).normalized;
                Vector3 right = Quaternion.Euler(0, Heading, 0) * Vector3.right;
                float lateralSpeed = Vector3.Dot(body.linearVelocity, sideways);
                float correction = 5.5f * turn * Mathf.Sign(Vector3.Dot(right, sideways)) - 2.5f * lateralSpeed;
                if (followCurvedWire)
                {
                    Vector3 tangent = Vector3.Cross(sideways, Vector3.up);
                    if (Vector3.Dot(tangent, Vector3.Cross(right, Vector3.up)) < 0f)
                        tangent = -tangent;
                    Heading = Mathf.MoveTowardsAngle(Heading, Mathf.Atan2(tangent.x, tangent.z) * Mathf.Rad2Deg,
                        TurnSpeed * delta);
                    float offset = Vector3.Dot(body.position - wire.transform.position, sideways);
                    correction -= Mathf.Clamp(offset * 32f, -7f, 7f) + 4f * lateralSpeed;
                }
                body.AddForce(sideways * correction, ForceMode.Acceleration);
            }
            else if (turn != 0)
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
                // Keep sustained forward input from drifting sideways as facets change.
                if (turn == 0)
                    body.linearVelocity -= axis * Vector3.Dot(body.linearVelocity, axis) *
                        (1f - Mathf.Exp(-4f * delta));
                float torque = turn == 0 ? rollTorque : rollTorque * TurningRollTorqueScale;
                body.AddTorque(axis * (roll * torque), ForceMode.Force);
            }
        }

        private void UpdateDownhillRolling(bool grounded, int roll, float delta)
        {
            float target = 0f;
            Vector3 velocity = body.linearVelocity;
            velocity.y = 0f;
            // On steep ground the contact can be uphill of the center, above the point under it.
            float reach = (Center.y - shape.bounds.min.y) * 2f + 0.1f;
            if (grounded && velocity.sqrMagnitude > 0.04f &&
                Physics.Raycast(Center, Vector3.down, out RaycastHit hit, reach,
                    GroundMask | WallMask, QueryTriggerInteraction.Ignore))
            {
                // The horizontal part of the support normal points down the incline.
                Vector3 downhill = hit.normal;
                downhill.y = 0f;
                Vector3 drive = Quaternion.Euler(0f, Heading, 0f) * Vector3.forward * roll;
                if (Vector3.Dot(drive, downhill) >= 0f)
                    target = Mathf.InverseLerp(0.1f, 0.65f, Vector3.Dot(velocity.normalized, downhill));
            }

            // Ease back to ordinary rolling through facet bounces and the bottom of the slope.
            float next = Mathf.MoveTowards(downhillBlend, target, delta * (target > downhillBlend ? 4f : 2f));
            if (next != downhillBlend)
                SetDownhillBlend(next);
        }

        private void SetDownhillBlend(float blend)
        {
            downhillBlend = blend;
            body.maxAngularVelocity = normalSpinLimit + DownhillSpinAllowance * RollingSpeedMultiplier * blend;
            body.angularDamping = Mathf.Lerp(NormalAngularDamping, 0.3f, blend);
            body.linearDamping = Mathf.Lerp(NormalLinearDamping, 0.08f, blend);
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
            float lead = shape == rig.icosahedron ? 2.4f : shape == rig.dodecahedron ? 1.5f : 1f;
            Vector3 ahead = Foot + yaw * Vector3.forward * lead;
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
