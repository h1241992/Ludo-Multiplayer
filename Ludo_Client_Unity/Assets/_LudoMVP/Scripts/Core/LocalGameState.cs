using System;
using System.Linq;
using Ludo.Contracts.Broadcasts;
using Ludo.Contracts.Shared;

namespace Ludo.Core
{
    public class LocalGameState
    {
        public string RoomId { get; private set; } = string.Empty;
        public int LocalSeatIndex { get; private set; } = -1;
        public int ActiveSeatIndex { get; private set; } = -1;
        public int ConsecutiveSixes { get; private set; }
        public PlayerStateDto[] Players { get; private set; } = Array.Empty<PlayerStateDto>();

        public bool IsMatchActive => !string.IsNullOrEmpty(RoomId);
        public bool IsMyTurn => LocalSeatIndex >= 0 && ActiveSeatIndex == LocalSeatIndex;

        public void InitializeMatch(MatchStartedDto match)
        {
            RoomId = match.RoomId;
            LocalSeatIndex = match.LocalSeatIndex;
            ActiveSeatIndex = match.ActiveSeatIndex;
            ConsecutiveSixes = 0;
            Players = match.Players ?? Array.Empty<PlayerStateDto>();
        }

        public void UpdateTurn(TurnStartedDto turn)
        {
            ActiveSeatIndex = turn.ActiveSeatIndex;
            ConsecutiveSixes = turn.ConsecutiveSixes;
        }

        public void ApplyBoardUpdate(BoardUpdatedDto update)
        {
            var movingPlayer = Players.FirstOrDefault(p => p.SeatIndex == update.SeatIndex);
            if (movingPlayer != null && update.TokenId >= 0 && update.TokenId < movingPlayer.TokenSteps.Length)
            {
                movingPlayer.TokenSteps[update.TokenId] = update.ToStep;
            }

            if (update.CapturedToken != null)
            {
                var capturedPlayer = Players.FirstOrDefault(p => p.SeatIndex == update.CapturedToken.SeatIndex);
                if (capturedPlayer != null && update.CapturedToken.TokenId >= 0 && update.CapturedToken.TokenId < capturedPlayer.TokenSteps.Length)
                {
                    capturedPlayer.TokenSteps[update.CapturedToken.TokenId] = update.CapturedToken.ToStep;
                }
            }
        }

        public void UpdatePlayerConnection(PlayerConnectionChangedDto connChanged)
        {
            var player = Players.FirstOrDefault(p => p.SeatIndex == connChanged.SeatIndex);
            if (player != null)
            {
                player.IsConnected = connChanged.IsConnected;
            }
        }

        public PlayerStateDto GetPlayer(int seatIndex)
        {
            return Players.FirstOrDefault(p => p.SeatIndex == seatIndex);
        }

        public PlayerStateDto GetLocalPlayer()
        {
            return GetPlayer(LocalSeatIndex);
        }

        public void Reset()
        {
            RoomId = string.Empty;
            LocalSeatIndex = -1;
            ActiveSeatIndex = -1;
            ConsecutiveSixes = 0;
            Players = Array.Empty<PlayerStateDto>();
        }
    }
}

