using System.Text.RegularExpressions;

namespace Cerberus.Web.Services;

public static class ValidationPatterns
{
    public const string Login = "^[a-zA-Z0-9_]{3,20}$";
    public const string Email = @"^[^\s@<>""']{1,64}@[A-Za-z0-9.-]{1,180}\.[A-Za-z]{2,24}$";
    public const string Password = @"^(?=.*[A-Za-z])(?=.*\d)[A-Za-z\d]{6,64}$";
    public const string ImageUrl = @"^(/[A-Za-z0-9_\-./]*)?$";

    private static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(200);

    public static bool IsMatch(string? value, string pattern) =>
        value != null && Regex.IsMatch(value, pattern, RegexOptions.CultureInvariant, Timeout);
}
