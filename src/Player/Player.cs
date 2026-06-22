using Godot;
using System;

namespace CrookedCrew.Player
{
    public partial class Player : CharacterBody3D
    {
        [Export] public float Speed { get; set; } = 5.0f;
        [Export] public float JumpVelocity { get; set; } = 5.0f;
        [Export] public float MouseSensitivity { get; set; } = 0.003f;

        private float _gravity = 9.8f;
        private Node3D _cameraArm;
        private Camera3D _camera;

        private Vector3 _carriedVelocity = Vector3.Zero;
        private Vector3 _inputVelocity = Vector3.Zero;
        private bool _wasOnFloor = false;

        public bool IsLocalPlayer()
        {
            if (!Multiplayer.HasMultiplayerPeer()) return true;
            return GetMultiplayerAuthority() == Multiplayer.GetUniqueId();
        }

        public override void _Ready()
        {
            _cameraArm = GetNode<Node3D>("CameraArm");
            _camera = GetNode<Camera3D>("CameraArm/Camera3D");

            // Setup authority based on Node Name (which we set to Peer ID)
            if (Multiplayer.HasMultiplayerPeer() && int.TryParse(Name, out int peerId))
            {
                SetMultiplayerAuthority(peerId);
            }

            bool local = IsLocalPlayer();
            _camera.Current = local;

            if (local)
            {
                Input.MouseMode = Input.MouseModeEnum.Captured;
            }
            else
            {
                // Disable physics processing for remote players
                // We rely on MultiplayerSynchronizer to update position and rotation
                ProcessMode = ProcessModeEnum.Inherit;
            }

            // Apply unique color based on Peer ID
            ApplyPeerColor();

            // Set up MultiplayerSynchronizer config
            var sync = GetNodeOrNull<MultiplayerSynchronizer>("MultiplayerSynchronizer");
            if (sync != null)
            {
                sync.RootPath = GetPath();
                var config = new SceneReplicationConfig();
                config.AddProperty(".:global_position");
                config.AddProperty(".:global_rotation");
                config.AddProperty("CameraArm:rotation");
                sync.ReplicationConfig = config;
            }

            // Grab default gravity
            _gravity = (float)ProjectSettings.GetSetting("physics/3d/default_gravity", 9.8f);
        }

        private void ApplyPeerColor()
        {
            int id = 1;
            if (Multiplayer.HasMultiplayerPeer() && int.TryParse(Name, out int peerId))
            {
                id = peerId;
            }

            // Pick a color based on ID hash
            float r = (id * 17) % 255 / 255.0f;
            float g = (id * 31) % 255 / 255.0f;
            float b = (id * 47) % 255 / 255.0f;
            var color = new Color(r, g, b).Lightened(0.2f);

            var bodyMesh = GetNodeOrNull<MeshInstance3D>("BodyMesh");
            if (bodyMesh != null)
            {
                var mat = new StandardMaterial3D();
                mat.AlbedoColor = color;
                mat.Roughness = 0.5f;
                bodyMesh.MaterialOverride = mat;
            }
        }

        public override void _Input(InputEvent @event)
        {
            if (!IsLocalPlayer()) return;

            if (@event is InputEventMouseMotion mouseMotion && Input.MouseMode == Input.MouseModeEnum.Captured)
            {
                // Rotate player yaw
                RotateY(-mouseMotion.Relative.X * MouseSensitivity);

                // Rotate camera arm pitch
                Vector3 rot = _cameraArm.Rotation;
                rot.X = Mathf.Clamp(rot.X - mouseMotion.Relative.Y * MouseSensitivity, Mathf.DegToRad(-80), Mathf.DegToRad(80));
                _cameraArm.Rotation = rot;
            }
        }

        public override void _PhysicsProcess(double delta)
        {
            if (!IsLocalPlayer())
            {
                // Non-local players are moved by MultiplayerSynchronizer
                return;
            }

            Vector3 velocity = Velocity;
            bool onFloor = IsOnFloor();

            // Apply gravity
            if (!onFloor)
            {
                velocity.Y -= _gravity * (float)delta;
            }

            // Get input direction
            Vector2 inputDir = Vector2.Zero;
            if (Input.IsKeyPressed(Key.W) || Input.IsKeyPressed(Key.Up)) inputDir.Y -= 1.0f;
            if (Input.IsKeyPressed(Key.S) || Input.IsKeyPressed(Key.Down)) inputDir.Y += 1.0f;
            if (Input.IsKeyPressed(Key.A) || Input.IsKeyPressed(Key.Left)) inputDir.X -= 1.0f;
            if (Input.IsKeyPressed(Key.D) || Input.IsKeyPressed(Key.Right)) inputDir.X += 1.0f;
            inputDir = inputDir.Normalized();

            Vector3 direction = (Transform.Basis * new Vector3(inputDir.X, 0, inputDir.Y)).Normalized();
            Vector3 targetInputVel = direction * Speed;

            if (onFloor)
            {
                // Landed this frame
                if (!_wasOnFloor)
                {
                    _carriedVelocity = Vector3.Zero;
                    // Retain current relative horizontal velocity
                    Vector3 horiz = new Vector3(velocity.X, 0, velocity.Z) - GetPlatformVelocity();
                    _inputVelocity = horiz.LimitLength(Speed);
                }

                // Normal ground acceleration
                _inputVelocity = _inputVelocity.MoveToward(targetInputVel, Speed * 10.0f * (float)delta);

                // Jump
                if (Input.IsKeyPressed(Key.Space))
                {
                    _carriedVelocity = GetPlatformVelocity();
                    // Add jump velocity, plus upward platform velocity
                    velocity.Y = JumpVelocity + Mathf.Max(_carriedVelocity.Y, 0.0f);
                    _carriedVelocity.Y = 0; // Handled by Y velocity
                    onFloor = false; // Set to air immediately
                }
            }
            else
            {
                // Air control steering (slower than ground)
                float airControl = 3.0f;
                _inputVelocity = _inputVelocity.MoveToward(targetInputVel, airControl * (float)delta);

                // Air resistance slow decay of carried momentum
                _carriedVelocity = _carriedVelocity.MoveToward(Vector3.Zero, 0.5f * (float)delta);
            }

            // Combine horizontal input, carried platform velocity, and vertical velocity
            velocity.X = _inputVelocity.X + _carriedVelocity.X;
            velocity.Z = _inputVelocity.Z + _carriedVelocity.Z;

            Velocity = velocity;
            MoveAndSlide();

            _wasOnFloor = onFloor;

            // Toggle mouse capture
            if (Input.IsKeyPressed(Key.Escape))
            {
                Input.MouseMode = Input.MouseModeEnum.Visible;
            }
            if (Input.IsMouseButtonPressed(MouseButton.Left) && Input.MouseMode == Input.MouseModeEnum.Visible)
            {
                Input.MouseMode = Input.MouseModeEnum.Captured;
            }
        }
    }
}
