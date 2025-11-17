using System.Collections.Concurrent;
using ChatServer.Models;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace ChatServer.Managers;

public class SessionManager
{
    private const int MaxSessions = 10;
    private readonly ConcurrentDictionary<string, ChatSession> _sessions = new();
    private readonly ILogger<SessionManager> _logger;

    public SessionManager(ILogger<SessionManager> logger)
    {
        _logger = logger;
    }

    public bool TryCreateSession(string userName, out ChatSession session, out string? error)
    {
        session = null!;
        error = null;

        if (_sessions.Count >= MaxSessions)
        {
            error = "최대 접속 수(10명)를 초과했습니다.";
            _logger.LogWarning("세션 생성 실패: 최대 접속 수 초과 (현재: {CurrentCount})", _sessions.Count);
            return false;
        }

        var clientId = Guid.NewGuid().ToString("N");
        session = new ChatSession(clientId, userName);
        if (!_sessions.TryAdd(clientId, session))
        {
            error = "세션 생성에 실패했습니다.";
            _logger.LogError("세션 생성 실패: ConcurrentDictionary에 추가 실패 (UserName: {UserName})", userName);
            return false;
        }

        _logger.LogInformation("세션 생성됨: {UserName} (ClientId: {ClientId})", userName, clientId);
        return true;
    }

    public bool TryGetSession(string clientId, [NotNullWhen(true)] out ChatSession? session) =>
        _sessions.TryGetValue(clientId, out session);

    public bool RemoveSession(string clientId)
    {
        if (_sessions.TryRemove(clientId, out _))
        {
            _logger.LogInformation("세션 제거됨: {ClientId}", clientId);
            return true;
        }

        _logger.LogWarning("세션 제거 실패: 존재하지 않는 세션 (ClientId: {ClientId})", clientId);
        return false;
    }

    public IEnumerable<ChatSession> ListSessions() => _sessions.Values;
}

