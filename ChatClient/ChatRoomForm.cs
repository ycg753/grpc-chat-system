using Chat.Grpc;
using ChatClient.Services;
using Grpc.Core;
using System.Drawing;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ChatClient;

public class ChatRoomForm : Form
{
    private readonly GrpcChatClient _grpcClient;
    private readonly string _clientId;
    private readonly string _userName;
    private readonly string _roomId;
    private readonly string _roomName;
    private AsyncDuplexStreamingCall<JoinRoomRequest, JoinRoomResponse>? _chatCall;
    private readonly CancellationTokenSource _cts = new();
    private readonly TextBox _messagesTextBox;
    private readonly TextBox _messageInput;
    private readonly Button _sendButton;

    public ChatRoomForm(GrpcChatClient grpcClient, string clientId, string userName, string roomId, string roomName)
    {
        _grpcClient = grpcClient;
        _clientId = clientId;
        _userName = userName;
        _roomId = roomId;
        _roomName = roomName;

        Text = $"채팅 - {_roomName}";
        ClientSize = new Size(600, 480);
        StartPosition = FormStartPosition.CenterParent;

        var heading = new Label
        {
            Text = $"{_roomName} 방",
            Location = new Point(20, 15),
            AutoSize = true,
            Font = new Font(FontFamily.GenericSansSerif, 12, FontStyle.Bold)
        };

        _messagesTextBox = new TextBox
        {
            Location = new Point(20, 45),
            Size = new Size(560, 330),
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical
        };

        _messageInput = new TextBox
        {
            Location = new Point(20, 390),
            Size = new Size(440, 30)
        };

        _sendButton = new Button
        {
            Text = "전송",
            Location = new Point(470, 390),
            Size = new Size(110, 30)
        };
        _sendButton.Click += async (s, e) => await SendMessageAsync();

        Controls.AddRange(new Control[] { heading, _messagesTextBox, _messageInput, _sendButton });

        Shown += async (s, e) => await StartStreamingAsync();
    }

    private async Task StartStreamingAsync()
    {
        _chatCall = _grpcClient.JoinRoom();

        await _chatCall.RequestStream.WriteAsync(new JoinRoomRequest
        {
            RoomId = _roomId,
            ClientId = _clientId,
            UserName = _userName,
            Content = string.Empty,
            IsSystem = true
        });

        _ = Task.Run(async () =>
        {
            try
            {
                await foreach (var response in _chatCall!.ResponseStream.ReadAllAsync(_cts.Token))
                {
                    AppendMessage(response);
                }
            }
            catch (RpcException ex) when (ex.StatusCode == StatusCode.Cancelled)
            {
                AppendSystemMessage("서버 연결이 끊겼습니다.");
            }
        });
    }

    private async Task SendMessageAsync()
    {
        var text = _messageInput.Text.Trim();

        if (string.IsNullOrEmpty(text) || _chatCall == null)
        {
            return;
        }

        await _chatCall.RequestStream.WriteAsync(new JoinRoomRequest
        {
            RoomId = _roomId,
            ClientId = _clientId,
            UserName = _userName,
            Content = text,
            IsSystem = false
        });

        _messageInput.Clear();
    }

    private void AppendMessage(JoinRoomResponse response)
    {
        if (InvokeRequired)
        {
            Invoke(() => AppendMessage(response));
            return;
        }

        var timestamp = DateTimeOffset.FromUnixTimeMilliseconds(response.SentTime).ToLocalTime().ToString("HH:mm:ss");
        var label = response.IsSystem ? "[시스템]" : response.UserName;
        var content = response.Content ?? string.Empty;
        var builder = new StringBuilder();
        builder.Append($"[{timestamp}] {label}: {content}");
        _messagesTextBox.AppendText(builder.ToString());
        _messagesTextBox.AppendText(Environment.NewLine);
        _messagesTextBox.SelectionStart = _messagesTextBox.TextLength;
        _messagesTextBox.ScrollToCaret();
    }

    private void AppendSystemMessage(string message)
    {
        if (InvokeRequired)
        {
            Invoke(() => AppendSystemMessage(message));
            return;
        }

        _messagesTextBox.AppendText($"[시스템] {message}{Environment.NewLine}");
        _messagesTextBox.SelectionStart = _messagesTextBox.TextLength;
        _messagesTextBox.ScrollToCaret();
    }

    protected override async void OnFormClosing(FormClosingEventArgs e)
    {
        await CleanupAsync();
        base.OnFormClosing(e);
    }

    private async Task CleanupAsync()
    {
        _cts.Cancel();

        if (_chatCall is null)
        {
            return;
        }

        try
        {
            await _chatCall.RequestStream.CompleteAsync();
        }
        catch
        {
            /* ignore */
        }

        _chatCall.Dispose();
        _chatCall = null;
    }
}

