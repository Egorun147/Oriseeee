namespace MiniHttpServer.Framework.Authentication;

public record UserSession(int UserId, string Login, string Role, DateTimeOffset ExpiresAt)
{
    public bool IsInRole(string role) => string.Equals(Role, role, StringComparison.OrdinalIgnoreCase);
}
