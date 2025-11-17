using System.Collections.Concurrent;
using System.Linq;
using Grpc.Core;

namespace ChatServer.Models;

public class ChatSession
{
    private readonly ConcurrentDictionary<string, IServerStreamWriter<Chat.Grpc.JoinRoomResponse>> _streams = new();
    private readonly ConcurrentDictionary<string, byte> _joinedRooms = new();

    public ChatSession(string clientId, string userName)
    {
        ClientId = clientId;
        UserName = userName;
        ConnectedAt = DateTime.UtcNow;
    }

    public string ClientId { get; }
    public string UserName { get; }
    public DateTime ConnectedAt { get; }

    public IReadOnlyCollection<string> JoinedRooms => _joinedRooms.Keys.ToArray();

    public void AddStream(string roomId, IServerStreamWriter<Chat.Grpc.JoinRoomResponse> stream)
    {
        _streams[roomId] = stream;
        _joinedRooms[roomId] = 0;
    }

    public void RemoveStream(string roomId)
    {
        _streams.TryRemove(roomId, out _);
        _joinedRooms.TryRemove(roomId, out _);
    }
}

