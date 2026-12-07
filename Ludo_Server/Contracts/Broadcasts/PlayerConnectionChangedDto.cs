namespace Ludo.Contracts.Broadcasts
{
    public class PlayerConnectionChangedDto
    {
        public int SeatIndex { get; set; }
        public bool IsConnected { get; set; }
    }
}
