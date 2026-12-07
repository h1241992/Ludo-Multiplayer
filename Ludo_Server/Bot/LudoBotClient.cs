using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Ludo.Contracts;
using Ludo.Contracts.Broadcasts;
using Ludo.Contracts.Requests;
using Ludo.Contracts.Shared;

namespace Ludo.Bot;

/// <summary>
/// Lightweight, autonomous WebSocket client capable of simulating real human players in Ludo.
/// Used for end-to-end integration testing and CLI bot matches against Unity.
/// </summary>
public class LudoBotClient : IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private readonly ClientWebSocket _socket = new();
    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private CancellationTokenSource? _receiveCts;
    private Task? _receiveTask;

    public string PlayerId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = "Bot";
    public int PreferredPlayers { get; set; } = 2;
    public int MySeatIndex { get; private set; } = -1;
    public string? CurrentRoomId { get; private set; }
    public int ActiveSeatIndex { get; private set; } = -1;
    public int ConsecutiveSixes { get; private set; }
    public PlayerStateDto[] CurrentPlayers { get; private set; } = Array.Empty<PlayerStateDto>();
    public bool IsConnected => _socket.State == WebSocketState.Open;

    public bool AutoPlay { get; set; } = true;
    public int ActionDelayMs { get; set; } = 100;

    public List<WsEnvelopeDto> ReceivedEnvelopes { get; } = new();
    public TaskCompletionSource<MatchStartedDto> MatchStartedTcs { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource<MatchEndedDto> MatchEndedTcs { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public event Action<string>? OnLog;
    public event Action<MatchStartedDto>? OnMatchStarted;
    public event Action<TurnStartedDto>? OnTurnStarted;
    public event Action<DiceRolledDto>? OnDiceRolled;
    public event Action<BoardUpdatedDto>? OnBoardUpdated;
    public event Action<MatchEndedDto>? OnMatchEnded;
    public event Action<PlayerConnectionChangedDto>? OnPlayerConnectionChanged;
    public event Action<ErrorDto>? OnError;

    public LudoBotClient(string displayName = "Bot", int preferredPlayers = 2, int actionDelayMs = 100)
    {
        DisplayName = displayName;
        PreferredPlayers = preferredPlayers;
        ActionDelayMs = actionDelayMs;
    }

    public async Task ConnectAndJoinAsync(Uri serverUri, CancellationToken ct = default)
    {
        OnLog?.Invoke($"[{DisplayName}] Connecting to {serverUri}...");
        await _socket.ConnectAsync(serverUri, ct);
        OnLog?.Invoke($"[{DisplayName}] Connected! Starting receive loop.");

        _receiveCts = new CancellationTokenSource();
        _receiveTask = Task.Run(() => ReceiveLoopAsync(_receiveCts.Token), _receiveCts.Token);

        await JoinMatchAsync(DisplayName, PreferredPlayers);
    }

    public async Task JoinMatchAsync(string displayName, int preferredPlayers)
    {
        DisplayName = displayName;
        PreferredPlayers = preferredPlayers;

        var request = new JoinMatchRequestDto
        {
            DisplayName = displayName,
            PreferredPlayers = preferredPlayers
        };

        await SendAsync(EventTypes.JoinMatch, request);
        OnLog?.Invoke($"[{DisplayName}] Sent JoinMatch ({preferredPlayers}P)");
    }

    public async Task SendRollDiceAsync()
    {
        await SendAsync(EventTypes.RollDice, new RollDiceRequestDto());
        OnLog?.Invoke($"[{DisplayName} (Seat {MySeatIndex})] Sent RollDice");
    }

    public async Task SendSelectTokenAsync(int tokenId)
    {
        await SendAsync(EventTypes.SelectToken, new SelectTokenRequestDto { TokenId = tokenId });
        OnLog?.Invoke($"[{DisplayName} (Seat {MySeatIndex})] Sent SelectToken: {tokenId}");
    }

    public async Task DisconnectAsync()
    {
        OnLog?.Invoke($"[{DisplayName}] Disconnecting...");
        _receiveCts?.Cancel();

        if (_socket.State == WebSocketState.Open)
        {
            try
            {
                using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
                await _socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client disconnected", timeoutCts.Token);
            }
            catch
            {
                _socket.Abort();
            }
        }
    }

    public async Task<MatchStartedDto> WaitForMatchStartedAsync(TimeSpan timeout)
    {
        using var cts = new CancellationTokenSource(timeout);
        using var reg = cts.Token.Register(() => MatchStartedTcs.TrySetCanceled());
        return await MatchStartedTcs.Task;
    }

    public async Task<MatchEndedDto> WaitForMatchEndedAsync(TimeSpan timeout)
    {
        using var cts = new CancellationTokenSource(timeout);
        using var reg = cts.Token.Register(() => MatchEndedTcs.TrySetCanceled());
        return await MatchEndedTcs.Task;
    }

    private async Task SendAsync<T>(string eventType, T data)
    {
        var envelope = WsEnvelopeDto.Create(eventType, data);
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(envelope, JsonOpts);

        await _sendLock.WaitAsync();
        try
        {
            if (_socket.State == WebSocketState.Open)
            {
                await _socket.SendAsync(
                    new ArraySegment<byte>(bytes),
                    WebSocketMessageType.Text,
                    true,
                    CancellationToken.None);
            }
        }
        finally
        {
            _sendLock.Release();
        }
    }

    private async Task ReceiveLoopAsync(CancellationToken ct)
    {
        var buffer = new byte[4096];
        try
        {
            while (!ct.IsCancellationRequested && _socket.State == WebSocketState.Open)
            {
                using var ms = new MemoryStream();
                WebSocketReceiveResult result;

                do
                {
                    result = await _socket.ReceiveAsync(new ArraySegment<byte>(buffer), ct);
                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        return;
                    }
                    ms.Write(buffer, 0, result.Count);
                }
                while (!result.EndOfMessage);

                if (result.MessageType == WebSocketMessageType.Text)
                {
                    byte[] data = ms.ToArray();
                    HandleIncomingMessage(data);
                }
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            OnLog?.Invoke($"[{DisplayName}] ReceiveLoop error: {ex.Message}");
        }
    }

    private void HandleIncomingMessage(byte[] data)
    {
        try
        {
            var envelope = JsonSerializer.Deserialize<WsEnvelopeDto>(data, JsonOpts);
            if (envelope == null) return;

            lock (ReceivedEnvelopes)
            {
                ReceivedEnvelopes.Add(envelope);
            }

            var dataJson = envelope.Data?.ToString();
            if (string.IsNullOrEmpty(dataJson)) return;

            switch (envelope.EventType)
            {
                case EventTypes.MatchStarted:
                    var matchStarted = JsonSerializer.Deserialize<MatchStartedDto>(dataJson, JsonOpts);
                    if (matchStarted != null)
                    {
                        CurrentRoomId = matchStarted.RoomId;
                        MySeatIndex = matchStarted.LocalSeatIndex;
                        ActiveSeatIndex = matchStarted.ActiveSeatIndex;
                        CurrentPlayers = matchStarted.Players;
                        MatchStartedTcs.TrySetResult(matchStarted);
                        OnMatchStarted?.Invoke(matchStarted);
                        OnLog?.Invoke($"[{DisplayName}] Match started in Room {CurrentRoomId}! My Seat: {MySeatIndex}");
                    }
                    break;

                case EventTypes.TurnStarted:
                    var turnStarted = JsonSerializer.Deserialize<TurnStartedDto>(dataJson, JsonOpts);
                    if (turnStarted != null)
                    {
                        ActiveSeatIndex = turnStarted.ActiveSeatIndex;
                        ConsecutiveSixes = turnStarted.ConsecutiveSixes;
                        OnTurnStarted?.Invoke(turnStarted);
                        OnLog?.Invoke($"[{DisplayName}] Turn started for Seat {ActiveSeatIndex} (Consecutive 6s: {ConsecutiveSixes})");

                        if (AutoPlay && ActiveSeatIndex == MySeatIndex)
                        {
                            _ = Task.Run(async () =>
                            {
                                if (ActionDelayMs > 0) await Task.Delay(ActionDelayMs);
                                await SendRollDiceAsync();
                            });
                        }
                    }
                    break;

                case EventTypes.DiceRolled:
                    var diceRolled = JsonSerializer.Deserialize<DiceRolledDto>(dataJson, JsonOpts);
                    if (diceRolled != null)
                    {
                        OnDiceRolled?.Invoke(diceRolled);
                        OnLog?.Invoke($"[{DisplayName}] Seat {diceRolled.SeatIndex} rolled {diceRolled.DiceValue}. Valid: [{string.Join(",", diceRolled.ValidTokenIds)}], AutoMove: {diceRolled.IsAutoMove}");

                        if (AutoPlay && diceRolled.SeatIndex == MySeatIndex && !diceRolled.IsAutoMove && diceRolled.ValidTokenIds.Length > 0)
                        {
                            int chosenTokenId = ChooseBestToken(diceRolled.ValidTokenIds, diceRolled.DiceValue);
                            _ = Task.Run(async () =>
                            {
                                if (ActionDelayMs > 0) await Task.Delay(ActionDelayMs);
                                await SendSelectTokenAsync(chosenTokenId);
                            });
                        }
                    }
                    break;

                case EventTypes.BoardUpdated:
                    var boardUpdated = JsonSerializer.Deserialize<BoardUpdatedDto>(dataJson, JsonOpts);
                    if (boardUpdated != null)
                    {
                        // Update local cache
                        var pState = CurrentPlayers.FirstOrDefault(p => p.SeatIndex == boardUpdated.SeatIndex);
                        if (pState != null && boardUpdated.TokenId >= 0 && boardUpdated.TokenId < pState.TokenSteps.Length)
                        {
                            pState.TokenSteps[boardUpdated.TokenId] = boardUpdated.ToStep;
                        }

                        if (boardUpdated.CapturedToken != null)
                        {
                            var capPlayer = CurrentPlayers.FirstOrDefault(p => p.SeatIndex == boardUpdated.CapturedToken.SeatIndex);
                            if (capPlayer != null && boardUpdated.CapturedToken.TokenId >= 0 && boardUpdated.CapturedToken.TokenId < capPlayer.TokenSteps.Length)
                            {
                                capPlayer.TokenSteps[boardUpdated.CapturedToken.TokenId] = -1;
                            }
                            OnLog?.Invoke($"[{DisplayName}] Token CAPTURED! Seat {boardUpdated.CapturedToken.SeatIndex} Token {boardUpdated.CapturedToken.TokenId}");
                        }

                        OnBoardUpdated?.Invoke(boardUpdated);
                    }
                    break;

                case EventTypes.PlayerConnectionChanged:
                    var connChanged = JsonSerializer.Deserialize<PlayerConnectionChangedDto>(dataJson, JsonOpts);
                    if (connChanged != null)
                    {
                        var p = CurrentPlayers.FirstOrDefault(x => x.SeatIndex == connChanged.SeatIndex);
                        if (p != null) p.IsConnected = connChanged.IsConnected;
                        OnPlayerConnectionChanged?.Invoke(connChanged);
                        OnLog?.Invoke($"[{DisplayName}] Player Seat {connChanged.SeatIndex} connection changed: {connChanged.IsConnected}");
                    }
                    break;

                case EventTypes.MatchEnded:
                    var matchEnded = JsonSerializer.Deserialize<MatchEndedDto>(dataJson, JsonOpts);
                    if (matchEnded != null)
                    {
                        MatchEndedTcs.TrySetResult(matchEnded);
                        OnMatchEnded?.Invoke(matchEnded);
                        OnLog?.Invoke($"[{DisplayName}] MATCH ENDED! Winner: Seat {matchEnded.WinnerSeatIndex}, Reason: {matchEnded.Reason}");
                    }
                    break;

                case EventTypes.Error:
                    var err = JsonSerializer.Deserialize<ErrorDto>(dataJson, JsonOpts);
                    if (err != null)
                    {
                        OnError?.Invoke(err);
                        OnLog?.Invoke($"[{DisplayName}] ERROR [{err.ErrorCode}]: {err.Message}");
                    }
                    break;
            }
        }
        catch (Exception ex)
        {
            OnLog?.Invoke($"[{DisplayName}] Error parsing incoming packet: {ex.Message}");
        }
    }

    private int ChooseBestToken(int[] validTokenIds, int diceValue)
    {
        var myState = CurrentPlayers.FirstOrDefault(p => p.SeatIndex == MySeatIndex);
        if (myState == null || validTokenIds.Length == 1)
        {
            return validTokenIds[0];
        }

        // 1. Finishing home (step + dice == 56)
        foreach (int tokenId in validTokenIds)
        {
            if (myState.TokenSteps[tokenId] + diceValue == 56)
                return tokenId;
        }

        // 2. Unlock from yard (-1 with a 6)
        if (diceValue == 6)
        {
            foreach (int tokenId in validTokenIds)
            {
                if (myState.TokenSteps[tokenId] == -1)
                    return tokenId;
            }
        }

        // 3. Move token furthest along the track
        int bestToken = validTokenIds[0];
        int maxStep = -2;
        foreach (int tokenId in validTokenIds)
        {
            int step = myState.TokenSteps[tokenId];
            if (step > maxStep)
            {
                maxStep = step;
                bestToken = tokenId;
            }
        }

        return bestToken;
    }

    public async ValueTask DisposeAsync()
    {
        await DisconnectAsync();
        _socket.Dispose();
        _sendLock.Dispose();
        _receiveCts?.Dispose();
    }
}
