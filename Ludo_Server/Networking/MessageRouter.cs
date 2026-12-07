using System;
using System.Text.Json;
using System.Threading.Tasks;
using Ludo.Contracts;
using Ludo.Contracts.Requests;
using Ludo.Matchmaking;

namespace Ludo.Networking;

public class MessageRouter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private readonly RoomManager _roomManager;

    public MessageRouter(RoomManager roomManager)
    {
        _roomManager = roomManager ?? throw new ArgumentNullException(nameof(roomManager));
    }

    public async Task RouteMessageAsync(PlayerConnection connection, ReadOnlyMemory<byte> utf8Message)
    {
        try
        {
            var envelope = JsonSerializer.Deserialize<WsEnvelopeDto>(utf8Message.Span, JsonOptions);
            if (envelope == null || string.IsNullOrEmpty(envelope.EventType))
            {
                _ = connection.SendErrorAsync(ErrorCodes.InvalidState, "Invalid message envelope.");
                return;
            }

            switch (envelope.EventType)
            {
                case EventTypes.JoinMatch:
                {
                    JoinMatchRequestDto? req = null;
                    if (envelope.Data is JsonElement jsonElement)
                    {
                        req = jsonElement.Deserialize<JoinMatchRequestDto>(JsonOptions);
                    }
                    else if (envelope.Data != null)
                    {
                        string raw = envelope.Data.ToString() ?? "{}";
                        req = JsonSerializer.Deserialize<JoinMatchRequestDto>(raw, JsonOptions);
                    }

                    req ??= new JoinMatchRequestDto();
                    await _roomManager.JoinMatchAsync(connection, req);
                    break;
                }

                case EventTypes.RollDice:
                {
                    if (string.IsNullOrEmpty(connection.RoomId) ||
                        !_roomManager.TryGetRoom(connection.RoomId, out var room) ||
                        room == null)
                    {
                        _ = connection.SendErrorAsync(ErrorCodes.InvalidState, "Player is not in an active room.");
                        return;
                    }

                    await room.HandleRollDiceAsync(connection.PlayerId);
                    break;
                }

                case EventTypes.SelectToken:
                {
                    SelectTokenRequestDto? req = null;
                    if (envelope.Data is JsonElement jsonElement)
                    {
                        req = jsonElement.Deserialize<SelectTokenRequestDto>(JsonOptions);
                    }
                    else if (envelope.Data != null)
                    {
                        string raw = envelope.Data.ToString() ?? "{}";
                        req = JsonSerializer.Deserialize<SelectTokenRequestDto>(raw, JsonOptions);
                    }

                    if (req == null)
                    {
                        _ = connection.SendErrorAsync(ErrorCodes.InvalidTokenSelection, "Missing tokenId.");
                        return;
                    }

                    if (string.IsNullOrEmpty(connection.RoomId) ||
                        !_roomManager.TryGetRoom(connection.RoomId, out var room) ||
                        room == null)
                    {
                        _ = connection.SendErrorAsync(ErrorCodes.InvalidState, "Player is not in an active room.");
                        return;
                    }

                    await room.HandleSelectTokenAsync(connection.PlayerId, req.TokenId);
                    break;
                }

                default:
                {
                    _ = connection.SendErrorAsync(ErrorCodes.InvalidState, $"Unknown eventType '{envelope.EventType}'.");
                    break;
                }
            }
        }
        catch (JsonException ex)
        {
            _ = connection.SendErrorAsync(ErrorCodes.InvalidState, $"JSON Deserialization error: {ex.Message}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MessageRouter] Error routing message: {ex}");
            _ = connection.SendErrorAsync(ErrorCodes.InvalidState, "Internal server error.");
        }
    }
}

