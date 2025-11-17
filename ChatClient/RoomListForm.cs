using Chat.Grpc;
using ChatClient.Services;
using Grpc.Core;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ChatClient;

public class RoomListForm : Form
{
    private readonly GrpcChatClient _grpcClient;
    private readonly string _clientId;
    private readonly string _userName;
    private readonly ListBox _roomsListBox;
    private readonly TextBox _newRoomTextBox;
    private readonly Button _refreshButton;
    private readonly Button _createRoomButton;
    private readonly Button _joinRoomButton;
    private readonly Button _disconnectButton;
    private readonly Label _statusLabel;
    private readonly Label _userLabel;

    private readonly List<RoomInfo> _rooms = new();
    private readonly List<ChatRoomForm> _chatWindows = new();
    private bool _isDisconnecting;

    public RoomListForm(GrpcChatClient grpcClient, string clientId, string userName)
    {
        _grpcClient = grpcClient;
        _clientId = clientId;
        _userName = userName;

        Text = "채팅방 목록";
        ClientSize = new Size(520, 420);
        StartPosition = FormStartPosition.CenterScreen;

        _userLabel = new Label
        {
            Text = $"접속자: {_userName} ({_clientId})",
            Location = new Point(20, 15),
            AutoSize = true
        };

        _roomsListBox = new ListBox
        {
            Location = new Point(20, 45),
            Size = new Size(480, 220)
        };

        _refreshButton = new Button
        {
            Text = "새로고침",
            Location = new Point(20, 280),
            Size = new Size(120, 30)
        };
        _refreshButton.Click += async (s, e) => await RefreshRoomsAsync();

        _newRoomTextBox = new TextBox
        {
            Location = new Point(160, 280),
            Size = new Size(220, 30),
            PlaceholderText = "새 채팅방 이름"
        };

        _createRoomButton = new Button
        {
            Text = "방 생성",
            Location = new Point(390, 280),
            Size = new Size(110, 30)
        };
        _createRoomButton.Click += async (s, e) => await CreateRoomAsync();

        _joinRoomButton = new Button
        {
            Text = "선택한 방 입장",
            Location = new Point(20, 320),
            Size = new Size(220, 30)
        };
        _joinRoomButton.Click += (s, e) => JoinSelectedRoom();

        _disconnectButton = new Button
        {
            Text = "서버 연결 종료",
            Location = new Point(260, 320),
            Size = new Size(240, 30)
        };
        _disconnectButton.Click += async (s, e) => await DisconnectAsync();

        _statusLabel = new Label
        {
            Location = new Point(20, 360),
            AutoSize = true,
            ForeColor = Color.DarkRed
        };

        Controls.AddRange(new Control[]
        {
            _userLabel,
            _roomsListBox,
            _refreshButton,
            _newRoomTextBox,
            _createRoomButton,
            _joinRoomButton,
            _disconnectButton,
            _statusLabel
        });

        Load += async (s, e) => await RefreshRoomsAsync();
        FormClosing += async (s, e) =>
        {
            if (!_isDisconnecting)
            {
                await DisconnectAsync();
            }
        };
    }

    private async Task RefreshRoomsAsync()
    {
        try
        {
            _refreshButton.Enabled = false;
            _statusLabel.Text = "채팅방 목록을 가져오는 중...";

            var response = await _grpcClient.ListRoomsAsync(new ListRoomsRequest());
            _rooms.Clear();
            _rooms.AddRange(response.Rooms);

            _roomsListBox.BeginUpdate();
            _roomsListBox.Items.Clear();
            foreach (var room in _rooms)
            {
                _roomsListBox.Items.Add($"{room.RoomName} ({room.RoomId})");
            }
            _roomsListBox.EndUpdate();

            _statusLabel.Text = $"총 {_rooms.Count}개 방";
        }
        catch (RpcException ex)
        {
            SetStatus($"방 조회 실패: {ex.Status.Detail}");
        }
        finally
        {
            _refreshButton.Enabled = true;
        }
    }

    private async Task CreateRoomAsync()
    {
        var roomName = _newRoomTextBox.Text.Trim();
        if (string.IsNullOrEmpty(roomName))
        {
            SetStatus("방 이름을 입력하세요.");
            return;
        }

        try
        {
            var response = await _grpcClient.CreateRoomAsync(new CreateRoomRequest
            {
                ClientId = _clientId,
                RoomName = roomName
            });

            if (!response.Success)
            {
                SetStatus(response.Message);
                return;
            }

            _newRoomTextBox.Clear();
            SetStatus(response.Message);
            await RefreshRoomsAsync();
        }
        catch (RpcException ex)
        {
            SetStatus($"방 생성 실패: {ex.Status.Detail}");
        }
    }

    private void JoinSelectedRoom()
    {
        if (_roomsListBox.SelectedIndex < 0 || _roomsListBox.SelectedIndex >= _rooms.Count)
        {
            SetStatus("입장할 방을 선택하세요.");
            return;
        }

        var room = _rooms[_roomsListBox.SelectedIndex];
        var chatForm = new ChatRoomForm(_grpcClient, _clientId, _userName, room.RoomId, room.RoomName);
        chatForm.FormClosed += (s, e) => _chatWindows.Remove(chatForm);
        _chatWindows.Add(chatForm);
        chatForm.Show();
    }

    private async Task DisconnectAsync()
    {
        if (_isDisconnecting)
        {
            return;
        }

        _isDisconnecting = true;
        _statusLabel.Text = "연결을 종료하는 중...";

        foreach (var chat in _chatWindows.ToList())
        {
            chat.Close();
        }

        try
        {
            await _grpcClient.DisconnectAsync(new DisconnectRequest { ClientId = _clientId });
            _statusLabel.Text = "연결 종료되었습니다.";
        }
        catch (RpcException ex)
        {
            SetStatus($"종료 실패: {ex.Status.Detail}");
        }
        finally
        {
            Close();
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
}

