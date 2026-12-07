using System;
using System.IO;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Ludo.Matchmaking;

namespace Ludo.Networking;

public class WebSocketMiddleware
{
    private readonly RequestDelegate _next;
    private readonly MessageRouter _router;
    private readonly RoomManager _roomManager;

    public WebSocketMiddleware(RequestDelegate next, MessageRouter router, RoomManager roomManager)
    {
        _next = next;
        _router = router ?? throw new ArgumentNullException(nameof(router));
        _roomManager = roomManager ?? throw new ArgumentNullException(nameof(roomManager));
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path == "/ws")
        {
            if (context.WebSockets.IsWebSocketRequest)
            {
                using var webSocket = await context.WebSockets.AcceptWebSocketAsync();
                string playerId = $"p_{Guid.NewGuid():N}"[..10];
                using var connection = new PlayerConnection(webSocket, playerId);

                Console.WriteLine($"[WebSocketMiddleware] Connection established for player {playerId}");

                try
                {
                    await ReceiveLoopAsync(connection);
                }
                catch (WebSocketException ex)
                {
                    Console.WriteLine($"[WebSocketMiddleware] WebSocket disconnected abruptly for {playerId}: {ex.Message}");
                }
                catch (OperationCanceledException)
                {
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[WebSocketMiddleware] Unexpected connection error for {playerId}: {ex.Message}");
                }
                finally
                {
                    Console.WriteLine($"[WebSocketMiddleware] Connection closed for player {playerId}");
                    await _roomManager.HandleDisconnectAsync(connection);
                }
                return;
            }
            else
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                await context.Response.WriteAsync("Expected WebSocket connection on /ws.");
                return;
            }
        }

        await _next(context);
    }

    private async Task ReceiveLoopAsync(PlayerConnection connection)
    {
        var buffer = new byte[4096];

        while (connection.Socket.State == WebSocketState.Open)
        {
            using var ms = new MemoryStream();
            WebSocketReceiveResult result;

            do
            {
                result = await connection.Socket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    await connection.Socket.CloseAsync(
                        WebSocketCloseStatus.NormalClosure,
                        "Closed by server",
                        CancellationToken.None);
                    return;
                }

                ms.Write(buffer, 0, result.Count);
            }
            while (!result.EndOfMessage);

            if (result.MessageType == WebSocketMessageType.Text)
            {
                byte[] messageBytes = ms.ToArray();
                await _router.RouteMessageAsync(connection, messageBytes);
            }
        }
    }
}

