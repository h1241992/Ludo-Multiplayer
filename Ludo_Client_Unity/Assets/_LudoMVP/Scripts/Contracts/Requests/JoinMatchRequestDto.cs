namespace Ludo.Contracts.Requests
{
    public class JoinMatchRequestDto
    {
        public string DisplayName { get; set; } = string.Empty;
        public int PreferredPlayers { get; set; } = 4;
    }
}
