namespace Ludo.Contracts.Shared
{
    public class PlayerStateDto
    {
        public string PlayerId { get; set; } = string.Empty;
        public int SeatIndex { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public bool IsConnected { get; set; } = true;
        public int[] TokenSteps { get; set; } = new int[4] { -1, -1, -1, -1 };
    }
}
