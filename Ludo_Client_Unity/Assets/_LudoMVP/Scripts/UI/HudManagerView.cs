using UnityEngine;
using Ludo.Contracts.Shared;

namespace Ludo.UI
{
    public class HudManagerView : MonoBehaviour
    {
        [Header("4 Corner Cards: 0=BottomLeft, 1=TopLeft, 2=TopRight, 3=BottomRight")]
        public PlayerHudCardView[] CornerCards = new PlayerHudCardView[4];

        private int _localSeatIndex = 0;
        private readonly int[] _seatToCornerMap = new int[4];

        public void SetupHud(int localSeatIndex, PlayerStateDto[] players, Color[] seatColors)
        {
            _localSeatIndex = localSeatIndex;

            for (int i = 0; i < 4; i++)
            {
                if (CornerCards[i] != null) CornerCards[i].gameObject.SetActive(false);
            }

            if (players == null) return;

            foreach (var player in players)
            {
                int cornerIdx = (player.SeatIndex - _localSeatIndex + 4) % 4;
                _seatToCornerMap[player.SeatIndex] = cornerIdx;

                if (cornerIdx >= 0 && cornerIdx < CornerCards.Length)
                {
                    var card = CornerCards[cornerIdx];
                    if (card != null)
                    {
                        card.gameObject.SetActive(true);
                        var color = (seatColors != null && player.SeatIndex >= 0 && player.SeatIndex < seatColors.Length)
                            ? seatColors[player.SeatIndex]
                            : Color.white;
                        bool isLocal = (player.SeatIndex == _localSeatIndex);
                        card.SetPlayer(player.DisplayName, color, player.IsConnected, isLocal);
                    }
                }
            }
        }

        public void SetActiveTurn(int activeSeatIndex, int consecutiveSixes)
        {
            for (int s = 0; s < 4; s++)
            {
                int cornerIdx = _seatToCornerMap[s];
                if (cornerIdx >= 0 && cornerIdx < CornerCards.Length && CornerCards[cornerIdx] != null)
                {
                    bool isActive = (s == activeSeatIndex);
                    CornerCards[cornerIdx].SetTurnActive(isActive);
                    if (isActive)
                    {
                        CornerCards[cornerIdx].SetConsecutiveSixes(consecutiveSixes);
                    }
                    else
                    {
                        CornerCards[cornerIdx].SetConsecutiveSixes(0);
                    }
                }
            }
        }

        public void UpdateConnection(int seatIndex, bool isConnected)
        {
            if (seatIndex >= 0 && seatIndex < _seatToCornerMap.Length)
            {
                int cornerIdx = _seatToCornerMap[seatIndex];
                if (cornerIdx >= 0 && cornerIdx < CornerCards.Length && CornerCards[cornerIdx] != null)
                {
                    CornerCards[cornerIdx].SetConnected(isConnected);
                }
            }
        }
    }
}

