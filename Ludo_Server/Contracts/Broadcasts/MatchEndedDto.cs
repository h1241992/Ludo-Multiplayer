namespace Ludo.Contracts.Broadcasts
{
    public class MatchEndedDto
    {
        public int WinnerSeatIndex { get; set; }
        public string Reason { get; set; } = string.Empty;
    }
}
