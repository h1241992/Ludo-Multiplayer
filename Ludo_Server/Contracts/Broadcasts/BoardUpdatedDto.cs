#nullable enable
#nullable enable
using Ludo.Contracts.Shared;

namespace Ludo.Contracts.Broadcasts
{
    public class BoardUpdatedDto
    {
        public int SeatIndex { get; set; }
        public int TokenId { get; set; }
        public int FromStep { get; set; }
        public int ToStep { get; set; }
        public int ToGlobalIndex { get; set; }
        public CapturedTokenDto? CapturedToken { get; set; }
        public bool EarnedBonusRoll { get; set; }
    }
}

