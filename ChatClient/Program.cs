using ChatClient.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;

namespace ChatClient;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Windows Forms 초기화 후 Serilog 설정
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
            .WriteTo.File("logs/chat-client-.log",
                rollingInterval: RollingInterval.Day,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
            .CreateLogger();

        try
        {
            Log.Information("Chat Client 시작");

            var host = CreateHostBuilder().Build();
            var grpcClient = host.Services.GetRequiredService<GrpcChatClient>();
            var loginForm = new LoginForm(grpcClient, host.Services.GetRequiredService<ILogger<LoginForm>>());

            Application.Run(loginForm);

            Log.Information("Chat Client 종료");
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Chat Client 시작 중 치명적 오류 발생");
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }

    static IHostBuilder CreateHostBuilder()
    {
        return Host.CreateDefaultBuilder()
            .UseSerilog()
            .ConfigureServices((context, services) =>
            {
                var grpcConfig = context.Configuration.GetSection("Grpc");
                var serverAddress = grpcConfig["ServerAddress"] ?? "http://localhost:5000";

                // LoginForm은 메인에서 직접 생성하므로 DI에 등록하지 않음
                // RoomListForm과 ChatRoomForm은 코드에서 직접 생성
                services.AddTransient<GrpcChatClient>(sp =>
                {
                    var logger = sp.GetRequiredService<ILogger<GrpcChatClient>>();
                    return new GrpcChatClient(serverAddress, logger);
                });
            });
    }
}