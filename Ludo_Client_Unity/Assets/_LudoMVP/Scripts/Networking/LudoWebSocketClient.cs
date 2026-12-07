using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Ludo.Networking
{
    public class LudoWebSocketClient : MonoBehaviour
    {
        [Header("Connection Settings")]
        [SerializeField] private string _serverUrl = "ws://localhost:5000/ws";

        private ClientWebSocket _clientWebSocket;
        private CancellationTokenSource _cts;
        private readonly SemaphoreSlim _sendLock = new(1, 1);
        private bool _isConnecting;

        public string ServerUrl
        {
            get => _serverUrl;
            set => _serverUrl = value;
        }

        public bool IsConnected => _clientWebSocket != null && _clientWebSocket.State == WebSocketState.Open;

        public event Action OnConnected;
        public event Action OnDisconnected;
        public event Action<string> OnMessageReceived;
        public event Action<string> OnError;

        public async Task ConnectAsync(string url = null)
        {
            if (IsConnected || _isConnecting) return;

            string targetUrl = !string.IsNullOrEmpty(url) ? url : _serverUrl;
            _isConnecting = true;

            try
            {
                _cts?.Cancel();
                _cts?.Dispose();
                _cts = new CancellationTokenSource();

                _clientWebSocket?.Dispose();
                _clientWebSocket = new ClientWebSocket();

                Debug.Log($"[LudoWebSocketClient] Connecting to {targetUrl}...");
                await _clientWebSocket.ConnectAsync(new Uri(targetUrl), _cts.Token);

                Debug.Log("[LudoWebSocketClient] Connected successfully!");
                MainThreadDispatcher.Enqueue(() => OnConnected?.Invoke());

                _ = ReceiveLoopAsync(_cts.Token);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LudoWebSocketClient] Connection failed: {ex.Message}");
                MainThreadDispatcher.Enqueue(() => OnError?.Invoke(ex.Message));
                MainThreadDispatcher.Enqueue(() => OnDisconnected?.Invoke());
            }
            finally
            {
                _isConnecting = false;
            }
        }

        public async Task<bool> SendJsonAsync(string json)
        {
            if (!IsConnected)
            {
                Debug.LogWarning("[LudoWebSocketClient] Cannot send: WebSocket is not open.");
                return false;
            }

            bool lockAcquired = false;
            try
            {
                lockAcquired = await _sendLock.WaitAsync(TimeSpan.FromSeconds(3));
                if (!lockAcquired)
                {
                    Debug.LogWarning("[LudoWebSocketClient] Send lock timeout.");
                    return false;
                }

                if (!IsConnected) return false;

                byte[] bytes = Encoding.UTF8.GetBytes(json);
                await _clientWebSocket.SendAsync(
                    new ArraySegment<byte>(bytes),
                    WebSocketMessageType.Text,
                    endOfMessage: true,
                    CancellationToken.None);

                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LudoWebSocketClient] Send failed: {ex.Message}");
                return false;
            }
            finally
            {
                if (lockAcquired)
                {
                    _sendLock.Release();
                }
            }
        }

        private async Task ReceiveLoopAsync(CancellationToken ct)
        {
            var buffer = new byte[4096];

            try
            {
                while (_clientWebSocket != null && _clientWebSocket.State == WebSocketState.Open && !ct.IsCancellationRequested)
                {
                    using var ms = new MemoryStream();
                    WebSocketReceiveResult result;

                    do
                    {
                        result = await _clientWebSocket.ReceiveAsync(new ArraySegment<byte>(buffer), ct);
                        if (result.MessageType == WebSocketMessageType.Close)
                        {
                            await _clientWebSocket.CloseAsync(
                                WebSocketCloseStatus.NormalClosure,
                                "Closed by server",
                                CancellationToken.None);
                            MainThreadDispatcher.Enqueue(() => OnDisconnected?.Invoke());
                            return;
                        }

                        ms.Write(buffer, 0, result.Count);
                    }
                    while (!result.EndOfMessage);

                    if (result.MessageType == WebSocketMessageType.Text)
                    {
                        string json = Encoding.UTF8.GetString(ms.ToArray());
                        MainThreadDispatcher.Enqueue(() => OnMessageReceived?.Invoke(json));
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Clean cancellation
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LudoWebSocketClient] Receive loop error: {ex.Message}");
            }
            finally
            {
                MainThreadDispatcher.Enqueue(() => OnDisconnected?.Invoke());
            }
        }

        public async Task DisconnectAsync()
        {
            _cts?.Cancel();

            if (_clientWebSocket != null && _clientWebSocket.State == WebSocketState.Open)
            {
                try
                {
                    await _clientWebSocket.CloseAsync(
                        WebSocketCloseStatus.NormalClosure,
                        "Client disconnect",
                        CancellationToken.None);
                }
                catch
                {
                    // Ignore close exceptions
                }
            }

            _clientWebSocket?.Dispose();
            _clientWebSocket = null;
        }

        private void OnDestroy()
        {
            _ = DisconnectAsync();
            _sendLock.Dispose();
        }
    }
}

