using Godot;
using System;
using System.Collections.Generic;

namespace CrookedCrew.Vehicle
{
    public partial class Boat : RigidBody3D
    {
        [Export] public float BuoyancyForce { get; set; } = 12000.0f; // Force multiplier per probe
        [Export] public float WaterDamping { get; set; } = 800.0f;   // Damping applied against probe vertical velocity
        [Export] public float EngineForce { get; set; } = 15000.0f;    // Forward movement force
        [Export] public float SteeringForce { get; set; } = 8000.0f;  // Turn torque force
        [Export] public float SteeringDamping { get; set; } = 4000.0f; // Turn damping

        [Export] public Vector3 WaypointA { get; set; } = new Vector3(0, 0, 0);
        [Export] public Vector3 WaypointB { get; set; } = new Vector3(0, 0, 300);
        [Export] public float WaypointThreshold { get; set; } = 25.0f;

        private Vector3 _targetWaypoint;
        private List<Vector3> _probePositions = new();

        public override void _Ready()
        {
            _targetWaypoint = WaypointB;

            // Find any child Node3D in group "BuoyancyProbe"
            var children = GetChildren();
            foreach (var child in children)
            {
                if (child is Node3D node && node.IsInGroup("BuoyancyProbe"))
                {
                    _probePositions.Add(node.Position);
                }
            }

            // Fallback default probes if none are placed in the scene
            if (_probePositions.Count == 0)
            {
                _probePositions.Add(new Vector3(-2.0f, -0.8f, -4.0f)); // Front Left
                _probePositions.Add(new Vector3(2.0f, -0.8f, -4.0f));  // Front Right
                _probePositions.Add(new Vector3(-2.0f, -0.8f, 4.0f));  // Back Left
                _probePositions.Add(new Vector3(2.0f, -0.8f, 4.0f));   // Back Right
                _probePositions.Add(new Vector3(0.0f, -0.8f, 0.0f));   // Center (for stability)
            }

            // Set up multiplayer sync authority
            if (Multiplayer.HasMultiplayerPeer() && !Multiplayer.IsServer())
            {
                // Clients disable physics and follow synchronized positions
                Freeze = true;
            }
            else
            {
                // Server/Singleplayer keeps simulation active
                Freeze = false;
            }

            // Configure multiplayer synchronizer if present
            var sync = GetNodeOrNull<MultiplayerSynchronizer>("MultiplayerSynchronizer");
            if (sync != null && (Multiplayer.IsServer() || !Multiplayer.HasMultiplayerPeer()))
            {
                var config = new SceneReplicationConfig();
                config.AddProperty(".:global_position");
                config.AddProperty(".:global_rotation");
                config.AddProperty(".:linear_velocity");
                config.AddProperty(".:angular_velocity");
                sync.ReplicationConfig = config;
            }
        }

        public override void _PhysicsProcess(double delta)
        {
            if (Multiplayer.HasMultiplayerPeer() && !Multiplayer.IsServer())
            {
                // Clients do not run physics simulation
                return;
            }

            ApplyBuoyancy((float)delta);
            ApplySteeringAndThrust((float)delta);
        }

        private int _logCounter = 0;

        private void ApplyBuoyancy(float delta)
        {
            if (Environment.Water.Instance == null)
            {
                _logCounter++;
                if (_logCounter % 60 == 0)
                {
                    GD.Print("BUOYANCY ERROR: Environment.Water.Instance is null!");
                }
                return;
            }

            float time = (float)(Time.GetTicksMsec() / 1000.0);
            _logCounter++;
            bool logged = (_logCounter % 60 == 0);

            if (logged)
            {
                GD.Print($"BUOYANCY DEBUG: Water active. Probes: {_probePositions.Count}. Boat Y: {GlobalPosition.Y:F2}");
            }

            foreach (var localPos in _probePositions)
            {
                Vector3 globalProbePos = GlobalTransform * localPos;
                float waterHeight = Environment.Water.Instance.GetWaveHeightAt(globalProbePos, time);

                if (globalProbePos.Y < waterHeight)
                {
                    float depth = waterHeight - globalProbePos.Y;
                    Vector3 offset = globalProbePos - GlobalPosition;
                    Vector3 velocityAtPoint = LinearVelocity + AngularVelocity.Cross(offset);

                    // Buoyancy force upward, counteracted by damping to prevent oscillation
                    float upwardForce = depth * BuoyancyForce - velocityAtPoint.Y * WaterDamping;
                    upwardForce = Mathf.Max(upwardForce, 0.0f); // Upward only

                    Vector3 forceVector = Vector3.Up * upwardForce;
                    ApplyForce(forceVector, globalProbePos - GlobalPosition);

                    if (logged)
                    {
                        GD.Print($"  Probe local {localPos} global {globalProbePos.Y:F2} is below water {waterHeight:F2} (depth: {depth:F2}m). Force: {upwardForce:F1} N");
                    }
                }
            }
        }

        private void ApplySteeringAndThrust(float delta)
        {
            // Calculate direction to current waypoint
            Vector3 diff = _targetWaypoint - GlobalPosition;
            diff.Y = 0; // Flat 2D vector on water surface

            // Switch waypoint if we are close enough
            if (diff.Length() < WaypointThreshold)
            {
                _targetWaypoint = (_targetWaypoint == WaypointB) ? WaypointA : WaypointB;
                diff = _targetWaypoint - GlobalPosition;
                diff.Y = 0;
            }

            Vector3 targetDir = diff.Normalized();
            Vector3 forwardDir = -GlobalTransform.Basis.Z; // Godot forward is -Z

            // Angle difference between current direction and target direction
            float angleDiff = forwardDir.SignedAngleTo(targetDir, Vector3.Up);

            // Turn torque (P-controller with angular velocity damping)
            float torqueVal = angleDiff * SteeringForce - AngularVelocity.Y * SteeringDamping;
            ApplyTorque(Vector3.Up * torqueVal);

            // Forward thrust (only thrust forward if we are roughly facing the target)
            float alignment = forwardDir.Dot(targetDir);
            if (alignment > 0.5f)
            {
                Vector3 thrust = forwardDir * EngineForce * alignment;
                ApplyCentralForce(thrust);
            }
        }
    }
}
