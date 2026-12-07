namespace Ludo.Contracts.Broadcasts
{
    public class TurnStartedDto
    {
        public int ActiveSeatIndex { get; set; }
        public int ConsecutiveSixes { get; set; }
        public int TurnDurationSeconds { get; set; } = 15;
    }
}
