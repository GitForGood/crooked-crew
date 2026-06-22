using Godot;
using System;

namespace CrookedCrew.World
{
    public partial class TestingGround : Node3D
    {
        private PackedScene _playerScene = GD.Load<PackedScene>("res://src/Player/Player.tscn");
        private Node3D _playersNode;
        private RigidBody3D _boat;
        private Label _uiLabel;

        public override void _Ready()
        {
            _playersNode = GetNode<Node3D>("Players");
            _boat = GetNode<RigidBody3D>("Boat");
            _uiLabel = GetNode<Label>("CanvasLayer/Overlay/MarginContainer/VBoxContainer/ConnectionInfo");

            _uiLabel.Text = "Mode: Offline Testing Ground\nPress ESC to free mouse. Press Q to return to menu.";

            // Spawn single player character
            SpawnPlayer();
        }

        private void SpawnPlayer()
        {
            var player = _playerScene.Instantiate<Player.Player>();
            player.Name = "1"; // Default authority

            // Position player on boat deck
            Vector3 spawnOffset = new Vector3(0.0f, 1.2f, -2.0f);
            player.GlobalPosition = _boat.GlobalPosition + _boat.GlobalTransform.Basis * spawnOffset;

            _playersNode.AddChild(player);
        }

        public override void _Input(InputEvent @event)
        {
            if (Input.IsKeyPressed(Key.Q))
            {
                // Return to main menu
                GetTree().ChangeSceneToFile("res://src/UI/LobbyMenu.tscn");
            }
        }
    }
}
