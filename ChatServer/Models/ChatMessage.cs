namespace ChatServer.Models;

public class ChatMessage
{
    public ChatMessage(string roomId, string senderId, string senderName, string content, bool isSystem)
    {
        MessageId = Guid.NewGuid().ToString("N");
        RoomId = roomId;
        SenderId = senderId;
        SenderName = senderName;
        Content = content;
        SentTime = DateTime.UtcNow;
        IsSystem = isSystem;
    }

    public string MessageId { get; }
    public string RoomId { get; }
    public string SenderId { get; }
    public string SenderName { get; }
    public string Content { get; }
    public DateTime SentTime { get; }
    public bool IsSystem { get; }
}





