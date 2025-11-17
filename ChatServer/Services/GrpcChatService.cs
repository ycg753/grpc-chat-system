using Chat.Grpc;
using ChatServer.Managers;
using ChatServer.Models;
using Grpc.Core;
using Microsoft.Extensions.Logging;
using System.Linq;

namespace ChatServer.Services;

public class GrpcChatService : ChatService.ChatServiceBase
{
    private readonly SessionManager _sessionManager;
    private readonly RoomManager _roomManager;
    private readonly ILogger<GrpcChatService> _logger;

    public GrpcChatService(SessionManager sessionManager, RoomManager roomManager, ILogger<GrpcChatService> logger)
    {
        _sessionManager = sessionManager;
        _roomManager = roomManager;
        _logger = logger;
    }

    public override Task<ConnectResponse> Connect(ConnectRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.UserName))
        {
            return Task.FromResult(new ConnectResponse
            {
                Success = false,
                Message = "유효한 사용자 이름을 입력하세요."
            });
        }

        if (!_sessionManager.TryCreateSession(request.UserName, out var session, out var error))
        {
            return Task.FromResult(new ConnectResponse
            {
                Success = false,
                Message = error ?? "세션 생성에 실패했습니다."
            });
        }

        _logger.LogInformation("새 사용자 접속: {UserName} ({ClientId})", session.UserName, session.ClientId);

        return Task.FromResult(new ConnectResponse
        {
            Success = true,
            ClientId = session.ClientId,
            Message = "서버에 정상적으로 연결되었습니다."
        });
    }

    public override async Task<DisconnectResponse> Disconnect(DisconnectRequest request, ServerCallContext context)
    {
        if (!_sessionManager.TryGetSession(request.ClientId, out var session))
        {
            return new DisconnectResponse { Success = false };
        }

        foreach (var roomId in session.JoinedRooms.ToList())
        {
            await _roomManager.UnregisterParticipantAsync(roomId, session.ClientId);
        }

        _sessionManager.RemoveSession(session.ClientId);
        _logger.LogInformation("사용자 접속 종료: {ClientId}", session.ClientId);

        return new DisconnectResponse { Success = true };
    }

    public override Task<CreateRoomResponse> CreateRoom(CreateRoomRequest request, ServerCallContext context)
    {
        if (!_sessionManager.TryGetSession(request.ClientId, out var session))
        {
            return Task.FromResult(new CreateRoomResponse
            {
                Success = false,
                Message = "유효하지 않은 클라이언트입니다."
            });
        }

        if (string.IsNullOrWhiteSpace(request.RoomName))
        {
            return Task.FromResult(new CreateRoomResponse
            {
                Success = false,
                Message = "방 이름을 입력해주세요."
            });
        }

        var room = _roomManager.CreateRoom(request.RoomName.Trim(), session.ClientId);
        _logger.LogInformation("방 생성: {RoomName} ({RoomId})", room.RoomName, room.RoomId);

        return Task.FromResult(new CreateRoomResponse
        {
            Success = true,
            RoomId = room.RoomId,
            Message = $"\"{room.RoomName}\" 방이 생성되었습니다."
        });
    }

    public override Task<ListRoomsResponse> ListRooms(ListRoomsRequest request, ServerCallContext context)
    {
        var response = new ListRoomsResponse();
        response.Rooms.AddRange(_roomManager.ListRooms());
        return Task.FromResult(response);
    }

    public override async Task JoinRoom(IAsyncStreamReader<JoinRoomRequest> requestStream, IServerStreamWriter<JoinRoomResponse> responseStream, ServerCallContext context)
    {
        if (!await requestStream.MoveNext(context.CancellationToken))
        {
            return;
        }

        var joinRequest = requestStream.Current;
        if (!_sessionManager.TryGetSession(joinRequest.ClientId, out var session))
        {
            throw new RpcException(new Status(StatusCode.NotFound, "세션을 찾을 수 없습니다."));
        }

        if (!_roomManager.TryGetRoom(joinRequest.RoomId, out _))
        {
            throw new RpcException(new Status(StatusCode.NotFound, "방을 찾을 수 없습니다."));
        }

        session.AddStream(joinRequest.RoomId, responseStream);
        await _roomManager.RegisterParticipantAsync(joinRequest.RoomId, session.ClientId, session.UserName, responseStream);

        try
        {
            while (await requestStream.MoveNext(context.CancellationToken))
            {
                var incoming = requestStream.Current;

                if (string.IsNullOrWhiteSpace(incoming.Content))
                {
                    continue;
                }

                var chatMessage = new ChatMessage(
                    incoming.RoomId,
                    session.ClientId,
                    session.UserName,
                    incoming.Content,
                    incoming.IsSystem);

                await _roomManager.BroadcastChatAsync(incoming.RoomId, chatMessage);
            }
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.Cancelled)
        {
            _logger.LogDebug("클라이언트 스트림 취소: {ClientId}", session.ClientId);
        }
        finally
        {
            session.RemoveStream(joinRequest.RoomId);
            await _roomManager.UnregisterParticipantAsync(joinRequest.RoomId, session.ClientId);
        }
    }
}

