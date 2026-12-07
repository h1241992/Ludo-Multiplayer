using System.Text.Json;
using Ludo.Contracts;
using Ludo.Contracts.Broadcasts;
using Ludo.Contracts.Requests;
using Ludo.Contracts.Shared;
using Xunit;

namespace Ludo_Server.Tests;

public class DtoSerializationTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    [Fact]
    public void WsEnvelope_SerializesWithCamelCaseProperties()
    {
        var envelope = WsEnvelopeDto.Create(EventTypes.SelectToken, new SelectTokenRequestDto { TokenId = 2 });
        var json = JsonSerializer.Serialize(envelope, JsonOptions);

        Assert.Contains("\"eventType\":\"SelectToken\"", json);
        Assert.Contains("\"timestamp\":", json);
        Assert.Contains("\"data\":{\"tokenId\":2}", json);
    }

    [Fact]
    public void JoinMatchRequestDto_SerializationRoundtrip()
    {
        var request = new JoinMatchRequestDto { DisplayName = "Hari", PreferredPlayers = 4 };
        var json = JsonSerializer.Serialize(request, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<JoinMatchRequestDto>(json, JsonOptions);

        Assert.NotNull(deserialized);
        Assert.Equal("Hari", deserialized.DisplayName);
        Assert.Equal(4, deserialized.PreferredPlayers);
    }

    [Fact]
    public void RollDiceRequestDto_SerializationRoundtrip()
    {
        var request = new RollDiceRequestDto();
        var json = JsonSerializer.Serialize(request, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<RollDiceRequestDto>(json, JsonOptions);

        Assert.NotNull(deserialized);
        Assert.Equal("{}", json);
    }

    [Fact]
    public void SelectTokenRequestDto_SerializationRoundtrip()
    {
        var request = new SelectTokenRequestDto { TokenId = 3 };
        var json = JsonSerializer.Serialize(request, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<SelectTokenRequestDto>(json, JsonOptions);

        Assert.NotNull(deserialized);
        Assert.Equal(3, deserialized.TokenId);
    }

    [Fact]
    public void MatchStartedDto_SerializationRoundtrip()
    {
        var dto = new MatchStartedDto
        {
            RoomId = "room_8f92a",
            LocalSeatIndex = 0,
            ActiveSeatIndex = 0,
            Players =
            [
                new PlayerStateDto { PlayerId = "p_101", SeatIndex = 0, DisplayName = "Hari", IsConnected = true, TokenSteps = [-1, -1, -1, -1] },
                new PlayerStateDto { PlayerId = "p_102", SeatIndex = 2, DisplayName = "Opponent", IsConnected = true, TokenSteps = [-1, -1, -1, -1] }
            ]
        };

        var json = JsonSerializer.Serialize(dto, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<MatchStartedDto>(json, JsonOptions);

        Assert.NotNull(deserialized);
        Assert.Equal("room_8f92a", deserialized.RoomId);
        Assert.Equal(0, deserialized.LocalSeatIndex);
        Assert.Equal(0, deserialized.ActiveSeatIndex);
        Assert.Equal(2, deserialized.Players.Length);
        Assert.Equal("Hari", deserialized.Players[0].DisplayName);
        Assert.Equal([-1, -1, -1, -1], deserialized.Players[0].TokenSteps);
    }

    [Fact]
    public void TurnStartedDto_SerializationRoundtrip()
    {
        var dto = new TurnStartedDto
        {
            ActiveSeatIndex = 1,
            ConsecutiveSixes = 2,
            TurnDurationSeconds = 15
        };

        var json = JsonSerializer.Serialize(dto, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<TurnStartedDto>(json, JsonOptions);

        Assert.NotNull(deserialized);
        Assert.Equal(1, deserialized.ActiveSeatIndex);
        Assert.Equal(2, deserialized.ConsecutiveSixes);
        Assert.Equal(15, deserialized.TurnDurationSeconds);
    }

    [Fact]
    public void DiceRolledDto_SerializationRoundtrip()
    {
        var dto = new DiceRolledDto
        {
            SeatIndex = 0,
            DiceValue = 6,
            ValidTokenIds = [0, 1, 2, 3],
            IsAutoMove = false,
            ThreeSixesPenalty = false,
            MoveTimeoutSeconds = 15
        };

        var json = JsonSerializer.Serialize(dto, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<DiceRolledDto>(json, JsonOptions);

        Assert.NotNull(deserialized);
        Assert.Equal(0, deserialized.SeatIndex);
        Assert.Equal(6, deserialized.DiceValue);
        Assert.Equal([0, 1, 2, 3], deserialized.ValidTokenIds);
        Assert.False(deserialized.IsAutoMove);
        Assert.False(deserialized.ThreeSixesPenalty);
        Assert.Equal(15, deserialized.MoveTimeoutSeconds);
    }

    [Fact]
    public void BoardUpdatedDto_WithCapture_SerializationRoundtrip()
    {
        var dto = new BoardUpdatedDto
        {
            SeatIndex = 0,
            TokenId = 0,
            FromStep = 13,
            ToStep = 17,
            ToGlobalIndex = 17,
            CapturedToken = new CapturedTokenDto
            {
                SeatIndex = 1,
                TokenId = 2,
                FromGlobalIndex = 17,
                ToStep = -1
            },
            EarnedBonusRoll = true
        };

        var json = JsonSerializer.Serialize(dto, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<BoardUpdatedDto>(json, JsonOptions);

        Assert.NotNull(deserialized);
        Assert.Equal(0, deserialized.SeatIndex);
        Assert.Equal(0, deserialized.TokenId);
        Assert.Equal(13, deserialized.FromStep);
        Assert.Equal(17, deserialized.ToStep);
        Assert.Equal(17, deserialized.ToGlobalIndex);
        Assert.NotNull(deserialized.CapturedToken);
        Assert.Equal(1, deserialized.CapturedToken.SeatIndex);
        Assert.Equal(2, deserialized.CapturedToken.TokenId);
        Assert.Equal(-1, deserialized.CapturedToken.ToStep);
        Assert.True(deserialized.EarnedBonusRoll);
    }

    [Fact]
    public void BoardUpdatedDto_WithoutCapture_SerializationRoundtrip()
    {
        var dto = new BoardUpdatedDto
        {
            SeatIndex = 0,
            TokenId = 1,
            FromStep = 0,
            ToStep = 4,
            ToGlobalIndex = 4,
            CapturedToken = null,
            EarnedBonusRoll = false
        };

        var json = JsonSerializer.Serialize(dto, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<BoardUpdatedDto>(json, JsonOptions);

        Assert.NotNull(deserialized);
        Assert.Null(deserialized.CapturedToken);
        Assert.False(deserialized.EarnedBonusRoll);
    }

    [Fact]
    public void MatchEndedDto_SerializationRoundtrip()
    {
        var dto = new MatchEndedDto
        {
            WinnerSeatIndex = 2,
            Reason = WinReasons.AllTokensHome
        };

        var json = JsonSerializer.Serialize(dto, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<MatchEndedDto>(json, JsonOptions);

        Assert.NotNull(deserialized);
        Assert.Equal(2, deserialized.WinnerSeatIndex);
        Assert.Equal(WinReasons.AllTokensHome, deserialized.Reason);
    }

    [Fact]
    public void PlayerConnectionChangedDto_SerializationRoundtrip()
    {
        var dto = new PlayerConnectionChangedDto
        {
            SeatIndex = 1,
            IsConnected = false
        };

        var json = JsonSerializer.Serialize(dto, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<PlayerConnectionChangedDto>(json, JsonOptions);

        Assert.NotNull(deserialized);
        Assert.Equal(1, deserialized.SeatIndex);
        Assert.False(deserialized.IsConnected);
    }

    [Fact]
    public void ErrorDto_SerializationRoundtrip()
    {
        var dto = new ErrorDto
        {
            ErrorCode = ErrorCodes.InvalidTokenSelection,
            Message = "Token 3 cannot move with a roll of 4 from the yard."
        };

        var json = JsonSerializer.Serialize(dto, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<ErrorDto>(json, JsonOptions);

        Assert.NotNull(deserialized);
        Assert.Equal(ErrorCodes.InvalidTokenSelection, deserialized.ErrorCode);
        Assert.Equal("Token 3 cannot move with a roll of 4 from the yard.", deserialized.Message);
    }
}

