using System.Collections.Concurrent;
using ServerOris.Framework.Authentication;

namespace ServerOris.Services.Authentication;

public class UserSessionService : IUserSessionService
{
    public const int DefaultLifetimeMinutes = 30;

    // Сервис один на весь сервер. Потокобезопасный словарь хранит сеансы разных клиентов.
    private readonly ConcurrentDictionary<string, SessionInfo> sessions = new();
    private readonly TimeSpan sessionLifetime;

    public UserSessionService() : this(TimeSpan.FromMinutes(DefaultLifetimeMinutes))
    {
    }

    public UserSessionService(TimeSpan sessionLifetime)
    {
        this.sessionLifetime = sessionLifetime;
    }

    public string CreateSession(int userId)
    {
        string sessionId = Guid.NewGuid().ToString("N");
        var session = new SessionInfo(userId, DateTimeOffset.UtcNow.Add(sessionLifetime));

        if (!sessions.TryAdd(sessionId, session))
        {
            throw new InvalidOperationException("Не удалось создать сеанс");
        }

        return sessionId;
    }

    public int? GetUserId(string? sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return null;
        }

        if (!sessions.TryGetValue(sessionId, out SessionInfo? session))
        {
            return null;
        }

        if (session.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            sessions.TryRemove(sessionId, out _);
            return null;
        }

        return session.UserId;
    }

    public void RemoveSession(string? sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return;
        }

        sessions.TryRemove(sessionId, out _);
    }

    private record SessionInfo(int UserId, DateTimeOffset ExpiresAt);
}
