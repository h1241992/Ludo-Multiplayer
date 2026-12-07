using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Ludo.Contracts;
using Ludo.Contracts.Broadcasts;
using Ludo.Contracts.Shared;
using Ludo.Networking;

namespace Ludo.Engine;

public class LudoRoom : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public static int DefaultTurnDurationSeconds { get; set; } = 15;
    public static int FastForwardDurationMs { get; set; } = 1000;
    public static int AutoMoveDelayMs { get; set; } = 1000;

    private readonly SemaphoreSlim _roomLock = new(1, 1);
    private readonly TurnTimerService _timerService = new();
    private bool _disposed;

    public string RoomId { get; }
    public int RequiredPlayers { get; }
    public RoomState State { get; private set; } = RoomState.WaitingForPlayers;
    public List<PlayerConnection> Connections { get; } = new();
    public PlayerStateDto[] PlayerStates { get; private set; } = Array.Empty<PlayerStateDto>();
    public int[] ActiveSeats { get; private set; } = Array.Empty<int>();

    public int ActiveSeatIndex { get; private set; }
    public int ConsecutiveSixes { get; private set; }
    public int TurnStepId { get; private set; }

    public int LastDiceValue { get; private set; }
    public int[] LastValidTokenIds { get; private set; } = Array.Empty<int>();

    public Action<string>? OnRoomFinished { get; set; }

    public LudoRoom(string roomId, int requiredPlayers)
    {
        RoomId = roomId;
        RequiredPlayers = requiredPlayers;
    }

    /// <summary>
    /// Initializes players, seats, and starts the game.
    /// </summary>
    public async Task StartGameAsync(List<PlayerConnection> players)
    {
        await _roomLock.WaitAsync();
        try
        {
            Connections.Clear();
            Connections.AddRange(players);

            // Assign seats:
            // 2-player: Seat 0 (Red) and Seat 2 (Yellow)
            // 4-player: Seats 0, 1, 2, 3
            ActiveSeats = (RequiredPlayers == 2) ? new[] { 0, 2 } : new[] { 0, 1, 2, 3 };

            PlayerStates = new PlayerStateDto[RequiredPlayers];
            for (int i = 0; i < RequiredPlayers; i++)
            {
                var conn = Connections[i];
                int seat = ActiveSeats[i];
                conn.RoomId = RoomId;
                conn.SeatIndex = seat;

                PlayerStates[i] = new PlayerStateDto
                {
                    PlayerId = conn.PlayerId,
                    SeatIndex = seat,
                    DisplayName = conn.DisplayName,
                    IsConnected = true,
                    TokenSteps = new int[4] { -1, -1, -1, -1 }
                };
            }

            State = RoomState.WaitingForRoll;
            ActiveSeatIndex = ActiveSeats[0];
            ConsecutiveSixes = 0;
            TurnStepId = 0;

            // Broadcast MatchStarted with customized localSeatIndex per connection
            for (int i = 0; i < Connections.Count; i++)
            {
                var conn = Connections[i];
                var matchStarted = new MatchStartedDto
                {
                    RoomId = RoomId,
                    LocalSeatIndex = conn.SeatIndex,
                    ActiveSeatIndex = ActiveSeatIndex,
                    Players = PlayerStates
                };
                _ = conn.SendEventAsync(EventTypes.MatchStarted, matchStarted);
            }

            // Start the first turn
            await StartTurnInternalAsync();
        }
        finally
        {
            _roomLock.Release();
        }
    }

    private async Task StartTurnInternalAsync()
    {
        TurnStepId++;
        State = RoomState.WaitingForRoll;

        var activePlayer = Connections.FirstOrDefault(c => c.SeatIndex == ActiveSeatIndex);
        bool isConnected = activePlayer != null && activePlayer.IsConnected;
        int durationSeconds = isConnected ? DefaultTurnDurationSeconds : 1;
        int durationMs = isConnected ? (DefaultTurnDurationSeconds * 1000) : FastForwardDurationMs;

        var turnStarted = new TurnStartedDto
        {
            ActiveSeatIndex = ActiveSeatIndex,
            ConsecutiveSixes = ConsecutiveSixes,
            TurnDurationSeconds = durationSeconds
        };

        await BroadcastAsync(EventTypes.TurnStarted, turnStarted);

        int capturedTurnStepId = TurnStepId;
        _timerService.ScheduleTimer(capturedTurnStepId, durationMs, OnRollTimeoutAsync);
    }

    public async Task HandleRollDiceAsync(string playerId)
    {
        await _roomLock.WaitAsync();
        try
        {
            if (State != RoomState.WaitingForRoll)
            {
                var caller = Connections.FirstOrDefault(c => c.PlayerId == playerId);
                _ = caller?.SendErrorAsync(ErrorCodes.InvalidState, "Not waiting for dice roll.");
                return;
            }

            var activeConn = Connections.FirstOrDefault(c => c.SeatIndex == ActiveSeatIndex);
            if (activeConn == null || activeConn.PlayerId != playerId)
            {
                var caller = Connections.FirstOrDefault(c => c.PlayerId == playerId);
                _ = caller?.SendErrorAsync(ErrorCodes.NotYourTurn, "It is not your turn to roll.");
                return;
            }

            // Valid roll from active player
            _timerService.CancelCurrentTimer();
            TurnStepId++;

            int diceValue = Random.Shared.Next(1, 7);
            await ProcessRollInternalAsync(diceValue);
        }
        finally
        {
            _roomLock.Release();
        }
    }

    private async Task ProcessRollInternalAsync(int diceValue)
    {
        var activePlayerState = PlayerStates.First(p => p.SeatIndex == ActiveSeatIndex);
        var eval = LudoBoardEngine.EvaluateRoll(ActiveSeatIndex, activePlayerState.TokenSteps, diceValue, ConsecutiveSixes);

        ConsecutiveSixes = eval.ConsecutiveSixes;
        LastDiceValue = diceValue;
        LastValidTokenIds = eval.ValidTokenIds;

        int capturedTurnStepId = TurnStepId;

        if (eval.ThreeSixesPenalty)
        {
            var diceRolled = new DiceRolledDto
            {
                SeatIndex = ActiveSeatIndex,
                DiceValue = diceValue,
                ValidTokenIds = Array.Empty<int>(),
                IsAutoMove = false,
                ThreeSixesPenalty = true,
                MoveTimeoutSeconds = 0
            };
            await BroadcastAsync(EventTypes.DiceRolled, diceRolled);

            // Wait 1000ms delay, then pass turn
            _timerService.ScheduleTimer(capturedTurnStepId, AutoMoveDelayMs, OnPassTurnDelayTimeoutAsync);
        }
        else if (eval.ValidTokenIds.Length == 0)
        {
            var diceRolled = new DiceRolledDto
            {
                SeatIndex = ActiveSeatIndex,
                DiceValue = diceValue,
                ValidTokenIds = Array.Empty<int>(),
                IsAutoMove = false,
                ThreeSixesPenalty = false,
                MoveTimeoutSeconds = 0
            };
            await BroadcastAsync(EventTypes.DiceRolled, diceRolled);

            // Wait 1000ms delay, then pass turn
            _timerService.ScheduleTimer(capturedTurnStepId, AutoMoveDelayMs, OnPassTurnDelayTimeoutAsync);
        }
        else if (eval.ValidTokenIds.Length == 1)
        {
            var diceRolled = new DiceRolledDto
            {
                SeatIndex = ActiveSeatIndex,
                DiceValue = diceValue,
                ValidTokenIds = eval.ValidTokenIds,
                IsAutoMove = true,
                ThreeSixesPenalty = false,
                MoveTimeoutSeconds = 0
            };
            await BroadcastAsync(EventTypes.DiceRolled, diceRolled);

            // Wait 1000ms delay for dice animation, then auto-execute the single move
            _timerService.ScheduleTimer(capturedTurnStepId, AutoMoveDelayMs, OnAutoMoveDelayTimeoutAsync);
        }
        else
        {
            // Choice required (2-4 valid tokens)
            State = RoomState.WaitingForMove;

            var activeConn = Connections.FirstOrDefault(c => c.SeatIndex == ActiveSeatIndex);
            bool isConnected = activeConn != null && activeConn.IsConnected;
            int timeoutSeconds = isConnected ? DefaultTurnDurationSeconds : 1;
            int timeoutMs = isConnected ? (DefaultTurnDurationSeconds * 1000) : FastForwardDurationMs;

            var diceRolled = new DiceRolledDto
            {
                SeatIndex = ActiveSeatIndex,
                DiceValue = diceValue,
                ValidTokenIds = eval.ValidTokenIds,
                IsAutoMove = false,
                ThreeSixesPenalty = false,
                MoveTimeoutSeconds = timeoutSeconds
            };
            await BroadcastAsync(EventTypes.DiceRolled, diceRolled);

            _timerService.ScheduleTimer(capturedTurnStepId, timeoutMs, OnMoveTimeoutAsync);
        }
    }

    public async Task HandleSelectTokenAsync(string playerId, int tokenId)
    {
        await _roomLock.WaitAsync();
        try
        {
            if (State != RoomState.WaitingForMove)
            {
                var caller = Connections.FirstOrDefault(c => c.PlayerId == playerId);
                _ = caller?.SendErrorAsync(ErrorCodes.InvalidState, "Not waiting for token selection.");
                return;
            }

            var activeConn = Connections.FirstOrDefault(c => c.SeatIndex == ActiveSeatIndex);
            if (activeConn == null || activeConn.PlayerId != playerId)
            {
                var caller = Connections.FirstOrDefault(c => c.PlayerId == playerId);
                _ = caller?.SendErrorAsync(ErrorCodes.NotYourTurn, "It is not your turn to move.");
                return;
            }

            if (!LastValidTokenIds.Contains(tokenId))
            {
                var caller = Connections.FirstOrDefault(c => c.PlayerId == playerId);
                _ = caller?.SendErrorAsync(ErrorCodes.InvalidTokenSelection, $"Token {tokenId} is not in validTokenIds.");
                return;
            }

            _timerService.CancelCurrentTimer();
            TurnStepId++;

            await ExecuteMoveInternalAsync(ActiveSeatIndex, tokenId, LastDiceValue);
        }
        finally
        {
            _roomLock.Release();
        }
    }

    private async Task ExecuteMoveInternalAsync(int seatIndex, int tokenId, int diceValue)
    {
        var result = LudoBoardEngine.ExecuteMove(seatIndex, tokenId, diceValue, PlayerStates, ActiveSeats);

        // Broadcast BoardUpdated
        await BroadcastAsync(EventTypes.BoardUpdated, result.BoardUpdated);

        if (result.IsGameOver)
        {
            State = RoomState.GameOver;
            _timerService.CancelCurrentTimer();

            var matchEnded = new MatchEndedDto
            {
                WinnerSeatIndex = result.WinnerSeatIndex,
                Reason = WinReasons.AllTokensHome
            };
            await BroadcastAsync(EventTypes.MatchEnded, matchEnded);

            OnRoomFinished?.Invoke(RoomId);
        }
        else if (result.BoardUpdated.EarnedBonusRoll)
        {
            // Bonus roll for same active seat!
            await StartTurnInternalAsync();
        }
        else
        {
            // Pass turn to next seat
            ActiveSeatIndex = result.NextActiveSeat;
            ConsecutiveSixes = 0;
            await StartTurnInternalAsync();
        }
    }

    private async Task OnRollTimeoutAsync(int turnStepId)
    {
        await _roomLock.WaitAsync();
        try
        {
            if (turnStepId != TurnStepId || State != RoomState.WaitingForRoll) return;

            TurnStepId++;
            int diceValue = Random.Shared.Next(1, 7);
            await ProcessRollInternalAsync(diceValue);
        }
        finally
        {
            _roomLock.Release();
        }
    }

    private async Task OnMoveTimeoutAsync(int turnStepId)
    {
        await _roomLock.WaitAsync();
        try
        {
            if (turnStepId != TurnStepId || State != RoomState.WaitingForMove) return;

            if (LastValidTokenIds.Length > 0)
            {
                TurnStepId++;
                int chosenToken = LastValidTokenIds[0];
                await ExecuteMoveInternalAsync(ActiveSeatIndex, chosenToken, LastDiceValue);
            }
        }
        finally
        {
            _roomLock.Release();
        }
    }

    private async Task OnAutoMoveDelayTimeoutAsync(int turnStepId)
    {
        await _roomLock.WaitAsync();
        try
        {
            if (turnStepId != TurnStepId) return;

            if (LastValidTokenIds.Length > 0)
            {
                TurnStepId++;
                int chosenToken = LastValidTokenIds[0];
                await ExecuteMoveInternalAsync(ActiveSeatIndex, chosenToken, LastDiceValue);
            }
        }
        finally
        {
            _roomLock.Release();
        }
    }

    private async Task OnPassTurnDelayTimeoutAsync(int turnStepId)
    {
        await _roomLock.WaitAsync();
        try
        {
            if (turnStepId != TurnStepId) return;

            ActiveSeatIndex = LudoBoardEngine.GetNextActiveSeat(ActiveSeatIndex, ActiveSeats);
            ConsecutiveSixes = 0;
            await StartTurnInternalAsync();
        }
        finally
        {
            _roomLock.Release();
        }
    }

    public async Task HandleDisconnectAsync(string playerId)
    {
        await _roomLock.WaitAsync();
        try
        {
            var conn = Connections.FirstOrDefault(c => c.PlayerId == playerId);
            if (conn == null) return;

            conn.IsConnected = false;
            var playerState = PlayerStates.FirstOrDefault(p => p.PlayerId == playerId);
            if (playerState != null)
            {
                playerState.IsConnected = false;
            }

            var connChanged = new PlayerConnectionChangedDto
            {
                SeatIndex = conn.SeatIndex,
                IsConnected = false
            };
            await BroadcastAsync(EventTypes.PlayerConnectionChanged, connChanged);

            int connectedCount = Connections.Count(c => c.IsConnected);

            if (State == RoomState.WaitingForPlayers)
            {
                Connections.Remove(conn);
                return;
            }

            if (connectedCount == 0)
            {
                State = RoomState.GameOver;
                _timerService.CancelCurrentTimer();
                OnRoomFinished?.Invoke(RoomId);
            }
            else if (connectedCount == 1 && State != RoomState.GameOver)
            {
                // Single remaining human player wins!
                State = RoomState.GameOver;
                _timerService.CancelCurrentTimer();

                var remainingPlayer = Connections.First(c => c.IsConnected);
                var matchEnded = new MatchEndedDto
                {
                    WinnerSeatIndex = remainingPlayer.SeatIndex,
                    Reason = WinReasons.OpponentsDisconnected
                };
                await BroadcastAsync(EventTypes.MatchEnded, matchEnded);

                OnRoomFinished?.Invoke(RoomId);
            }
            else if (connectedCount >= 2 && State != RoomState.GameOver)
            {
                // Disconnected player was taking the active turn: fast-forward immediately!
                if (conn.SeatIndex == ActiveSeatIndex)
                {
                    _timerService.CancelCurrentTimer();
                    TurnStepId++;
                    int capturedTurnStepId = TurnStepId;

                    if (State == RoomState.WaitingForRoll)
                    {
                        _timerService.ScheduleTimer(capturedTurnStepId, FastForwardDurationMs, OnRollTimeoutAsync);
                    }
                    else if (State == RoomState.WaitingForMove)
                    {
                        _timerService.ScheduleTimer(capturedTurnStepId, FastForwardDurationMs, OnMoveTimeoutAsync);
                    }
                }
            }
        }
        finally
        {
            _roomLock.Release();
        }
    }

    /// <summary>
    /// Broadcasts an event to all players in the room, serializing the JSON envelope once.
    /// </summary>
    public async Task BroadcastAsync<T>(string eventType, T data)
    {
        var envelope = WsEnvelopeDto.Create(eventType, data);
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(envelope, JsonOptions);

        var sendTasks = Connections
            .Where(c => c.IsConnected)
            .Select(c => c.SendBytesAsync(bytes));

        await Task.WhenAll(sendTasks);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            _timerService.Dispose();
        }
    }
}

