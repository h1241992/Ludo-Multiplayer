namespace Ludo.Contracts
{
    public enum RoomState
    {
        WaitingForPlayers = 0,
        WaitingForRoll = 1,
        WaitingForMove = 2,
        GameOver = 3
    }

    public enum SeatColor
    {
        Red = 0,
        Green = 1,
        Yellow = 2,
        Blue = 3
    }

    public static class ErrorCodes
    {
        public const string NotYourTurn = "NotYourTurn";
        public const string InvalidTokenSelection = "InvalidTokenSelection";
        public const string InvalidState = "InvalidState";
        public const string RoomFull = "RoomFull";
        public const string Disconnected = "Disconnected";
    }

    public static class EventTypes
    {
        // Client -> Server
        public const string JoinMatch = "JoinMatch";
        public const string RollDice = "RollDice";
        public const string SelectToken = "SelectToken";

        // Server -> Client
        public const string MatchStarted = "MatchStarted";
        public const string TurnStarted = "TurnStarted";
        public const string DiceRolled = "DiceRolled";
        public const string BoardUpdated = "BoardUpdated";
        public const string MatchEnded = "MatchEnded";
        public const string PlayerConnectionChanged = "PlayerConnectionChanged";
        public const string Error = "Error";
    }

    public static class WinReasons
    {
        public const string AllTokensHome = "AllTokensHome";
        public const string OpponentsDisconnected = "OpponentsDisconnected";
    }
}
