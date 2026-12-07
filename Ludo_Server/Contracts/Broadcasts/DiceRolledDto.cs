using System;

namespace Ludo.Contracts.Broadcasts
{
    public class DiceRolledDto
    {
        public int SeatIndex { get; set; }
        public int DiceValue { get; set; }
        public int[] ValidTokenIds { get; set; } = Array.Empty<int>();
        public bool IsAutoMove { get; set; }
        public bool ThreeSixesPenalty { get; set; }
        public int MoveTimeoutSeconds { get; set; }
    }
}
