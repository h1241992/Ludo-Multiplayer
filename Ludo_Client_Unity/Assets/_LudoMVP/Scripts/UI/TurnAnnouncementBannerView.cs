using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ludo.UI
{
    public class TurnAnnouncementBannerView : MonoBehaviour
    {
        [Header("Components")]
        [SerializeField] private Image _backgroundImage;
        [SerializeField] private Image _accentBorder;
        [SerializeField] private Image _playerBadge;
        [SerializeField] private TMP_Text _headlineText;
        [SerializeField] private TMP_Text _detailText;

        private Coroutine _bounceRoutine;
        private Coroutine _hideRoutine;
        private Vector3 _baseScale = Vector3.one;

        public void BindComponents(Image bg, Image accentBorder, Image playerBadge, TMP_Text headline, TMP_Text detail)
        {
            _backgroundImage = bg;
            _accentBorder = accentBorder;
            _playerBadge = playerBadge;
            _headlineText = headline;
            _detailText = detail;
            _baseScale = transform.localScale;
        }

        private void Awake()
        {
            _baseScale = transform.localScale;
        }

        public void ShowTurn(string playerName, bool isLocalPlayer, Color playerColor)
        {
            if (isLocalPlayer)
            {
                SetContent(
                    "YOUR TURN — ROLL DICE!",
                    "Tap the dice button in the bottom center",
                    new Color(1.0f, 0.85f, 0.20f),
                    playerColor
                );
            }
            else
            {
                SetContent(
                    $"{playerName.ToUpper()}'S TURN",
                    "Waiting for opponent to roll the dice...",
                    new Color(0.35f, 0.45f, 0.60f),
                    playerColor
                );
            }
        }

        public void ShowRollResult(string playerName, bool isLocalPlayer, int diceValue, bool hasMoves, bool canDeployYard)
        {
            Color accent = (diceValue == 6) ? new Color(1.0f, 0.85f, 0.20f) : new Color(0.20f, 0.75f, 0.95f);

            if (isLocalPlayer)
            {
                if (diceValue == 6)
                {
                    string detail = canDeployYard
                        ? "Tap a glowing pawn to move, or deploy a pawn from your yard!"
                        : "Tap a glowing pawn to move 6 spaces!";
                    SetContent("YOU ROLLED A 6!", detail, accent, accent);
                }
                else if (hasMoves)
                {
                    SetContent($"YOU ROLLED A {diceValue}!", "Tap a glowing pawn to advance on the track", accent, accent);
                }
                else
                {
                    SetContent($"YOU ROLLED A {diceValue}", "No moves available. Passing turn to next player...", new Color(0.70f, 0.35f, 0.35f), accent);
                }
            }
            else
            {
                if (hasMoves)
                {
                    SetContent($"{playerName.ToUpper()} ROLLED A {diceValue}", "Moving a pawn...", accent, accent);
                }
                else
                {
                    SetContent($"{playerName.ToUpper()} ROLLED A {diceValue}", "No moves available. Passing turn...", new Color(0.55f, 0.55f, 0.60f), accent);
                }
            }
        }

        public void ShowCapture(string attackerName, string victimName, Color attackerColor)
        {
            SetContent(
                "PAWN CAPTURED!",
                $"{attackerName} captured {victimName}'s pawn and sent it to the yard!",
                new Color(0.95f, 0.25f, 0.25f),
                attackerColor
            );
        }

        public void ShowBonusTurn(string playerName, Color playerColor)
        {
            SetContent(
                "BONUS ROLL EARNED!",
                $"{playerName} gets another turn to roll the dice!",
                new Color(1.0f, 0.85f, 0.20f),
                playerColor
            );
        }

        public void ShowThreeSixesPenalty(string playerName)
        {
            SetContent(
                "THREE 6s IN A ROW!",
                $"{playerName} rolled three consecutive sixes! Turn forfeited.",
                new Color(0.95f, 0.30f, 0.20f),
                new Color(0.95f, 0.30f, 0.20f)
            );
        }

        public void ShowPawnReachedHome(string playerName, Color playerColor)
        {
            SetContent(
                "PAWN REACHED HOME!",
                $"{playerName} scored a pawn in the center goal!",
                new Color(0.25f, 0.85f, 0.40f),
                playerColor
            );
        }

        public void ShowCustom(string headline, string detail, Color accentColor, Color badgeColor)
        {
            SetContent(headline, detail, accentColor, badgeColor);
        }

        private void SetContent(string headline, string detail, Color accentColor, Color badgeColor)
        {
            if (!gameObject.activeInHierarchy) gameObject.SetActive(true);

            if (_headlineText != null) _headlineText.text = headline;
            if (_detailText != null) _detailText.text = detail;

            if (_accentBorder != null) _accentBorder.color = accentColor;
            if (_playerBadge != null) _playerBadge.color = badgeColor;

            PlayBounce();
        }

        private void PlayBounce()
        {
            if (_bounceRoutine != null) StopCoroutine(_bounceRoutine);
            _bounceRoutine = StartCoroutine(BounceRoutine());
        }

        private IEnumerator BounceRoutine()
        {
            float elapsed = 0f;
            float duration = 0.22f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                float scale = 1.0f + 0.12f * Mathf.Sin(t * Mathf.PI);
                transform.localScale = _baseScale * scale;
                yield return null;
            }

            transform.localScale = _baseScale;
            _bounceRoutine = null;
        }
    }
}

