namespace MiniHttpServer.Framework.Authentication;

public interface ISessionService
{
    string CreateSession(int userId, string login, string role);
    UserSession? GetSession(string? sessionId);
    void RemoveSession(string? sessionId);
}
