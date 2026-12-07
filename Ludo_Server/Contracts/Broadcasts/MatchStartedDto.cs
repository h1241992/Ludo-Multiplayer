using System;
using Ludo.Contracts.Shared;

namespace Ludo.Contracts.Broadcasts
{
    public class MatchStartedDto
    {
        public string RoomId { get; set; } = string.Empty;
        public int LocalSeatIndex { get; set; }
        public int ActiveSeatIndex { get; set; }
        public PlayerStateDto[] Players { get; set; } = Array.Empty<PlayerStateDto>();
    }
}
