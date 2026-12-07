#nullable enable
using System;
using System.Linq;
using UnityEngine;
using Ludo.Board2D;
using Ludo.Contracts.Broadcasts;
using Ludo.Networking;
using Ludo.UI;

namespace Ludo.Core
{
    public class GameSessionController : MonoBehaviour
    {
        private static readonly Color[] SeatColors = new Color[]
        {
            ProceduralBoardBuilder.RedColor,
            ProceduralBoardBuilder.GreenColor,
            ProceduralBoardBuilder.YellowColor,
            ProceduralBoardBuilder.BlueColor
        };

        [Header("Networking")]
        [SerializeField] private LudoWebSocketClient _webSocketClient;
        [SerializeField] private ClientMessageRouter _messageRouter;

        [Header("Board & Animation")]
        [SerializeField] private BoardOrientationController _orientationController;
        [SerializeField] private TokenMovementAnimator _movementAnimator;
        [SerializeField] private WaypointResolver _waypointResolver;
        [SerializeField] private ProceduralBoardBuilder _boardBuilder;

        [Header("UI Views")]
        [SerializeField] private MatchmakingView _matchmakingView;
        [SerializeField] private HudManagerView _hudManagerView;
        [SerializeField] private DiceRollerView _diceRollerView;
        [SerializeField] private TurnTimerRingView _turnTimerRingView;
        [SerializeField] private GameOverPopupView _gameOverPopupView;
        [SerializeField] private TurnAnnouncementBannerView _announcementBannerView;

        public LocalGameState State { get; } = new();
        private TokenController2D[] _allTokens = Array.Empty<TokenController2D>();

        private async void Start()
        {
            FindReferencesIfMissing();
            HookEvents();

            // Connect WebSocket to server
            if (_webSocketClient != null && !_webSocketClient.IsConnected)
            {
                await _webSocketClient.ConnectAsync();
            }

            if (_matchmakingView != null)
            {
                _matchmakingView.Show();
            }
        }

        private void OnValidate()
        {
            FindReferencesIfMissing();
        }

        public void FindReferencesIfMissing()
        {
            if (_webSocketClient == null) _webSocketClient = FindAnyObjectByType<LudoWebSocketClient>();
            if (_messageRouter == null) _messageRouter = FindAnyObjectByType<ClientMessageRouter>();
            if (_orientationController == null) _orientationController = FindAnyObjectByType<BoardOrientationController>();
            if (_movementAnimator == null) _movementAnimator = FindAnyObjectByType<TokenMovementAnimator>();
            if (_waypointResolver == null) _waypointResolver = FindAnyObjectByType<WaypointResolver>();
            if (_boardBuilder == null) _boardBuilder = FindAnyObjectByType<ProceduralBoardBuilder>();

            if (_matchmakingView == null) _matchmakingView = FindAnyObjectByType<MatchmakingView>(FindObjectsInactive.Include);
            if (_hudManagerView == null) _hudManagerView = FindAnyObjectByType<HudManagerView>(FindObjectsInactive.Include);
            if (_diceRollerView == null) _diceRollerView = FindAnyObjectByType<DiceRollerView>(FindObjectsInactive.Include);
            if (_turnTimerRingView == null) _turnTimerRingView = FindAnyObjectByType<TurnTimerRingView>(FindObjectsInactive.Include);
            if (_gameOverPopupView == null) _gameOverPopupView = FindAnyObjectByType<GameOverPopupView>(FindObjectsInactive.Include);
            if (_announcementBannerView == null) _announcementBannerView = FindAnyObjectByType<TurnAnnouncementBannerView>(FindObjectsInactive.Include);

            _allTokens = FindObjectsByType<TokenController2D>(FindObjectsSortMode.None);
        }

        private void HookEvents()
        {
            if (_matchmakingView != null)
                _matchmakingView.OnJoinMatchRequested += HandleJoinMatchRequested;

            if (_diceRollerView != null)
                _diceRollerView.OnRollClicked += HandleRollClicked;

            if (_gameOverPopupView != null)
                _gameOverPopupView.OnReturnToLobbyClicked += HandleReturnToLobby;

            if (_messageRouter != null)
            {
                _messageRouter.OnMatchStarted += HandleMatchStarted;
                _messageRouter.OnTurnStarted += HandleTurnStarted;
                _messageRouter.OnDiceRolled += HandleDiceRolled;
                _messageRouter.OnBoardUpdated += HandleBoardUpdated;
                _messageRouter.OnMatchEnded += HandleMatchEnded;
                _messageRouter.OnPlayerConnectionChanged += HandlePlayerConnectionChanged;
                _messageRouter.OnErrorReceived += HandleErrorReceived;
            }

            foreach (var token in _allTokens)
            {
                token.OnClicked += HandleTokenClicked;
            }
        }

        private async void HandleJoinMatchRequested(string displayName, int preferredPlayers)
        {
            if (_webSocketClient != null && !_webSocketClient.IsConnected)
            {
                await _webSocketClient.ConnectAsync();
            }

            if (_messageRouter != null)
            {
                await _messageRouter.SendJoinMatchAsync(displayName, preferredPlayers);
            }
        }

        private async void HandleRollClicked()
        {
            if (_messageRouter != null)
            {
                await _messageRouter.SendRollDiceAsync();
            }
        }

        private async void HandleTokenClicked(TokenController2D token)
        {
            // Send token selection to server
            if (_messageRouter != null)
            {
                await _messageRouter.SendSelectTokenAsync(token.TokenId);
            }

            // Immediately clear selection highlights on all tokens
            SetAllTokensSelectable(false);
        }

        private void HandleMatchStarted(MatchStartedDto match)
        {
            State.InitializeMatch(match);

            if (_matchmakingView != null) _matchmakingView.Hide();
            if (_gameOverPopupView != null) _gameOverPopupView.Hide();
            if (_diceRollerView != null) _diceRollerView.ResetState();

            if (_announcementBannerView != null)
            {
                _announcementBannerView.ShowCustom("MATCH STARTED!", "Get ready for the first turn!", Color.white, Color.white);
            }

            // Rotate board so local yard is at bottom-left
            if (_orientationController != null)
            {
                _orientationController.ApplyOrientation(match.LocalSeatIndex, _allTokens);
            }

            // Setup HUD cards
            if (_hudManagerView != null)
            {
                _hudManagerView.SetupHud(match.LocalSeatIndex, match.Players, SeatColors);
            }

            // Reset token positions in yards
            foreach (var token in _allTokens)
            {
                token.CurrentRelativeStep = -1;
                var yardWp = _waypointResolver != null
                    ? _waypointResolver.GetWaypointTransform(token.SeatIndex, token.TokenId, -1)
                    : null;
                if (yardWp != null) token.transform.position = yardWp.position;
            }
            TileStackingOrganizer.ReorganizeAll(_waypointResolver, _allTokens);
        }

        private void HandleTurnStarted(TurnStartedDto turn)
        {
            State.UpdateTurn(turn);

            if (_hudManagerView != null)
            {
                _hudManagerView.SetActiveTurn(turn.ActiveSeatIndex, turn.ConsecutiveSixes);
            }

            bool isMyTurn = (turn.ActiveSeatIndex == State.LocalSeatIndex);
            var activePlayer = State.GetPlayer(turn.ActiveSeatIndex);
            string activePlayerName = activePlayer?.DisplayName ?? $"Player {turn.ActiveSeatIndex + 1}";
            Color activeColor = (turn.ActiveSeatIndex >= 0 && turn.ActiveSeatIndex < SeatColors.Length)
                ? SeatColors[turn.ActiveSeatIndex]
                : Color.white;

            if (_announcementBannerView != null)
            {
                _announcementBannerView.ShowTurn(activePlayerName, isMyTurn, activeColor);
            }

            if (_diceRollerView != null)
            {
                _diceRollerView.SetInteractable(isMyTurn);
                if (isMyTurn)
                {
                    _diceRollerView.SetHint("YOUR TURN — TAP THE DICE TO ROLL!");
                }
                else
                {
                    _diceRollerView.SetHint($"{activePlayerName.ToUpper()}'S TURN...");
                }
            }

            if (_turnTimerRingView != null)
            {
                _turnTimerRingView.StartTimer(turn.TurnDurationSeconds);
            }

            SetAllTokensSelectable(false);
        }

        private void HandleDiceRolled(DiceRolledDto dice)
        {
            if (_turnTimerRingView != null)
            {
                _turnTimerRingView.StopTimer();
            }

            if (_diceRollerView != null)
            {
                _diceRollerView.PlayRollAnimation(dice.DiceValue, () =>
                {
                    bool isMyTurn = (dice.SeatIndex == State.LocalSeatIndex);
                    var player = State.GetPlayer(dice.SeatIndex);
                    string playerName = player?.DisplayName ?? $"Player {dice.SeatIndex + 1}";
                    bool hasMoves = dice.ValidTokenIds.Length > 0;
                    bool canDeployYard = isMyTurn && dice.DiceValue == 6 &&
                        _allTokens.Any(t => t.SeatIndex == dice.SeatIndex && t.CurrentRelativeStep == -1 && dice.ValidTokenIds.Contains(t.TokenId));

                    if (_announcementBannerView != null)
                    {
                        _announcementBannerView.ShowRollResult(playerName, isMyTurn, dice.DiceValue, hasMoves, canDeployYard);
                    }

                    if (isMyTurn && !dice.IsAutoMove && hasMoves)
                    {
                        _diceRollerView.SetHint("TAP A GLOWING PAWN TO MOVE!");

                        // Highlight clickable valid tokens
                        foreach (var id in dice.ValidTokenIds)
                        {
                            var token = _allTokens.FirstOrDefault(t => t.SeatIndex == dice.SeatIndex && t.TokenId == id);
                            if (token != null) token.SetSelectable(true);
                        }

                        if (_turnTimerRingView != null && dice.MoveTimeoutSeconds > 0)
                        {
                            _turnTimerRingView.StartTimer(dice.MoveTimeoutSeconds);
                        }
                    }
                    else
                    {
                        SetAllTokensSelectable(false);
                        if (State.IsMyTurn && _diceRollerView != null && _diceRollerView.CanRoll)
                        {
                            _diceRollerView.SetHint("YOUR TURN — TAP THE DICE TO ROLL!");
                        }
                        else if (isMyTurn)
                        {
                            _diceRollerView.SetHint(hasMoves ? "MOVING PAWN..." : "NO MOVES AVAILABLE");
                        }
                        else
                        {
                            _diceRollerView.SetHint(hasMoves ? $"{playerName.ToUpper()} MOVING..." : "NO MOVES AVAILABLE");
                        }
                    }
                });
            }
        }

        private void HandleBoardUpdated(BoardUpdatedDto update)
        {
            if (_turnTimerRingView != null)
            {
                _turnTimerRingView.StopTimer();
            }

            SetAllTokensSelectable(false);

            var movingToken = _allTokens.FirstOrDefault(t => t.SeatIndex == update.SeatIndex && t.TokenId == update.TokenId);
            TokenController2D? capturedPlayerToken = null;

            if (update.CapturedToken != null)
            {
                capturedPlayerToken = _allTokens.FirstOrDefault(t =>
                    t.SeatIndex == update.CapturedToken.SeatIndex &&
                    t.TokenId == update.CapturedToken.TokenId);

                var attacker = State.GetPlayer(update.SeatIndex);
                var victim = State.GetPlayer(update.CapturedToken.SeatIndex);
                Color attColor = (update.SeatIndex >= 0 && update.SeatIndex < SeatColors.Length)
                    ? SeatColors[update.SeatIndex]
                    : Color.red;

                _announcementBannerView?.ShowCapture(
                    attacker?.DisplayName ?? $"Player {update.SeatIndex + 1}",
                    victim?.DisplayName ?? $"Player {update.CapturedToken.SeatIndex + 1}",
                    attColor
                );
            }
            else if (update.EarnedBonusRoll)
            {
                var player = State.GetPlayer(update.SeatIndex);
                Color pColor = (update.SeatIndex >= 0 && update.SeatIndex < SeatColors.Length)
                    ? SeatColors[update.SeatIndex]
                    : Color.yellow;
                _announcementBannerView?.ShowBonusTurn(player?.DisplayName ?? $"Player {update.SeatIndex + 1}", pColor);
            }
            else if (update.ToStep == 56)
            {
                var player = State.GetPlayer(update.SeatIndex);
                Color pColor = (update.SeatIndex >= 0 && update.SeatIndex < SeatColors.Length)
                    ? SeatColors[update.SeatIndex]
                    : Color.green;
                _announcementBannerView?.ShowPawnReachedHome(player?.DisplayName ?? $"Player {update.SeatIndex + 1}", pColor);
            }

            if (_movementAnimator != null)
            {
                _movementAnimator.AnimateMove(update, movingToken, capturedPlayerToken, _allTokens, () =>
                {
                    State.ApplyBoardUpdate(update);
                    if (State.IsMyTurn && _diceRollerView != null)
                    {
                        _diceRollerView.SetInteractable(true);
                        _diceRollerView.SetHint("YOUR TURN — TAP THE DICE TO ROLL!");
                    }
                });
            }
            else
            {
                State.ApplyBoardUpdate(update);
                if (State.IsMyTurn && _diceRollerView != null)
                {
                    _diceRollerView.SetInteractable(true);
                    _diceRollerView.SetHint("YOUR TURN — TAP THE DICE TO ROLL!");
                }
            }
        }

        private void HandleMatchEnded(MatchEndedDto ended)
        {
            if (_turnTimerRingView != null) _turnTimerRingView.StopTimer();
            if (_diceRollerView != null) _diceRollerView.SetInteractable(false);
            SetAllTokensSelectable(false);

            var winner = State.GetPlayer(ended.WinnerSeatIndex);
            string winnerName = winner != null ? winner.DisplayName : $"Seat {ended.WinnerSeatIndex}";
            Color winnerColor = (ended.WinnerSeatIndex >= 0 && ended.WinnerSeatIndex < SeatColors.Length)
                ? SeatColors[ended.WinnerSeatIndex]
                : Color.white;

            if (_announcementBannerView != null)
            {
                _announcementBannerView.ShowCustom("MATCH OVER!", $"{winnerName} won the match!", winnerColor, winnerColor);
            }

            if (_gameOverPopupView != null)
            {
                _gameOverPopupView.Show(winnerName, winnerColor, ended.Reason);
            }
        }

        private void HandlePlayerConnectionChanged(PlayerConnectionChangedDto connChanged)
        {
            State.UpdatePlayerConnection(connChanged);
            if (_hudManagerView != null)
            {
                _hudManagerView.UpdateConnection(connChanged.SeatIndex, connChanged.IsConnected);
            }
        }

        private void HandleErrorReceived(ErrorDto error)
        {
            Debug.LogWarning($"[GameSessionController] Server Error: {error.ErrorCode} - {error.Message}");
            if (_matchmakingView != null && !State.IsMatchActive)
            {
                _matchmakingView.SetStatus($"Error: {error.Message}");
            }
        }

        private void HandleReturnToLobby()
        {
            State.Reset();
            if (_gameOverPopupView != null) _gameOverPopupView.Hide();
            if (_matchmakingView != null) _matchmakingView.Show();
            if (_diceRollerView != null) _diceRollerView.ResetState();
        }

        private void SetAllTokensSelectable(bool selectable)
        {
            foreach (var token in _allTokens)
            {
                if (token != null) token.SetSelectable(selectable);
            }
        }

        private void OnDestroy()
        {
            if (_matchmakingView != null)
                _matchmakingView.OnJoinMatchRequested -= HandleJoinMatchRequested;

            if (_diceRollerView != null)
                _diceRollerView.OnRollClicked -= HandleRollClicked;

            if (_gameOverPopupView != null)
                _gameOverPopupView.OnReturnToLobbyClicked -= HandleReturnToLobby;

            if (_messageRouter != null)
            {
                _messageRouter.OnMatchStarted -= HandleMatchStarted;
                _messageRouter.OnTurnStarted -= HandleTurnStarted;
                _messageRouter.OnDiceRolled -= HandleDiceRolled;
                _messageRouter.OnBoardUpdated -= HandleBoardUpdated;
                _messageRouter.OnMatchEnded -= HandleMatchEnded;
                _messageRouter.OnPlayerConnectionChanged -= HandlePlayerConnectionChanged;
                _messageRouter.OnErrorReceived -= HandleErrorReceived;
            }

            foreach (var token in _allTokens)
            {
                if (token != null) token.OnClicked -= HandleTokenClicked;
            }
        }
    }
}

