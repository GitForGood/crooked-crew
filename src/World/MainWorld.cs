using Godot;
using System;

namespace CrookedCrew.World
{
    public partial class MainWorld : Node3D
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

            // Setup MultiplayerSpawner programmatically
            var spawner = GetNode<MultiplayerSpawner>("MultiplayerSpawner");
            spawner.SpawnPath = _playersNode.GetPath();
            spawner.AddSpawnableScene("res://src/Player/Player.tscn");

            // Update UI overlay info
            UpdateUIOverlay();

            if (Multiplayer.HasMultiplayerPeer() && !Multiplayer.IsServer())
            {
                // Clients do not spawn players, they wait for Server to replicate them
                return;
            }

            // Server or Singleplayer: spawn local player
            SpawnPlayer(1);

            // Server: spawn already connected peers
            if (Multiplayer.HasMultiplayerPeer())
            {
                foreach (int peerId in Autoload.NetworkManager.Instance.Players.Keys)
                {
                    if (peerId != 1)
                    {
                        SpawnPlayer(peerId);
                    }
                }

                // Listen for new connections/disconnections
                Multiplayer.PeerConnected += OnPeerConnected;
                Multiplayer.PeerDisconnected += OnPeerDisconnected;
            }
        }

        public override void _ExitTree()
        {
            if (Multiplayer.HasMultiplayerPeer())
            {
                Multiplayer.PeerConnected -= OnPeerConnected;
                Multiplayer.PeerDisconnected -= OnPeerDisconnected;
            }
        }

        private void OnPeerConnected(long id)
        {
            SpawnPlayer((int)id);
            UpdateUIOverlay();
        }

        private void OnPeerDisconnected(long id)
        {
            if (_playersNode.HasNode(id.ToString()))
            {
                _playersNode.GetNode(id.ToString()).QueueFree();
            }
            UpdateUIOverlay();
        }

        private void SpawnPlayer(int peerId)
        {
            if (_playersNode.HasNode(peerId.ToString())) return;

            var player = _playerScene.Instantiate<Player.Player>();
            player.Name = peerId.ToString();

            // Calculate spawn position on the boat deck
            // Spread players out slightly on the deck
            float offsetX = (peerId % 2 == 0) ? 1.5f : -1.5f;
            float offsetZ = (peerId > 2) ? 3.0f : -3.0f;
            Vector3 spawnOffset = new Vector3(offsetX, 1.2f, offsetZ);

            player.GlobalPosition = _boat.GlobalPosition + _boat.GlobalTransform.Basis * spawnOffset;

            _playersNode.AddChild(player, true);
        }

        private void UpdateUIOverlay()
        {
            if (!Multiplayer.HasMultiplayerPeer())
            {
                _uiLabel.Text = "Mode: Singleplayer (Offline)";
                return;
            }

            string mode = Multiplayer.IsServer() ? "Host" : "Client";
            int count = Autoload.NetworkManager.Instance.Players.Count;
            _uiLabel.Text = $"Mode: Multiplayer {mode} | Crew Size: {count}/4\nPress ESC to free mouse. Press Q to return to menu.";
        }

        public override void _Input(InputEvent @event)
        {
            if (Input.IsKeyPressed(Key.Q))
            {
                // Disconnect and return to main menu
                Autoload.NetworkManager.Instance.Disconnect();
            }
        }
    }
}
