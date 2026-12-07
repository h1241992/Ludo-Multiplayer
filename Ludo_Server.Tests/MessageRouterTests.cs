using System.Text.Json;
using System.Threading.Tasks;
using Ludo.Contracts;
using Ludo.Contracts.Requests;
using Ludo.Matchmaking;
using Ludo.Networking;
using Ludo_Server.Tests.TestHelpers;
using Xunit;

namespace Ludo_Server.Tests;

public class MessageRouterTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    [Fact]
    public async Task RouteMessage_JoinMatch_RoutesToRoomManager()
    {
        var roomManager = new RoomManager();
        var router = new MessageRouter(roomManager);
        var ws = new TestWebSocket();
        var conn = new PlayerConnection(ws, "p_1");

        var envelope = WsEnvelopeDto.Create(EventTypes.JoinMatch, new JoinMatchRequestDto
        {
            DisplayName = "TestPlayer",
            PreferredPlayers = 2
        });
        byte[] payload = JsonSerializer.SerializeToUtf8Bytes(envelope, JsonOptions);

        await router.RouteMessageAsync(conn, payload);

        // Player should have display name set
        Assert.Equal("TestPlayer", conn.DisplayName);
    }

    [Fact]
    public async Task RouteMessage_RollDice_WhenNotInRoom_ReturnsInvalidStateError()
    {
        var roomManager = new RoomManager();
        var router = new MessageRouter(roomManager);
        var ws = new TestWebSocket();
        var conn = new PlayerConnection(ws, "p_1");

        var envelope = WsEnvelopeDto.Create(EventTypes.RollDice, new RollDiceRequestDto());
        byte[] payload = JsonSerializer.SerializeToUtf8Bytes(envelope, JsonOptions);

        await router.RouteMessageAsync(conn, payload);

        Assert.Contains(ws.SentEnvelopes, e => e.EventType == EventTypes.Error);
    }

    [Fact]
    public async Task RouteMessage_UnknownEventType_ReturnsError()
    {
        var roomManager = new RoomManager();
        var router = new MessageRouter(roomManager);
        var ws = new TestWebSocket();
        var conn = new PlayerConnection(ws, "p_1");

        var envelope = new WsEnvelopeDto { EventType = "UnknownAction", Timestamp = 12345 };
        byte[] payload = JsonSerializer.SerializeToUtf8Bytes(envelope, JsonOptions);

        await router.RouteMessageAsync(conn, payload);

        Assert.Contains(ws.SentEnvelopes, e => e.EventType == EventTypes.Error);
    }
}

