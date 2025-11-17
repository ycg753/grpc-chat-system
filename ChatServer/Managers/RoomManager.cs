using System.Collections.Concurrent;
using System.Linq;
using ChatServer.Models;
using Chat.Grpc;
using Grpc.Core;
using Microsoft.Extensions.Logging;

namespace ChatServer.Managers;

public class RoomManager
{
    private readonly ConcurrentDictionary<string, RoomState> _rooms = new();
    private readonly ILogger<RoomManager> _logger;

    public RoomManager(ILogger<RoomManager> logger)
    {
        _logger = logger;
    }

    public ChatRoom CreateRoom(string roomName, string ownerClientId)
    {
        var roomId = Guid.NewGuid().ToString("N");
        var room = new ChatRoom(roomId, roomName, ownerClientId);
        _rooms[roomId] = new RoomState(room);
        _logger.LogInformation("방 생성됨: {RoomName} (RoomId: {RoomId}, Owner: {OwnerClientId})", roomName, roomId, ownerClientId);
        return room;
    }

    public IReadOnlyCollection<RoomInfo> ListRooms()
    {
        return _rooms.Values
            .Select(state => new RoomInfo
            {
                RoomId = state.Room.RoomId,
                RoomName = state.Room.RoomName,
                OwnerClientId = state.Room.OwnerClientId
            })
            .ToList();
    }

    public bool TryGetRoom(string roomId, out ChatRoom? room)
    {
        if (_rooms.TryGetValue(roomId, out var state))
        {
            room = state.Room;
            return true;
        }

        room = null;
        return false;
    }

    public Task RegisterParticipantAsync(string roomId, string clientId, string userName, IServerStreamWriter<JoinRoomResponse> stream)
    {
        if (!_rooms.TryGetValue(roomId, out var state))
        {
            throw new InvalidOperationException("존재하지 않는 방입니다.");
        }

        state.Streams[clientId] = stream;
        state.Room.AddParticipant(clientId, userName);
        _logger.LogInformation("사용자 방 참여: {UserName} (ClientId: {ClientId}) -> {RoomId}", userName, clientId, roomId);

        var joinMessage = new ChatMessage(roomId, clientId, userName, $"{userName}님이 입장했습니다.", isSystem: true);
        return BroadcastMessageAsync(joinMessage);
    }

    public async Task BroadcastChatAsync(string roomId, ChatMessage message)
    {
        await BroadcastMessageAsync(message);
    }

    public Task UnregisterParticipantAsync(string roomId, string clientId)
    {
        if (!_rooms.TryGetValue(roomId, out var state))
        {
            return Task.CompletedTask;
        }

        state.Streams.TryRemove(clientId, out _);
        var userName = state.Room.Participants.TryGetValue(clientId, out var name) ? name : clientId;
        state.Room.RemoveParticipant(clientId);
        _logger.LogInformation("사용자 방 퇴장: {UserName} (ClientId: {ClientId}) <- {RoomId}", userName, clientId, roomId);

        var leaveMessage = new ChatMessage(roomId, clientId, userName, $"{userName}님이 퇴장했습니다.", isSystem: true);
        var broadcastTask = BroadcastMessageAsync(leaveMessage);

        if (!state.Room.HasParticipants)
        {
            _rooms.TryRemove(roomId, out _);
            _logger.LogInformation("빈 방 제거됨: {RoomId}", roomId);
        }

        return broadcastTask;
    }

    private async Task BroadcastMessageAsync(ChatMessage message)
    {
        if (!_rooms.TryGetValue(message.RoomId, out var state))
        {
            return;
        }

        var response = new JoinRoomResponse
        {
            RoomId = message.RoomId,
            ClientId = message.SenderId,
            UserName = message.SenderName,
            Content = message.Content,
            SentTime = new DateTimeOffset(message.SentTime).ToUnixTimeMilliseconds(),
            IsSystem = message.IsSystem
        };

        foreach (var kvp in state.Streams.ToArray())
        {
            try
            {
                await kvp.Value.WriteAsync(response);
            }
            catch (RpcException)
            {
                state.Streams.TryRemove(kvp.Key, out _);
            }
        }
    }

    private sealed record RoomState(ChatRoom Room)
    {
        public ConcurrentDictionary<string, IServerStreamWriter<JoinRoomResponse>> Streams { get; } = new();
    }
}

