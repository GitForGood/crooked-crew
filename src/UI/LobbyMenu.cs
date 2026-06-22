using Godot;
using System;

namespace CrookedCrew.UI
{
    public partial class LobbyMenu : Control
    {
        private LineEdit _nameInput;
        private LineEdit _ipInput;
        private Button _hostButton;
        private Button _joinButton;
        private Button _offlineButton;
        private Label _statusLabel;

        public override void _Ready()
        {
            _nameInput = GetNode<LineEdit>("PanelContainer/MarginContainer/VBoxContainer/NameInput");
            _ipInput = GetNode<LineEdit>("PanelContainer/MarginContainer/VBoxContainer/IpInput");
            _hostButton = GetNode<Button>("PanelContainer/MarginContainer/VBoxContainer/HostButton");
            _joinButton = GetNode<Button>("PanelContainer/MarginContainer/VBoxContainer/JoinButton");
            _offlineButton = GetNode<Button>("PanelContainer/MarginContainer/VBoxContainer/OfflineButton");
            _statusLabel = GetNode<Label>("PanelContainer/MarginContainer/VBoxContainer/StatusLabel");

            // Setup button signals
            _hostButton.Pressed += OnHostPressed;
            _joinButton.Pressed += OnJoinPressed;
            _offlineButton.Pressed += OnOfflinePressed;

            // Hook network events for feedback
            Autoload.NetworkManager.Instance.ConnectionSuccess += OnConnectionSuccess;
            Autoload.NetworkManager.Instance.ConnectionFailed += OnConnectionFailed;

            // Load saved settings if any, or set default name
            _nameInput.Text = Autoload.NetworkManager.Instance.LocalPlayerName;
        }

        private void OnHostPressed()
        {
            UpdatePlayerName();
            _statusLabel.Text = "Starting host server...";
            var error = Autoload.NetworkManager.Instance.HostGame();
            if (error != Error.Ok)
            {
                _statusLabel.Text = $"Failed to host: {error}";
            }
        }

        private void OnJoinPressed()
        {
            UpdatePlayerName();
            string ip = _ipInput.Text.Trim();
            if (string.IsNullOrEmpty(ip))
            {
                ip = "127.0.0.1";
            }
            _statusLabel.Text = $"Connecting to {ip}...";
            var error = Autoload.NetworkManager.Instance.JoinGame(ip);
            if (error != Error.Ok)
            {
                _statusLabel.Text = $"Failed to initialize client: {error}";
            }
        }

        private void OnOfflinePressed()
        {
            _statusLabel.Text = "Loading Offline Testing Ground...";
            // Go directly to the single-player testing ground scene
            GetTree().ChangeSceneToFile("res://src/World/TestingGround.tscn");
        }

        private void UpdatePlayerName()
        {
            string name = _nameInput.Text.Trim();
            if (string.IsNullOrEmpty(name))
            {
                name = "Sailor";
            }
            Autoload.NetworkManager.Instance.LocalPlayerName = name;
        }

        private void OnConnectionSuccess()
        {
            _statusLabel.Text = "Connected! Loading world...";
            // Note: Server will change client scenes automatically via MultiplayerSpawner/Scene transition
            // or the client loads it when the server switches the scene.
            GetTree().ChangeSceneToFile("res://src/World/MainWorld.tscn");
        }

        private void OnConnectionFailed()
        {
            _statusLabel.Text = "Connection failed.";
        }
    }
}
