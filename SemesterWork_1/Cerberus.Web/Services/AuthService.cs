using Cerberus.Web.Models;
using Cerberus.Web.Repositories;
using MiniHttpServer.Framework.Authentication;

namespace Cerberus.Web.Services;

public class RegistrationForm
{
    public string Login { get; set; } = "";
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
    public string ConfirmPassword { get; set; } = "";
}

public class AuthService
{
    private const string DuplicateLoginMessage = "Такой логин уже занят";
    private const string DuplicateEmailMessage = "Этот email уже зарегистрирован";
    private readonly IUserRepository users;
    private readonly IPasswordHasher hasher;

    public AuthService(IUserRepository users, IPasswordHasher hasher)
    {
        this.users = users;
        this.hasher = hasher;
    }

    public static ServiceResult ValidateRegistration(RegistrationForm form)
    {
        var result = new ServiceResult();
        string login = (form.Login ?? "").Trim();
        string email = (form.Email ?? "").Trim();
        string password = form.Password ?? "";

        if (login.Length == 0)
            result.AddError("Login", "Введите логин");
        else if (!ValidationPatterns.IsMatch(login, ValidationPatterns.Login))
            result.AddError("Login", "Логин: 3–20 латинских букв, цифр или _");

        if (email.Length == 0)
            result.AddError("Email", "Введите email");
        else if (email.Length > 100 || !ValidationPatterns.IsMatch(email, ValidationPatterns.Email))
            result.AddError("Email", "Некорректный email");

        if (password.Length == 0)
            result.AddError("Password", "Введите пароль");
        else if (!ValidationPatterns.IsMatch(password, ValidationPatterns.Password))
            result.AddError("Password", "Пароль: от 6 символов, латинские буквы и хотя бы одна цифра");

        if (form.ConfirmPassword != password)
            result.AddError("ConfirmPassword", "Пароли не совпадают");

        return result;
    }

    public async Task<ServiceResult> RegisterAsync(RegistrationForm form)
    {
        ServiceResult result = ValidateRegistration(form);

        if (!result.Success)
        {
            return result;
        }

        string login = form.Login.Trim();
        string email = form.Email.Trim().ToLowerInvariant();

        if (await users.FindByLoginAsync(login) != null)
        {
            result.AddError(nameof(User.Login), DuplicateLoginMessage);
        }

        if (await users.FindByEmailAsync(email) != null)
        {
            result.AddError(nameof(User.Email), DuplicateEmailMessage);
        }

        if (!result.Success)
        {
            return result;
        }

        var user = new User
        {
            Login = login,
            Email = email,
            PasswordHash = hasher.Hash(form.Password),
            Role = Roles.User,
            CreatedAt = DateTime.UtcNow
        };

        try
        {
            result.Id = await users.AddAsync(user);
        }
        catch (DuplicateUserException exception)
        {
            // Уникальность ещё раз проверяет база, если две регистрации пришли одновременно.
            if (exception.Field == nameof(User.Login))
            {
                result.AddError(exception.Field, DuplicateLoginMessage);
            }
            else
            {
                result.AddError(exception.Field, DuplicateEmailMessage);
            }
        }
        return result;
    }

    public async Task<User?> LoginAsync(string? login, string? password)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(password) || login.Length > 100 || password.Length > 200)
        {
            return null;
        }

        User? user = await users.FindByLoginAsync(login.Trim());
        if (user == null || !hasher.Verify(password, user.PasswordHash))
        {
            return null;
        }

        return user;
    }
}
