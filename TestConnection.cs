using System.Net.Http;
using Chat.Grpc;
using Grpc.Net.Client;
using Grpc.Core;

class TestConnection
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("Testing gRPC connection...");

        var httpHandler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        };

        var httpClient = new HttpClient(httpHandler);
        // Allow HTTP/2 over HTTP (insecure)
        httpClient.DefaultRequestVersion = new Version(2, 0);
        httpClient.DefaultVersionPolicy = HttpVersionPolicy.RequestVersionOrHigher;

        var channel = GrpcChannel.ForAddress("http://localhost:5000", new GrpcChannelOptions
        {
            HttpClient = httpClient
        });

        var client = new ChatService.ChatServiceClient(channel);

        try
        {
            var response = await client.ConnectAsync(new ConnectRequest { UserName = "TestUser" });
            Console.WriteLine($"Connection successful! Response: {response.Success}, Message: {response.Message}");
        }
        catch (RpcException ex)
        {
            Console.WriteLine($"RPC Error: {ex.Status.StatusCode} - {ex.Status.Detail}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"General Error: {ex.Message}");
        }
        finally
        {
            await channel.ShutdownAsync();
        }
    }
}
