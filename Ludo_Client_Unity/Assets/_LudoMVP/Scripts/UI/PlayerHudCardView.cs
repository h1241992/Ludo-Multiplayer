using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ludo.UI
{
    public class PlayerHudCardView : MonoBehaviour
    {
        [Header("Components")]
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _roleText;
        [SerializeField] private Image _avatarBorder;
        [SerializeField] private Image _avatarIcon;
        [SerializeField] private Image _turnGlow;
        [SerializeField] private GameObject _crownIcon;
        [SerializeField] private Image _accentStrip;
        [SerializeField] private GameObject _offlineBadge;
        [SerializeField] private Image[] _sixesPips = new Image[3];

        private bool _isTurnActive;
        private Vector3 _baseScale = Vector3.one;

        public void BindComponents(TMP_Text nameText, Image border, Image glow, GameObject offlineBadge, Image[] pips)
        {
            _nameText = nameText;
            _avatarBorder = border;
            _turnGlow = glow;
            _offlineBadge = offlineBadge;
            _sixesPips = pips;
        }

        public void BindComponents(
            TMP_Text nameText,
            TMP_Text roleText,
            Image border,
            Image avatarIcon,
            Image glow,
            GameObject crownIcon,
            Image accentStrip,
            GameObject offlineBadge,
            Image[] pips)
        {
            _nameText = nameText;
            _roleText = roleText;
            _avatarBorder = border;
            _avatarIcon = avatarIcon;
            _turnGlow = glow;
            _crownIcon = crownIcon;
            _accentStrip = accentStrip;
            _offlineBadge = offlineBadge;
            _sixesPips = pips;
        }

        private void Awake()
        {
            _baseScale = transform.localScale;
        }

        private void Update()
        {
            if (_isTurnActive)
            {
                // Pulsing turn glow
                if (_turnGlow != null && _turnGlow.gameObject.activeSelf)
                {
                    float alpha = 0.55f + 0.35f * Mathf.Sin(Time.time * 6f);
                    Color c = _turnGlow.color;
                    c.a = alpha;
                    _turnGlow.color = c;
                }

                // Crown bobbing animation
                if (_crownIcon != null && _crownIcon.activeSelf)
                {
                    float bob = 2f * Mathf.Sin(Time.time * 8f);
                    _crownIcon.transform.localPosition = new Vector3(0f, 32f + bob, 0f);
                }
            }
        }

        public void SetPlayer(string name, Color color, bool isConnected, bool isLocal = false)
        {
            if (_nameText != null) _nameText.text = name;
            if (_avatarBorder != null) _avatarBorder.color = color;
            if (_accentStrip != null) _accentStrip.color = color;

            if (_roleText != null)
            {
                bool isBot = name.IndexOf("Bot", System.StringComparison.OrdinalIgnoreCase) >= 0;
                if (isLocal)
                {
                    _roleText.text = "YOU (LOCAL)";
                    _roleText.color = new Color(1.0f, 0.88f, 0.30f);
                }
                else if (isBot)
                {
                    _roleText.text = "AI BOT";
                    _roleText.color = new Color(0.65f, 0.78f, 0.92f);
                }
                else
                {
                    _roleText.text = "OPPONENT";
                    _roleText.color = new Color(0.70f, 0.75f, 0.85f);
                }
            }

            SetConnected(isConnected);
            SetTurnActive(false);
            SetConsecutiveSixes(0);
        }

        public void SetTurnActive(bool isActive)
        {
            _isTurnActive = isActive;
            if (_turnGlow != null) _turnGlow.gameObject.SetActive(isActive);
            if (_crownIcon != null) _crownIcon.SetActive(isActive);
        }

        public void SetConsecutiveSixes(int count)
        {
            if (_sixesPips != null)
            {
                for (int i = 0; i < _sixesPips.Length; i++)
                {
                    if (_sixesPips[i] != null)
                    {
                        bool lit = (i < count);
                        _sixesPips[i].color = lit ? new Color(1.0f, 0.85f, 0.20f, 1f) : new Color(0.25f, 0.28f, 0.35f, 0.45f);
                    }
                }
            }
        }

        public void SetConnected(bool isConnected)
        {
            if (_offlineBadge != null)
            {
                _offlineBadge.SetActive(!isConnected);
            }
        }
    }
}
