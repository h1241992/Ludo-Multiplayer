using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Ludo.Core;
using Ludo.UI;

namespace Ludo.Editor
{
    public static class PlaymodeVerificationHelper
    {
        public static string TriggerQuickPlay2P()
        {
            var mmView = Object.FindAnyObjectByType<MatchmakingView>(FindObjectsInactive.Include);
            if (mmView == null) return "MatchmakingView not found";

            mmView.SetPreferredPlayers(2);
            var qpBtn = mmView.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "QuickPlayBtn");
            if (qpBtn != null)
            {
                qpBtn.onClick.Invoke();
                return "QuickPlay clicked successfully (2 Players)";
            }
            return "QuickPlayBtn not found";
        }

        public static string TriggerRollDice()
        {
            var diceView = Object.FindAnyObjectByType<DiceRollerView>(FindObjectsInactive.Include);
            if (diceView == null) return "DiceRollerView not found";

            var rollBtn = diceView.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "RollDiceButton");
            if (rollBtn != null)
            {
                if (!rollBtn.interactable) return "Roll button not interactable (not local player turn)";
                rollBtn.onClick.Invoke();
                return "RollDiceButton clicked successfully";
            }
            return "RollDiceButton not found";
        }

        public static string GetSessionStatus()
        {
            var session = Object.FindAnyObjectByType<GameSessionController>(FindObjectsInactive.Include);
            if (session == null) return "GameSessionController not found";

            var state = session.State;
            string playersInfo = string.Join("; ", state.Players.Select(p => $"Seat{p.SeatIndex}({p.DisplayName}): [{string.Join(",", p.TokenSteps)}]"));
            return $"Room: {state.RoomId}, LocalSeat: {state.LocalSeatIndex}, ActiveSeat: {state.ActiveSeatIndex}, Players: {playersInfo}";
        }
    }
}

