using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Ludo.Contracts;

namespace Ludo_Server.Tests.TestHelpers;

public class TestWebSocket : WebSocket
{
    private WebSocketState _state = WebSocketState.Open;
    public ConcurrentQueue<byte[]> SentMessages { get; } = new();
    public ConcurrentQueue<WsEnvelopeDto> SentEnvelopes { get; } = new();

    public override WebSocketCloseStatus? CloseStatus => WebSocketCloseStatus.NormalClosure;
    public override string? CloseStatusDescription => "Closed";
    public override string? SubProtocol => null;
    public override WebSocketState State => _state;

    public override void Abort()
    {
        _state = WebSocketState.Aborted;
    }

    public override Task CloseAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken)
    {
        _state = WebSocketState.Closed;
        return Task.CompletedTask;
    }

    public override Task CloseOutputAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken)
    {
        _state = WebSocketState.CloseSent;
        return Task.CompletedTask;
    }

    public override void Dispose()
    {
        _state = WebSocketState.Closed;
    }

    public override Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken cancellationToken)
    {
        // Not used in server outbound tests
        return Task.FromResult(new WebSocketReceiveResult(0, WebSocketMessageType.Close, true));
    }

    public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType, bool endOfMessage, CancellationToken cancellationToken)
    {
        if (_state != WebSocketState.Open)
        {
            throw new WebSocketException(WebSocketError.InvalidState);
        }

        byte[] copy = new byte[buffer.Count];
        Array.Copy(buffer.Array!, buffer.Offset, copy, 0, buffer.Count);
        SentMessages.Enqueue(copy);

        try
        {
            var envelope = JsonSerializer.Deserialize<WsEnvelopeDto>(copy, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                PropertyNameCaseInsensitive = true
            });
            if (envelope != null)
            {
                SentEnvelopes.Enqueue(envelope);
            }
        }
        catch
        {
            // Ignore deserialize failure in test helper
        }

        return Task.CompletedTask;
    }

    public void SetState(WebSocketState state)
    {
        _state = state;
    }
}

