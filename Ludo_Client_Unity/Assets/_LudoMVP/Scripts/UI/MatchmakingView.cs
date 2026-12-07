using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ludo.UI
{
    public class MatchmakingView : MonoBehaviour
    {
        [SerializeField] private TMP_InputField _nameInput;
        [SerializeField] private Button _twoPlayerBtn;
        [SerializeField] private Button _fourPlayerBtn;
        [SerializeField] private Button _quickPlayBtn;
        [SerializeField] private TMP_Text _statusText;

        private int _preferredPlayers = 2;

        public event Action<string, int> OnJoinMatchRequested;

        public void BindComponents(TMP_InputField nameInput, Button twoPlayerBtn, Button fourPlayerBtn, Button quickPlayBtn, TMP_Text statusText)
        {
            _nameInput = nameInput;
            _twoPlayerBtn = twoPlayerBtn;
            _fourPlayerBtn = fourPlayerBtn;
            _quickPlayBtn = quickPlayBtn;
            _statusText = statusText;

            if (_twoPlayerBtn != null)
            {
                _twoPlayerBtn.onClick.RemoveAllListeners();
                _twoPlayerBtn.onClick.AddListener(() => SetPreferredPlayers(2));
            }
            if (_fourPlayerBtn != null)
            {
                _fourPlayerBtn.onClick.RemoveAllListeners();
                _fourPlayerBtn.onClick.AddListener(() => SetPreferredPlayers(4));
            }
            if (_quickPlayBtn != null)
            {
                _quickPlayBtn.onClick.RemoveAllListeners();
                _quickPlayBtn.onClick.AddListener(HandleQuickPlay);
            }
            if (_nameInput != null)
            {
                _nameInput.onSubmit.RemoveAllListeners();
                _nameInput.onSubmit.AddListener(_ => HandleQuickPlay());
            }

            SetPreferredPlayers(2);
            SetStatus("Ready to Play");
        }

        private void Awake()
        {
            if (_twoPlayerBtn != null) _twoPlayerBtn.onClick.AddListener(() => SetPreferredPlayers(2));
            if (_fourPlayerBtn != null) _fourPlayerBtn.onClick.AddListener(() => SetPreferredPlayers(4));
            if (_quickPlayBtn != null) _quickPlayBtn.onClick.AddListener(HandleQuickPlay);
            if (_nameInput != null) _nameInput.onSubmit.AddListener(_ => HandleQuickPlay());

            if (_nameInput != null && string.IsNullOrWhiteSpace(_nameInput.text))
            {
                _nameInput.text = $"Player_{UnityEngine.Random.Range(100, 999)}";
            }

            SetPreferredPlayers(2);
            SetStatus("Ready to Play");
        }

        private void Update()
        {
            if (gameObject.activeInHierarchy && _quickPlayBtn != null && _quickPlayBtn.interactable)
            {
                if (UnityEngine.InputSystem.Keyboard.current != null &&
                    (UnityEngine.InputSystem.Keyboard.current.enterKey.wasPressedThisFrame ||
                     UnityEngine.InputSystem.Keyboard.current.numpadEnterKey.wasPressedThisFrame))
                {
                    HandleQuickPlay();
                }
            }
        }

        public void SetPreferredPlayers(int count)
        {
            _preferredPlayers = count;
            if (_twoPlayerBtn != null)
                _twoPlayerBtn.image.color = (count == 2) ? Color.white : new Color(0.45f, 0.50f, 0.60f, 0.85f);
            if (_fourPlayerBtn != null)
                _fourPlayerBtn.image.color = (count == 4) ? Color.white : new Color(0.45f, 0.50f, 0.60f, 0.85f);
        }

        public void SetStatus(string msg)
        {
            if (_statusText != null) _statusText.text = msg;
        }

        private void HandleQuickPlay()
        {
            string name = _nameInput != null && !string.IsNullOrWhiteSpace(_nameInput.text)
                ? _nameInput.text.Trim()
                : $"Player_{UnityEngine.Random.Range(100, 999)}";

            SetStatus("Searching for match...");
            if (_quickPlayBtn != null) _quickPlayBtn.interactable = false;

            OnJoinMatchRequested?.Invoke(name, _preferredPlayers);
        }

        public void Show()
        {
            gameObject.SetActive(true);
            if (_quickPlayBtn != null) _quickPlayBtn.interactable = true;
            SetStatus("Ready to Play");
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
