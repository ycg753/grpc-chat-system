using Chat.Grpc;
using ChatClient.Services;
using Grpc.Core;
using Microsoft.Extensions.Logging;
using System.Drawing;
using System.Windows.Forms;

namespace ChatClient;

public class LoginForm : Form
{
    private readonly GrpcChatClient _grpcClient;
    private readonly ILogger<LoginForm> _logger;
    private readonly TextBox _nameTextBox;
    private readonly Button _connectButton;
    private readonly Label _statusLabel;

    public LoginForm(GrpcChatClient grpcClient, ILogger<LoginForm> logger)
    {
        _grpcClient = grpcClient;
        _logger = logger;

        Text = "Chat Login";
        ClientSize = new Size(360, 200);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        _logger.LogInformation("로그인 폼 초기화됨");

        var title = new Label
        {
            Text = "닉네임을 입력하고 접속하세요.",
            Location = new Point(20, 20),
            AutoSize = true
        };

        _nameTextBox = new TextBox
        {
            Location = new Point(20, 50),
            Width = 320
        };

        _connectButton = new Button
        {
            Text = "서버 접속",
            Location = new Point(20, 90),
            Width = 320
        };
        _connectButton.Click += ConnectButton_Click;

        _statusLabel = new Label
        {
            Location = new Point(20, 130),
            AutoSize = true,
            ForeColor = Color.DarkRed
        };

        Controls.AddRange(new Control[] { title, _nameTextBox, _connectButton, _statusLabel });
    }

    private async void ConnectButton_Click(object? sender, EventArgs e)
    {
        var nickname = _nameTextBox.Text.Trim();

        if (string.IsNullOrEmpty(nickname))
        {
            SetStatus("닉네임을 입력하세요.");
            return;
        }

        _connectButton.Enabled = false;
        SetStatus("서버에 접속 중입니다...");

        try
        {
            _logger.LogInformation("사용자 로그인 시도: {UserName}", nickname);
            var response = await _grpcClient.ConnectAsync(new ConnectRequest { UserName = nickname });

            if (!response.Success)
            {
                _logger.LogWarning("로그인 실패: {UserName} - {Message}", nickname, response.Message);
                SetStatus(response.Message);
                return;
            }

            _logger.LogInformation("로그인 성공: {UserName} (ClientId: {ClientId})", nickname, response.ClientId);
            var roomsForm = new RoomListForm(_grpcClient, response.ClientId, nickname);
            roomsForm.FormClosed += (s, args) => Close();
            roomsForm.Show();
            Hide();
        }
        catch (RpcException ex)
        {
            _logger.LogError(ex, "gRPC 연결 오류: {UserName}", nickname);
            SetStatus($"서버 연결 오류: {ex.Status.Detail}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "일반 오류: {UserName}", nickname);
            SetStatus($"오류: {ex.Message}");
        }
        finally
        {
            _connectButton.Enabled = true;
        }
    }

    private void SetStatus(string message)
    {
        if (InvokeRequired)
        {
            Invoke(() => SetStatus(message));
            return;
        }

        _statusLabel.Text = message;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        base.OnFormClosed(e);
        _logger.LogInformation("로그인 폼 종료됨");
        _grpcClient.Dispose();
    }
}



