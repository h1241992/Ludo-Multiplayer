using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Ludo.Board2D;

namespace Ludo.UI
{
    public class DiceRollerView : MonoBehaviour
    {
        [SerializeField] private Button _rollButton;
        [SerializeField] private Image _diceFaceImage;
        [SerializeField] private Image _glowImage;
        [SerializeField] private TMP_Text _hintText;

        public event Action OnRollClicked;
        private bool _isRolling;
        private bool _canRoll;
        private Coroutine _rollCoroutine;
        private Sprite[] _diceFaceSprites;
        private Vector3 _baseScale = Vector3.one;

        public bool CanRoll => _canRoll;
        public bool IsRolling => _isRolling;

        public void BindComponents(Button rollButton, Image diceFaceImage, Image glowImage, TMP_Text hintText)
        {
            _rollButton = rollButton;
            _diceFaceImage = diceFaceImage;
            _glowImage = glowImage;
            _hintText = hintText;

            if (_rollButton != null)
            {
                _baseScale = _rollButton.transform.localScale;
                _rollButton.onClick.RemoveAllListeners();
                _rollButton.onClick.AddListener(HandleRollButtonClick);
            }

            InitSprites();
            UpdateButtonState();
        }

        private void Awake()
        {
            if (_rollButton != null)
            {
                _baseScale = _rollButton.transform.localScale;
                _rollButton.onClick.RemoveAllListeners();
                _rollButton.onClick.AddListener(HandleRollButtonClick);
            }

            InitSprites();
            SetInteractable(false);
            SetHint("WAITING...");
        }

        private void InitSprites()
        {
            if (_diceFaceSprites == null || _diceFaceSprites.Length != 6)
            {
                _diceFaceSprites = new Sprite[6];
                for (int i = 0; i < 6; i++)
                {
                    _diceFaceSprites[i] = BoardSpriteGenerator.CreateDiceFaceSprite(i + 1, 128);
                }
            }

            if (_diceFaceImage != null && _diceFaceSprites.Length > 0 && _diceFaceImage.sprite == null)
            {
                _diceFaceImage.sprite = _diceFaceSprites[5]; // Default face 6
            }
        }

        private void Update()
        {
            // Defensive synchronization: ensure button interactability matches authoritative state
            bool shouldBeInteractable = _canRoll && !_isRolling;
            if (_rollButton != null && _rollButton.interactable != shouldBeInteractable)
            {
                _rollButton.interactable = shouldBeInteractable;
            }

            // Glow and hint pulsation when it's local player's turn to roll
            if (shouldBeInteractable)
            {
                float pulse = 1.0f + 0.12f * Mathf.Sin(Time.time * 5f);
                if (_rollButton != null)
                {
                    _rollButton.transform.localScale = _baseScale * pulse;
                }
                if (_glowImage != null)
                {
                    _glowImage.gameObject.SetActive(true);
                    float alpha = 0.5f + 0.35f * Mathf.Sin(Time.time * 6f);
                    _glowImage.color = new Color(1.0f, 0.85f, 0.2f, alpha);
                }
            }
            else
            {
                if (_rollButton != null && !_isRolling)
                {
                    _rollButton.transform.localScale = _baseScale;
                }
                if (_glowImage != null && !_isRolling)
                {
                    _glowImage.gameObject.SetActive(false);
                }
            }
        }

        public void SetInteractable(bool canRoll)
        {
            _canRoll = canRoll;
            UpdateButtonState();

            if (canRoll && !_isRolling)
            {
                SetHint("YOUR TURN — TAP THE DICE TO ROLL!");
            }
        }

        public void UpdateButtonState()
        {
            bool shouldBeInteractable = _canRoll && !_isRolling;
            if (_rollButton != null)
            {
                _rollButton.interactable = shouldBeInteractable;
                if (!shouldBeInteractable && !_isRolling)
                {
                    _rollButton.transform.localScale = _baseScale;
                }
            }

            if (_glowImage != null)
            {
                _glowImage.gameObject.SetActive(shouldBeInteractable);
            }
        }

        public void SetHint(string hint, Color? color = null)
        {
            if (_hintText != null)
            {
                _hintText.text = hint;
                _hintText.color = color ?? (hint.Contains("TAP") ? new Color(1.0f, 0.88f, 0.2f) : Color.white);
            }
        }

        private void HandleRollButtonClick()
        {
            if (!_canRoll || _isRolling) return;

            // Immediately disable interaction to prevent double-click
            _canRoll = false;
            UpdateButtonState();
            SetHint("ROLLING...");
            OnRollClicked?.Invoke();
        }

        public void PlayRollAnimation(int finalValue, Action onComplete = null)
        {
            if (!gameObject.activeInHierarchy)
            {
                gameObject.SetActive(true);
            }

            if (_rollCoroutine != null)
            {
                StopCoroutine(_rollCoroutine);
            }
            _rollCoroutine = StartCoroutine(RollRoutine(finalValue, onComplete));
        }

        private IEnumerator RollRoutine(int finalValue, Action onComplete)
        {
            _isRolling = true;
            UpdateButtonState();
            SetHint("ROLLING...");

            InitSprites();

            float duration = 0.55f;
            float elapsed = 0f;
            float step = 0.06f;

            try
            {
                while (elapsed < duration)
                {
                    elapsed += step;
                    int randomFace = UnityEngine.Random.Range(1, 7);
                    if (_diceFaceImage != null && _diceFaceSprites != null && randomFace - 1 < _diceFaceSprites.Length)
                    {
                        _diceFaceImage.sprite = _diceFaceSprites[randomFace - 1];
                    }

                    if (_rollButton != null)
                    {
                        float angle = UnityEngine.Random.Range(-18f, 18f);
                        _rollButton.transform.localEulerAngles = new Vector3(0, 0, angle);
                    }

                    yield return new WaitForSeconds(step);
                }

                // Set final face
                int finalIdx = Mathf.Clamp(finalValue - 1, 0, 5);
                if (_diceFaceImage != null && _diceFaceSprites != null && finalIdx < _diceFaceSprites.Length)
                {
                    _diceFaceImage.sprite = _diceFaceSprites[finalIdx];
                }

                if (_rollButton != null)
                {
                    _rollButton.transform.localEulerAngles = Vector3.zero;
                }

                // Elastic landing bounce animation
                float bounceElapsed = 0f;
                float bounceDuration = 0.25f;
                while (bounceElapsed < bounceDuration)
                {
                    bounceElapsed += Time.deltaTime;
                    float t = bounceElapsed / bounceDuration;
                    // Elastic overshoot curve
                    float s = 1.0f + 0.35f * Mathf.Sin(t * Mathf.PI);
                    if (_rollButton != null)
                    {
                        _rollButton.transform.localScale = _baseScale * s;
                    }
                    yield return null;
                }

                if (_rollButton != null)
                {
                    _rollButton.transform.localScale = _baseScale;
                }
            }
            finally
            {
                _isRolling = false;
                _rollCoroutine = null;
                UpdateButtonState();
            }

            onComplete?.Invoke();
        }

        public void ResetState()
        {
            if (_rollCoroutine != null)
            {
                StopCoroutine(_rollCoroutine);
                _rollCoroutine = null;
            }
            _isRolling = false;
            _canRoll = false;
            if (_rollButton != null)
            {
                _rollButton.transform.localScale = _baseScale;
                _rollButton.transform.localEulerAngles = Vector3.zero;
            }
            UpdateButtonState();
            SetHint("WAITING...");
        }
    }
}
