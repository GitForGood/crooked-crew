using Godot;
using System;
using System.Collections.Generic;

namespace CrookedCrew.Autoload
{
    public partial class NetworkManager : Node
    {
        public static NetworkManager Instance { get; private set; }

        [Signal] public delegate void ConnectionSuccessEventHandler();
        [Signal] public delegate void ConnectionFailedEventHandler();
        [Signal] public delegate void PlayerListUpdatedEventHandler();

        public const int DefaultPort = 25565;
        public Dictionary<int, string> Players = new();
        public string LocalPlayerName { get; set; } = "Sailor";

        public override void _EnterTree()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                QueueFree();
            }
        }

        public override void _Ready()
        {
            Multiplayer.PeerConnected += OnPeerConnected;
            Multiplayer.PeerDisconnected += OnPeerDisconnected;
            Multiplayer.ConnectedToServer += OnConnectedToServer;
            Multiplayer.ConnectionFailed += OnConnectionFailed;
            Multiplayer.ServerDisconnected += OnServerDisconnected;
        }

        public Error HostGame(int port = DefaultPort)
        {
            var peer = new ENetMultiplayerPeer();
            var error = peer.CreateServer(port, 4); // Max 4 players
            if (error != Error.Ok)
            {
                GD.PrintErr($"Failed to start server: {error}");
                return error;
            }

            Multiplayer.MultiplayerPeer = peer;
            Players.Clear();
            Players[1] = LocalPlayerName; // Server is always ID 1

            GD.Print($"Server started on port {port}.");
            EmitSignal(SignalName.PlayerListUpdated);

            // Load main gameplay scene
            GetTree().ChangeSceneToFile("res://src/World/MainWorld.tscn");

            return Error.Ok;
        }

        public Error JoinGame(string address, int port = DefaultPort)
        {
            if (string.IsNullOrEmpty(address)) address = "127.0.0.1";

            var peer = new ENetMultiplayerPeer();
            var error = peer.CreateClient(address, port);
            if (error != Error.Ok)
            {
                GD.PrintErr($"Failed to initialize client: {error}");
                return error;
            }

            Multiplayer.MultiplayerPeer = peer;
            Players.Clear();

            GD.Print($"Connecting to {address}:{port}...");
            return Error.Ok;
        }

        public void Disconnect()
        {
            if (Multiplayer.MultiplayerPeer != null)
            {
                if (Multiplayer.MultiplayerPeer is ENetMultiplayerPeer enetPeer)
                {
                    enetPeer.Close();
                }
                Multiplayer.MultiplayerPeer = null;
            }
            Players.Clear();
            GetTree().ChangeSceneToFile("res://src/UI/LobbyMenu.tscn");
        }

        private void OnPeerConnected(long id)
        {
            GD.Print($"Peer connected: {id}");
            if (Multiplayer.IsServer())
            {
                // Register local name
                Rpc(MethodName.RegisterPlayer, (int)id, $"Player {id}");

                // Send new player all current registrations
                foreach (var player in Players)
                {
                    RpcId((int)id, MethodName.RegisterPlayer, player.Key, player.Value);
                }
            }
        }

        private void OnPeerDisconnected(long id)
        {
            GD.Print($"Peer disconnected: {id}");
            if (Players.ContainsKey((int)id))
            {
                Players.Remove((int)id);
                EmitSignal(SignalName.PlayerListUpdated);
            }
        }

        private void OnConnectedToServer()
        {
            GD.Print("Connected to server successfully!");
            // Register local name on server
            Rpc(MethodName.RegisterPlayer, Multiplayer.GetUniqueId(), LocalPlayerName);
            EmitSignal(SignalName.ConnectionSuccess);
        }

        private void OnConnectionFailed()
        {
            GD.PrintErr("Connection to server failed.");
            Disconnect();
            EmitSignal(SignalName.ConnectionFailed);
        }

        private void OnServerDisconnected()
        {
            GD.Print("Server disconnected.");
            Disconnect();
        }

        [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
        private void RegisterPlayer(int id, string name)
        {
            Players[id] = name;
            GD.Print($"Player registered: {name} (ID: {id})");
            EmitSignal(SignalName.PlayerListUpdated);
        }
    }
}
