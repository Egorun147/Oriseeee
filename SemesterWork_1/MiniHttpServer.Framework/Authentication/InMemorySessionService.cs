using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace MiniHttpServer.Framework.Authentication;

public class InMemorySessionService : ISessionService
{
    private readonly ConcurrentDictionary<string, UserSession> sessions = new();
    private readonly TimeSpan lifetime;

    public InMemorySessionService() : this(TimeSpan.FromHours(2))
    {
    }

    public InMemorySessionService(TimeSpan lifetime)
    {
        this.lifetime = lifetime;
    }

    public string CreateSession(int userId, string login, string role)
    {
        string sessionId = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        sessions[sessionId] = new UserSession(userId, login, role, DateTimeOffset.UtcNow.Add(lifetime));
        return sessionId;
    }

    public UserSession? GetSession(string? sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId) || !sessions.TryGetValue(sessionId, out UserSession? session))
        {
            return null;
        }

        if (session.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            sessions.TryRemove(sessionId, out _);
            return null;
        }

        return session;
    }

    public void RemoveSession(string? sessionId)
    {
        if (!string.IsNullOrWhiteSpace(sessionId))
        {
            sessions.TryRemove(sessionId, out _);
        }
    }
}
