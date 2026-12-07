using System;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Ludo.Contracts;
using Ludo.Contracts.Broadcasts;

namespace Ludo.Networking;

public class PlayerConnection : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private bool _disposed;

    public WebSocket Socket { get; }
    public string PlayerId { get; }
    public string DisplayName { get; set; } = "Player";
    public string? RoomId { get; set; }
    public int SeatIndex { get; set; } = -1;
    public bool IsConnected { get; set; } = true;

    public PlayerConnection(WebSocket socket, string playerId)
    {
        Socket = socket ?? throw new ArgumentNullException(nameof(socket));
        PlayerId = playerId ?? throw new ArgumentNullException(nameof(playerId));
    }

    /// <summary>
    /// Thread-safe send of raw UTF-8 bytes with a 3-second write timeout to prevent slow/stalled sockets
    /// from blocking the game room.
    /// </summary>
    public async Task<bool> SendBytesAsync(byte[] buffer, CancellationToken ct = default)
    {
        if (_disposed || Socket.State != WebSocketState.Open)
        {
            return false;
        }

        bool lockAcquired = false;
        try
        {
            // Acquire per-socket send lock with 3-second timeout
            lockAcquired = await _sendLock.WaitAsync(TimeSpan.FromSeconds(3), ct);
            if (!lockAcquired)
            {
                Console.WriteLine($"[PlayerConnection] Send lock timeout for player {PlayerId}");
                return false;
            }

            if (Socket.State != WebSocketState.Open)
            {
                return false;
            }

            await Socket.SendAsync(
                new ArraySegment<byte>(buffer),
                WebSocketMessageType.Text,
                endOfMessage: true,
                ct);

            return true;
        }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or ObjectDisposedException)
        {
            Console.WriteLine($"[PlayerConnection] Error sending to player {PlayerId}: {ex.Message}");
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

    /// <summary>
    /// Wraps data into a WsEnvelopeDto, serializes to JSON, and sends over the socket.
    /// </summary>
    public Task<bool> SendEventAsync<T>(string eventType, T data, CancellationToken ct = default)
    {
        var envelope = WsEnvelopeDto.Create(eventType, data);
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(envelope, JsonOptions);
        return SendBytesAsync(bytes, ct);
    }

    /// <summary>
    /// Sends a unicast error message to this player.
    /// </summary>
    public Task<bool> SendErrorAsync(string errorCode, string message, CancellationToken ct = default)
    {
        var errorDto = new ErrorDto
        {
            ErrorCode = errorCode,
            Message = message
        };
        return SendEventAsync(EventTypes.Error, errorDto, ct);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            try
            {
                if (Socket.State == WebSocketState.Open || Socket.State == WebSocketState.CloseReceived)
                {
                    Socket.Dispose();
                }
            }
            catch
            {
                // Ignore disposal errors
            }
            _sendLock.Dispose();
        }
    }
}

