using ConsoleApp1.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace ConsoleApp1.Services
{
    public class P2PNetworkService
    {
        private readonly int _port;
        private List<PeerInfo> _peers;
        private readonly BlockChaineService _blockChaineService;

        public P2PNetworkService(int port, BlockChaineService blockChaineService, List<PeerInfo> peers)
        {
            this._port = port;
            this._blockChaineService = blockChaineService;
            this._peers = peers ?? new List<PeerInfo>();
        }
        public void Start()
        {
            Task.Run(StartServerAsync);

        }

        private async Task StartServerAsync()
        {
            var listener = new TcpListener(System.Net.IPAddress.Any, _port);
            listener.Start();
            Debug.WriteLine($"P2P Network Service started on port {_port}.");
            while (true)
            {
                var client = await listener.AcceptTcpClientAsync();
                Debug.WriteLine($"New peer connected: {client.Client.RemoteEndPoint}");
                _ = Task.Run(() => HandlePeerAsync(client));
            }
        }

        private async Task HandlePeerAsync(TcpClient client)
        {
            try
            {
                using var stream = client.GetStream();
                using var reader = new StreamReader(stream);
                var json = await reader.ReadLineAsync();
                if (json == null) return;

                var message = System.Text.Json.JsonSerializer.Deserialize<P2PMessage>(json);
                await CommandExecutor(message);
            }
            catch (Exception ex)
            {
                throw;
            }


        }

        private async Task CommandExecutor(P2PMessage message)
        {
            if (message.Type == "NEW_BLOCK")
            {
                var block = System.Text.Json.JsonSerializer.Deserialize<Block>(message.Data);
                if (block != null)
                {
                    _blockChaineService.TryAddBlockFromPeer(block);
                    Debug.WriteLine($"New block added from peer: {block.index}");
                }
            }
            if (message.Type == "REQUEST_CHAIN")
            {
                var chain = _blockChaineService.chain;
                var response = new P2PMessage("CHAIN_RESPONSE", System.Text.Json.JsonSerializer.Serialize(chain));
                var json = System.Text.Json.JsonSerializer.Serialize(response);
                foreach (var peer in _peers)
                {
                    await SendMessgeAsync(peer, json);
                }
            }
            if (message.Type == "CHAIN_RESPONSE")
            {
                var chain = System.Text.Json.JsonSerializer.Deserialize<List<Block>>(message.Data);
                if (chain != null)
                {
                    _blockChaineService.ResolveConflicts(chain);
                    Debug.WriteLine($"Chain replaced from peer ");
                }
            }

        }

        public async Task BroadcastBlockAsync(Block block)
        {
            var message = new P2PMessage("NEW_BLOCK", System.Text.Json.JsonSerializer.Serialize(block));
            var json = System.Text.Json.JsonSerializer.Serialize(message);
            foreach (var peer in _peers)
            {
                await SendMessgeAsync(peer, json);
            }
        }
        public async Task BroadcastMessageAsync(P2PMessage p2PMessage)
        {
            var json = System.Text.Json.JsonSerializer.Serialize(p2PMessage);
            foreach (var peer in _peers)
            {
                await SendMessgeAsync(peer, json);
            }
        }
        private async Task SendMessgeAsync(PeerInfo peer, string message)
        {

            try
            {
                using var client = new TcpClient(peer.Host, peer.Port);
                using var stream = client.GetStream();
                using var writer = new StreamWriter(stream) { AutoFlush = true };
                await writer.WriteLineAsync(message);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to send message to peer {peer.Host}:{peer.Port} - {ex.Message}");
            }
        }


    }
}
