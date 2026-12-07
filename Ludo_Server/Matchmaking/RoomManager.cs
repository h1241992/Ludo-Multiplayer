using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Ludo.Contracts.Requests;
using Ludo.Engine;
using Ludo.Networking;

namespace Ludo.Matchmaking;

public class RoomManager
{
    private readonly ConcurrentDictionary<string, LudoRoom> _activeRooms = new();
    private readonly List<PlayerConnection> _twoPlayerQueue = new();
    private readonly List<PlayerConnection> _fourPlayerQueue = new();
    private readonly object _queueLock = new();

    public int ActiveRoomCount => _activeRooms.Count;

    public Task JoinMatchAsync(PlayerConnection player, JoinMatchRequestDto request)
    {
        player.DisplayName = string.IsNullOrWhiteSpace(request.DisplayName)
            ? $"Player_{player.PlayerId[..4]}"
            : request.DisplayName.Trim();

        int targetSize = (request.PreferredPlayers == 2) ? 2 : 4;
        List<PlayerConnection>? matchedPlayers = null;
        LudoRoom? newRoom = null;

        lock (_queueLock)
        {
            // Clean player from queues if already queued
            _twoPlayerQueue.RemoveAll(p => p.PlayerId == player.PlayerId);
            _fourPlayerQueue.RemoveAll(p => p.PlayerId == player.PlayerId);

            var queue = (targetSize == 2) ? _twoPlayerQueue : _fourPlayerQueue;
            queue.Add(player);

            if (queue.Count >= targetSize)
            {
                matchedPlayers = queue.Take(targetSize).ToList();
                queue.RemoveRange(0, targetSize);

                string roomId = $"room_{Guid.NewGuid():N}"[..12];
                newRoom = new LudoRoom(roomId, targetSize);
                newRoom.OnRoomFinished = (id) =>
                {
                    _ = Task.Run(async () =>
                    {
                        await Task.Delay(100);
                        if (_activeRooms.TryRemove(id, out var finishedRoom))
                        {
                            finishedRoom.Dispose();
                        }
                    });
                };
                _activeRooms[roomId] = newRoom;
            }
        }

        if (newRoom != null && matchedPlayers != null)
        {
            _ = Task.Run(() => newRoom.StartGameAsync(matchedPlayers));
        }

        return Task.CompletedTask;
    }

    public bool TryGetRoom(string roomId, out LudoRoom? room)
    {
        return _activeRooms.TryGetValue(roomId, out room);
    }

    public async Task HandleDisconnectAsync(PlayerConnection player)
    {
        lock (_queueLock)
        {
            _twoPlayerQueue.RemoveAll(p => p.PlayerId == player.PlayerId);
            _fourPlayerQueue.RemoveAll(p => p.PlayerId == player.PlayerId);
        }

        if (!string.IsNullOrEmpty(player.RoomId) && _activeRooms.TryGetValue(player.RoomId, out var room))
        {
            await room.HandleDisconnectAsync(player.PlayerId);
        }
    }
}

