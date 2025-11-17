using System.Net.Http;
using Chat.Grpc;
using Grpc.Net.Client;
using Grpc.Core;
using Microsoft.Extensions.Logging;

namespace ChatClient.Services;

public class GrpcChatClient : IDisposable
{
    private readonly GrpcChannel _channel;
    private readonly ChatService.ChatServiceClient _client;
    private readonly ILogger<GrpcChatClient> _logger;

    public GrpcChatClient(string address, ILogger<GrpcChatClient> logger)
    {
        _logger = logger;

        var httpHandler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        };

        var httpClient = new HttpClient(httpHandler);
        // Allow HTTP/2 over HTTP (insecure)
        httpClient.DefaultRequestVersion = new Version(2, 0);
        httpClient.DefaultVersionPolicy = HttpVersionPolicy.RequestVersionOrHigher;

        _channel = GrpcChannel.ForAddress(address, new GrpcChannelOptions
        {
            HttpClient = httpClient
        });

        _client = new ChatService.ChatServiceClient(_channel);
        _logger.LogInformation("gRPC 채널 생성됨: {Address}", address);
    }

    public ValueTask DisposeAsync() => new(_channel.ShutdownAsync());

    public void Dispose()
    {
        _logger.LogInformation("gRPC 채널 종료 중...");
        _channel.Dispose();
        _logger.LogInformation("gRPC 채널 종료됨");
    }

    public AsyncUnaryCall<ConnectResponse> ConnectAsync(ConnectRequest request, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("서버 연결 시도: {UserName}", request.UserName);
        return _client.ConnectAsync(request, cancellationToken: cancellationToken);
    }

    public AsyncUnaryCall<DisconnectResponse> DisconnectAsync(DisconnectRequest request, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("서버 연결 해제 시도: {ClientId}", request.ClientId);
        return _client.DisconnectAsync(request, cancellationToken: cancellationToken);
    }

    public AsyncUnaryCall<CreateRoomResponse> CreateRoomAsync(CreateRoomRequest request, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("방 생성 시도: {RoomName}", request.RoomName);
        return _client.CreateRoomAsync(request, cancellationToken: cancellationToken);
    }

    public AsyncUnaryCall<ListRoomsResponse> ListRoomsAsync(ListRoomsRequest request, CancellationToken cancellationToken = default) =>
        _client.ListRoomsAsync(request, cancellationToken: cancellationToken);

    public AsyncDuplexStreamingCall<JoinRoomRequest, JoinRoomResponse> JoinRoom()
    {
        _logger.LogDebug("방 참여 스트리밍 연결 생성");
        return _client.JoinRoom();
    }
}

