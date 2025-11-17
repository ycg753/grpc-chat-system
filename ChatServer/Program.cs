using ChatServer.Managers;
using ChatServer.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Server.Kestrel.Core;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls("http://localhost:5000");

// Configure Kestrel to allow HTTP/2 over HTTP (insecure)
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5000, listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http2;
    });
});

builder.Services.AddGrpc();
builder.Services.AddSingleton<SessionManager>();
builder.Services.AddSingleton<RoomManager>();

var app = builder.Build();

app.MapGrpcService<GrpcChatService>();
app.MapGet("/", () => "ChatServer gRPC 서비스가 실행 중입니다.");

app.Run();
