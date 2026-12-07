using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Ludo.Contracts;
using Ludo.Contracts.Requests;
using Ludo.Engine;
using Ludo.Matchmaking;
using Ludo.Networking;
using Ludo_Server.Tests.TestHelpers;
using Xunit;

namespace Ludo_Server.Tests;

public class RoomConcurrencyAndFlowTests
{
    private static (PlayerConnection conn, TestWebSocket ws) CreatePlayer(string playerId, string name)
    {
        var ws = new TestWebSocket();
        var conn = new PlayerConnection(ws, playerId) { DisplayName = name };
        return (conn, ws);
    }

    [Fact]
    public async Task Matchmaking_TwoPlayer_AssignsSeat0AndSeat2_StartsGame()
    {
        var roomManager = new RoomManager();
        var (p1, ws1) = CreatePlayer("p1", "Alice");
        var (p2, ws2) = CreatePlayer("p2", "Bob");

        await roomManager.JoinMatchAsync(p1, new JoinMatchRequestDto { DisplayName = "Alice", PreferredPlayers = 2 });
        await roomManager.JoinMatchAsync(p2, new JoinMatchRequestDto { DisplayName = "Bob", PreferredPlayers = 2 });

        // Wait a brief moment for room start task
        await Task.Delay(50);

        Assert.Equal(1, roomManager.ActiveRoomCount);
        Assert.NotNull(p1.RoomId);
        Assert.NotNull(p2.RoomId);
        Assert.Equal(p1.RoomId, p2.RoomId);

        Assert.Equal(0, p1.SeatIndex);
        Assert.Equal(2, p2.SeatIndex);

        // Verify MatchStarted event was sent
        Assert.Contains(ws1.SentEnvelopes, e => e.EventType == EventTypes.MatchStarted);
        Assert.Contains(ws2.SentEnvelopes, e => e.EventType == EventTypes.MatchStarted);

        // Verify TurnStarted event was sent for seat 0
        Assert.Contains(ws1.SentEnvelopes, e => e.EventType == EventTypes.TurnStarted);
    }

    [Fact]
    public async Task Matchmaking_FourPlayer_AssignsSeats0To3_StartsGame()
    {
        var roomManager = new RoomManager();
        var players = Enumerable.Range(0, 4)
            .Select(i => CreatePlayer($"p{i}", $"Player_{i}"))
            .ToList();

        for (int i = 0; i < 4; i++)
        {
            await roomManager.JoinMatchAsync(players[i].conn, new JoinMatchRequestDto
            {
                DisplayName = $"Player_{i}",
                PreferredPlayers = 4
            });
        }

        await Task.Delay(50);

        Assert.Equal(1, roomManager.ActiveRoomCount);
        for (int i = 0; i < 4; i++)
        {
            Assert.Equal(i, players[i].conn.SeatIndex);
            Assert.Contains(players[i].ws.SentEnvelopes, e => e.EventType == EventTypes.MatchStarted);
        }
    }

    [Fact]
    public async Task Disconnect_SingleRemainingOpponent_AwardsVictory()
    {
        var room = new LudoRoom("test_room", 2);
        var (p1, ws1) = CreatePlayer("p1", "Alice");
        var (p2, ws2) = CreatePlayer("p2", "Bob");

        await room.StartGameAsync([p1, p2]);
        Assert.Equal(RoomState.WaitingForRoll, room.State);

        // Player 1 disconnects
        await room.HandleDisconnectAsync("p1");

        // Player 2 should be awarded victory immediately because only 1 player remains
        Assert.Equal(RoomState.GameOver, room.State);
        Assert.Contains(ws2.SentEnvelopes, e => e.EventType == EventTypes.MatchEnded);
    }

    [Fact]
    public async Task Disconnect_ActivePlayerInFourPlayerMatch_ContinuesWithFastForward()
    {
        var room = new LudoRoom("test_room_4", 4);
        var players = Enumerable.Range(0, 4)
            .Select(i => CreatePlayer($"p{i}", $"Player_{i}"))
            .ToList();

        await room.StartGameAsync(players.Select(p => p.conn).ToList());
        Assert.Equal(RoomState.WaitingForRoll, room.State);
        Assert.Equal(0, room.ActiveSeatIndex);

        // Active player (seat 0) disconnects
        await room.HandleDisconnectAsync("p0");

        // Game should NOT end because 3 players remain
        Assert.NotEqual(RoomState.GameOver, room.State);
        Assert.False(players[0].conn.IsConnected);

        // Disconnect event broadcast
        Assert.Contains(players[1].ws.SentEnvelopes, e => e.EventType == EventTypes.PlayerConnectionChanged);
    }

    [Fact]
    public async Task OutboundSendIsolation_ConcurrentSends_NeverThrows()
    {
        var (conn, ws) = CreatePlayer("p1", "Alice");
        byte[] testBytes = "{\"test\":true}"u8.ToArray();

        // Run 50 parallel sends to the same connection
        var tasks = Enumerable.Range(0, 50)
            .Select(_ => conn.SendBytesAsync(testBytes))
            .ToList();

        var results = await Task.WhenAll(tasks);

        Assert.All(results, Assert.True);
        Assert.Equal(50, ws.SentMessages.Count);
    }
}

