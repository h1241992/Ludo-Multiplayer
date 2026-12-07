namespace Ludo.Contracts.Shared
{
    public class CapturedTokenDto
    {
        public int SeatIndex { get; set; }
        public int TokenId { get; set; }
        public int FromGlobalIndex { get; set; }
        public int ToStep { get; set; } = -1;
    }
}
