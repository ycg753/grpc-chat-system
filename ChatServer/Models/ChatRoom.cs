using System.Collections.Concurrent;

namespace ChatServer.Models;

public class ChatRoom
{
    private readonly ConcurrentDictionary<string, string> _participants = new();

    public ChatRoom(string roomId, string roomName, string ownerClientId)
    {
        RoomId = roomId;
        RoomName = roomName;
        OwnerClientId = ownerClientId;
        CreatedAt = DateTime.UtcNow;
    }

    public string RoomId { get; }
    public string RoomName { get; }
    public string OwnerClientId { get; }
    public DateTime CreatedAt { get; }

    public IReadOnlyDictionary<string, string> Participants => _participants;

    public void AddParticipant(string clientId, string userName)
    {
        _participants[clientId] = userName;
    }

    public void RemoveParticipant(string clientId)
    {
        _participants.TryRemove(clientId, out _);
    }

    public bool HasParticipants => !_participants.IsEmpty;
}





