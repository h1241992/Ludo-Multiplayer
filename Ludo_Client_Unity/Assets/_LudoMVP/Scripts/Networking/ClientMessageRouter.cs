using System;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using UnityEngine;
using Ludo.Contracts;
using Ludo.Contracts.Broadcasts;
using Ludo.Contracts.Requests;

namespace Ludo.Networking
{
    public class ClientMessageRouter : MonoBehaviour
    {
        private static readonly JsonSerializerSettings SerializerSettings = new()
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            NullValueHandling = NullValueHandling.Ignore
        };

        [SerializeField] private LudoWebSocketClient _webSocketClient;

        // Server-to-Client Event Handlers
        public event Action<MatchStartedDto> OnMatchStarted;
        public event Action<TurnStartedDto> OnTurnStarted;
        public event Action<DiceRolledDto> OnDiceRolled;
        public event Action<BoardUpdatedDto> OnBoardUpdated;
        public event Action<MatchEndedDto> OnMatchEnded;
        public event Action<PlayerConnectionChangedDto> OnPlayerConnectionChanged;
        public event Action<ErrorDto> OnErrorReceived;

        private void Awake()
        {
            if (_webSocketClient == null)
            {
                _webSocketClient = GetComponent<LudoWebSocketClient>();
            }
        }

        private void OnEnable()
        {
            if (_webSocketClient != null)
            {
                _webSocketClient.OnMessageReceived += HandleRawMessage;
            }
        }

        private void OnDisable()
        {
            if (_webSocketClient != null)
            {
                _webSocketClient.OnMessageReceived -= HandleRawMessage;
            }
        }

        private void HandleRawMessage(string rawJson)
        {
            try
            {
                var jObject = JObject.Parse(rawJson);
                string eventType = jObject["eventType"]?.ToString();
                var dataToken = jObject["data"];

                if (string.IsNullOrEmpty(eventType) || dataToken == null)
                {
                    Debug.LogWarning($"[ClientMessageRouter] Malformed envelope received: {rawJson}");
                    return;
                }

                switch (eventType)
                {
                    case EventTypes.MatchStarted:
                        var matchStarted = dataToken.ToObject<MatchStartedDto>();
                        OnMatchStarted?.Invoke(matchStarted);
                        break;

                    case EventTypes.TurnStarted:
                        var turnStarted = dataToken.ToObject<TurnStartedDto>();
                        OnTurnStarted?.Invoke(turnStarted);
                        break;

                    case EventTypes.DiceRolled:
                        var diceRolled = dataToken.ToObject<DiceRolledDto>();
                        OnDiceRolled?.Invoke(diceRolled);
                        break;

                    case EventTypes.BoardUpdated:
                        var boardUpdated = dataToken.ToObject<BoardUpdatedDto>();
                        OnBoardUpdated?.Invoke(boardUpdated);
                        break;

                    case EventTypes.MatchEnded:
                        var matchEnded = dataToken.ToObject<MatchEndedDto>();
                        OnMatchEnded?.Invoke(matchEnded);
                        break;

                    case EventTypes.PlayerConnectionChanged:
                        var connChanged = dataToken.ToObject<PlayerConnectionChangedDto>();
                        OnPlayerConnectionChanged?.Invoke(connChanged);
                        break;

                    case EventTypes.Error:
                        var error = dataToken.ToObject<ErrorDto>();
                        OnErrorReceived?.Invoke(error);
                        break;

                    default:
                        Debug.LogWarning($"[ClientMessageRouter] Unhandled eventType: '{eventType}'");
                        break;
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ClientMessageRouter] Error parsing incoming message: {ex}\nRaw JSON: {rawJson}");
            }
        }

        // Client-to-Server Send Helpers

        public async Task<bool> SendJoinMatchAsync(string displayName, int preferredPlayers)
        {
            var req = new JoinMatchRequestDto
            {
                DisplayName = displayName,
                PreferredPlayers = preferredPlayers
            };
            return await SendEnvelopeAsync(EventTypes.JoinMatch, req);
        }

        public async Task<bool> SendRollDiceAsync()
        {
            var req = new RollDiceRequestDto();
            return await SendEnvelopeAsync(EventTypes.RollDice, req);
        }

        public async Task<bool> SendSelectTokenAsync(int tokenId)
        {
            var req = new SelectTokenRequestDto
            {
                TokenId = tokenId
            };
            return await SendEnvelopeAsync(EventTypes.SelectToken, req);
        }

        private async Task<bool> SendEnvelopeAsync<T>(string eventType, T data)
        {
            if (_webSocketClient == null || !_webSocketClient.IsConnected)
            {
                Debug.LogWarning($"[ClientMessageRouter] Cannot send '{eventType}': socket is not connected.");
                return false;
            }

            var envelope = new
            {
                eventType = eventType,
                timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                data = data
            };

            string json = JsonConvert.SerializeObject(envelope, SerializerSettings);
            return await _webSocketClient.SendJsonAsync(json);
        }
    }
}

