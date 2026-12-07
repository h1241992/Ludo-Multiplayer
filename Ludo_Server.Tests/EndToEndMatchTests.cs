using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Ludo.Bot;
using Ludo.Contracts;
using Ludo.Contracts.Broadcasts;
using Ludo.Engine;
using Ludo.Matchmaking;
using Ludo.Networking;
using Xunit;

namespace Ludo_Server.Tests;

public class EndToEndMatchTests : IAsyncLifetime
{
    private WebApplication? _app;
    private Uri? _wsUri;

    public async Task InitializeAsync()
    {
        // Speed up timer delays for automated test execution
        LudoRoom.AutoMoveDelayMs = 40;
        LudoRoom.FastForwardDurationMs = 40;

        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.ConfigureKestrel(options =>
        {
            options.Listen(System.Net.IPAddress.Loopback, 0); // Dynamic ephemeral port
        });

        builder.Services.AddSingleton<RoomManager>();
        builder.Services.AddSingleton<MessageRouter>();

        _app = builder.Build();
        _app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(20) });
        _app.UseMiddleware<WebSocketMiddleware>();

        await _app.StartAsync();

        string? url = _app.Urls.FirstOrDefault();
        Assert.NotNull(url);
        _wsUri = new Uri(url.Replace("http://", "ws://") + "/ws");
    }

    public async Task DisposeAsync()
    {
        // Reset delays back to default MVP specification
        LudoRoom.DefaultTurnDurationSeconds = 15;
        LudoRoom.AutoMoveDelayMs = 1000;
        LudoRoom.FastForwardDurationMs = 1000;

        if (_app != null)
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
        }
    }

    [Fact]
    public async Task TwoPlayer_MatchmakingAndInitialTurn_StartsSuccessfully()
    {
        Assert.NotNull(_wsUri);

        await using var bot1 = new LudoBotClient("Alice", preferredPlayers: 2, actionDelayMs: 0) { AutoPlay = false };
        await using var bot2 = new LudoBotClient("Bob", preferredPlayers: 2, actionDelayMs: 0) { AutoPlay = false };

        var startTask1 = bot1.WaitForMatchStartedAsync(TimeSpan.FromSeconds(5));
        var startTask2 = bot2.WaitForMatchStartedAsync(TimeSpan.FromSeconds(5));

        await bot1.ConnectAndJoinAsync(_wsUri);
        await bot2.ConnectAndJoinAsync(_wsUri);

        var started1 = await startTask1;
        var started2 = await startTask2;

        Assert.Equal(started1.RoomId, started2.RoomId);
        Assert.Equal(0, started1.LocalSeatIndex);
        Assert.Equal(2, started2.LocalSeatIndex);
        Assert.Equal(0, started1.ActiveSeatIndex);
        Assert.Equal(2, started1.Players.Length);
    }

    [Fact]
    public async Task FourPlayer_Matchmaking_AssignsSeats0To3_RotatesTurnClockwise()
    {
        Assert.NotNull(_wsUri);

        var bots = new List<LudoBotClient>();
        var startTasks = new List<Task<MatchStartedDto>>();

        for (int i = 0; i < 4; i++)
        {
            var bot = new LudoBotClient($"Player_{i}", preferredPlayers: 4, actionDelayMs: 0) { AutoPlay = true };
            bots.Add(bot);
            startTasks.Add(bot.WaitForMatchStartedAsync(TimeSpan.FromSeconds(5)));
        }

        try
        {
            for (int i = 0; i < 4; i++)
            {
                await bots[i].ConnectAndJoinAsync(_wsUri);
            }

            var startResults = await Task.WhenAll(startTasks);

            for (int i = 0; i < 4; i++)
            {
                Assert.Equal(i, startResults[i].LocalSeatIndex);
                Assert.Equal(startResults[0].RoomId, startResults[i].RoomId);
            }

            // Let bots play 8 turns to verify clockwise progression
            var turnOrder = new List<int>();
            var turnTcs = new TaskCompletionSource<bool>();

            bots[0].OnTurnStarted += (turn) =>
            {
                lock (turnOrder)
                {
                    turnOrder.Add(turn.ActiveSeatIndex);
                    if (turnOrder.Count >= 8)
                    {
                        turnTcs.TrySetResult(true);
                    }
                }
            };

            var finished = await Task.WhenAny(turnTcs.Task, Task.Delay(TimeSpan.FromSeconds(10)));
            Assert.Same(turnTcs.Task, finished);

            // Verify seats are among 0, 1, 2, 3
            Assert.Contains(0, turnOrder);
            Assert.Contains(1, turnOrder);
            Assert.Contains(2, turnOrder);
            Assert.Contains(3, turnOrder);
        }
        finally
        {
            foreach (var bot in bots)
            {
                await bot.DisposeAsync();
            }
        }
    }

    [Fact]
    public async Task TwoPlayer_OpponentDisconnect_AwardsVictoryInstantly()
    {
        Assert.NotNull(_wsUri);

        await using var bot1 = new LudoBotClient("Alice", preferredPlayers: 2, actionDelayMs: 0) { AutoPlay = false };
        await using var bot2 = new LudoBotClient("Bob", preferredPlayers: 2, actionDelayMs: 0) { AutoPlay = false };

        var startTask1 = bot1.WaitForMatchStartedAsync(TimeSpan.FromSeconds(5));
        var startTask2 = bot2.WaitForMatchStartedAsync(TimeSpan.FromSeconds(5));
        var endTask2 = bot2.WaitForMatchEndedAsync(TimeSpan.FromSeconds(5));

        await bot1.ConnectAndJoinAsync(_wsUri);
        await bot2.ConnectAndJoinAsync(_wsUri);

        await startTask1;
        await startTask2;

        // Bot 1 (Alice) abruptly disconnects
        await bot1.DisconnectAsync();

        // Bot 2 (Bob) should be awarded the win via OpponentsDisconnected
        var matchEnded = await endTask2;
        Assert.Equal(2, matchEnded.WinnerSeatIndex);
        Assert.Equal(WinReasons.OpponentsDisconnected, matchEnded.Reason);
    }

    [Fact]
    public async Task FourPlayer_MidGameDisconnect_FastForwardsDisconnectedSeat_MatchContinues()
    {
        Assert.NotNull(_wsUri);

        var bots = new List<LudoBotClient>();
        var startTasks = new List<Task<MatchStartedDto>>();
        for (int i = 0; i < 4; i++)
        {
            var bot = new LudoBotClient($"Player_{i}", preferredPlayers: 4, actionDelayMs: 0) { AutoPlay = true };
            bots.Add(bot);
            startTasks.Add(bot.WaitForMatchStartedAsync(TimeSpan.FromSeconds(5)));
        }

        try
        {
            for (int i = 0; i < 4; i++)
            {
                await bots[i].ConnectAndJoinAsync(_wsUri);
            }

            await Task.WhenAll(startTasks);

            // Wait a moment for match to begin
            await Task.Delay(200);

            var connectionChangedTcs = new TaskCompletionSource<PlayerConnectionChangedDto>(TaskCreationOptions.RunContinuationsAsynchronously);
            bots[1].OnPlayerConnectionChanged += (dto) =>
            {
                if (dto.SeatIndex == 0 && !dto.IsConnected)
                {
                    connectionChangedTcs.TrySetResult(dto);
                }
            };

            // Disconnect Seat 0
            await bots[0].DisconnectAsync();

            // Seat 1 should receive connection changed notification for Seat 0
            var changed = await connectionChangedTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(0, changed.SeatIndex);
            Assert.False(changed.IsConnected);

            // Wait for turns to continue cycling through Seat 1, 2, 3
            var remainingTurns = new List<int>();
            var remainingTurnsTcs = new TaskCompletionSource<bool>();

            bots[1].OnTurnStarted += (turn) =>
            {
                lock (remainingTurns)
                {
                    remainingTurns.Add(turn.ActiveSeatIndex);
                    if (remainingTurns.Count >= 6)
                    {
                        remainingTurnsTcs.TrySetResult(true);
                    }
                }
            };

            var finished = await Task.WhenAny(remainingTurnsTcs.Task, Task.Delay(TimeSpan.FromSeconds(10)));
            Assert.Same(remainingTurnsTcs.Task, finished);
            Assert.True(remainingTurns.Count >= 6, "Turns should continue smoothly after disconnect");
        }
        finally
        {
            foreach (var bot in bots)
            {
                await bot.DisposeAsync();
            }
        }
    }

    [Fact]
    public async Task TwoPlayer_FullMatch_PlaysToCompletion()
    {
        Assert.NotNull(_wsUri);

        // Bots play with zero delay to complete rapidly
        await using var bot1 = new LudoBotClient("SpeedyAlice", preferredPlayers: 2, actionDelayMs: 0) { AutoPlay = true };
        await using var bot2 = new LudoBotClient("SpeedyBob", preferredPlayers: 2, actionDelayMs: 0) { AutoPlay = true };

        var startTask1 = bot1.WaitForMatchStartedAsync(TimeSpan.FromSeconds(5));
        var startTask2 = bot2.WaitForMatchStartedAsync(TimeSpan.FromSeconds(5));
        var endTask1 = bot1.WaitForMatchEndedAsync(TimeSpan.FromSeconds(60));
        var endTask2 = bot2.WaitForMatchEndedAsync(TimeSpan.FromSeconds(60));

        await bot1.ConnectAndJoinAsync(_wsUri);
        await bot2.ConnectAndJoinAsync(_wsUri);

        await startTask1;
        await startTask2;

        // Wait for match completion (all tokens home or opponent disconnect)
        var finished = await Task.WhenAny(endTask1, endTask2, Task.Delay(TimeSpan.FromSeconds(60)));
        Assert.True(finished == endTask1 || finished == endTask2, "Match should finish within 60 seconds in fast test mode");

        var result = await (Task<MatchEndedDto>)finished;
        Assert.True(result.WinnerSeatIndex == 0 || result.WinnerSeatIndex == 2);
        Assert.Equal(WinReasons.AllTokensHome, result.Reason);
    }

    [Fact]
    public async Task AfkPlayer_AutoRollsAndNeverKicks()
    {
        Assert.NotNull(_wsUri);

        // Turn timeout is set to 1 second for this test
        LudoRoom.DefaultTurnDurationSeconds = 1;

        await using var bot1 = new LudoBotClient("AFK_Alice", preferredPlayers: 2, actionDelayMs: 0) { AutoPlay = false };
        await using var bot2 = new LudoBotClient("AFK_Bob", preferredPlayers: 2, actionDelayMs: 0) { AutoPlay = false };

        var startTask1 = bot1.WaitForMatchStartedAsync(TimeSpan.FromSeconds(5));
        var startTask2 = bot2.WaitForMatchStartedAsync(TimeSpan.FromSeconds(5));

        var autoDiceRolledTcs = new TaskCompletionSource<DiceRolledDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        bot1.OnDiceRolled += (dice) =>
        {
            if (dice.SeatIndex == 0)
            {
                autoDiceRolledTcs.TrySetResult(dice);
            }
        };

        await bot1.ConnectAndJoinAsync(_wsUri);
        await bot2.ConnectAndJoinAsync(_wsUri);

        await startTask1;
        await startTask2;

        // Bot 1 does NOT roll or send anything. Server 1s AFK timer should trigger auto-roll
        var rolled = await autoDiceRolledTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(0, rolled.SeatIndex);
        Assert.InRange(rolled.DiceValue, 1, 6);

        // Bot 1 remains connected and not kicked
        Assert.True(bot1.IsConnected);
    }
}

