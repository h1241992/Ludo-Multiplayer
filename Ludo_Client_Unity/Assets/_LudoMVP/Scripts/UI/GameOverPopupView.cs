using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ludo.UI
{
    public class GameOverPopupView : MonoBehaviour
    {
        [Header("Components")]
        [SerializeField] private TMP_Text _winnerBannerText;
        [SerializeField] private TMP_Text _winReasonText;
        [SerializeField] private Button _returnToLobbyBtn;
        [SerializeField] private Image _trophyImage;

        public event Action OnReturnToLobbyClicked;

        public void BindComponents(TMP_Text bannerText, TMP_Text reasonText, Button returnBtn)
        {
            _winnerBannerText = bannerText;
            _winReasonText = reasonText;
            _returnToLobbyBtn = returnBtn;

            if (_returnToLobbyBtn != null)
            {
                _returnToLobbyBtn.onClick.RemoveAllListeners();
                _returnToLobbyBtn.onClick.AddListener(() => OnReturnToLobbyClicked?.Invoke());
            }
        }

        public void BindComponents(TMP_Text bannerText, TMP_Text reasonText, Button returnBtn, Image trophyImage)
        {
            _winnerBannerText = bannerText;
            _winReasonText = reasonText;
            _returnToLobbyBtn = returnBtn;
            _trophyImage = trophyImage;

            if (_returnToLobbyBtn != null)
            {
                _returnToLobbyBtn.onClick.RemoveAllListeners();
                _returnToLobbyBtn.onClick.AddListener(() => OnReturnToLobbyClicked?.Invoke());
            }
        }

        private void Awake()
        {
            if (_returnToLobbyBtn != null)
            {
                _returnToLobbyBtn.onClick.RemoveAllListeners();
                _returnToLobbyBtn.onClick.AddListener(() => OnReturnToLobbyClicked?.Invoke());
            }
            Hide();
        }

        public void Show(string winnerName, Color winnerColor, string reason)
        {
            gameObject.SetActive(true);
            if (_winnerBannerText != null)
            {
                _winnerBannerText.text = $"{winnerName.ToUpper()} WINS!";
                _winnerBannerText.color = winnerColor;
            }
            if (_winReasonText != null)
            {
                _winReasonText.text = (reason == "AllTokensHome")
                    ? "All 4 tokens safely reached the center home finish!"
                    : "Opponent left the match — victory awarded!";
            }
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
