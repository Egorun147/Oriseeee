using Cerberus.Web.Models;
using Cerberus.Web.Services;
using MiniHttpServer.Framework.Authentication;

namespace Cerberus.Web.UnitTests;

[TestClass]
public class AuthServiceTests
{
    private FakeUserRepository users = null!;
    private AuthService service = null!;

    [TestInitialize]
    public void Setup()
    {
        users = new FakeUserRepository();
        service = new AuthService(users, new Pbkdf2PasswordHasher());
    }

    private static RegistrationForm Form(string login = "new_user", string email = "new@mail.ru", string password = "abc123", string? confirm = null) =>
        new() { Login = login, Email = email, Password = password, ConfirmPassword = confirm ?? password };

    [TestMethod]
    [DataRow("abc")]
    [DataRow("Student_01")]
    [DataRow("a_b_c_d_e_f_g_h_i_j_")]
    public void Login_Valid(string login)
    {
        Assert.IsFalse(AuthService.ValidateRegistration(Form(login: login)).Errors.ContainsKey("Login"));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("ab")]
    [DataRow("a_b_c_d_e_f_g_h_i_j_k")]
    [DataRow("логин")]
    [DataRow("user name")]
    [DataRow("user-name")]
    [DataRow("admin';--")]
    public void Login_Invalid(string login)
    {
        Assert.IsTrue(AuthService.ValidateRegistration(Form(login: login)).Errors.ContainsKey("Login"));
    }

    [TestMethod]
    [DataRow("a@b.ru")]
    [DataRow("first.last@mail.example.com")]
    public void Email_Valid(string email)
    {
        Assert.IsFalse(AuthService.ValidateRegistration(Form(email: email)).Errors.ContainsKey("Email"));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("plain")]
    [DataRow("a@b")]
    [DataRow("a b@c.ru")]
    [DataRow("<x>@c.ru")]
    public void Email_Invalid(string email)
    {
        Assert.IsTrue(AuthService.ValidateRegistration(Form(email: email)).Errors.ContainsKey("Email"));
    }

    [TestMethod]
    [DataRow("abc123")]
    [DataRow("Passw0rd")]
    public void Password_Valid(string password)
    {
        Assert.IsTrue(AuthService.ValidateRegistration(Form(password: password)).Success);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("ab12")]
    [DataRow("abcdefg")]
    [DataRow("1234567")]
    [DataRow("abc 123")]
    [DataRow("пароль123")]
    public void Password_Invalid(string password)
    {
        Assert.IsTrue(AuthService.ValidateRegistration(Form(password: password)).Errors.ContainsKey("Password"));
    }

    [TestMethod]
    public void ConfirmPassword_Mismatch()
    {
        Assert.IsTrue(AuthService.ValidateRegistration(Form(confirm: "other123")).Errors.ContainsKey("ConfirmPassword"));
    }

    [TestMethod]
    public async Task Register_Success_StoresHashNotPassword()
    {
        ServiceResult result = await service.RegisterAsync(Form(email: "New@Mail.ru"));

        Assert.IsTrue(result.Success);
        User user = users.All.Single();
        Assert.AreEqual(result.Id, user.Id);
        Assert.AreEqual("new@mail.ru", user.Email);
        Assert.AreEqual(Roles.User, user.Role);
        Assert.AreNotEqual("abc123", user.PasswordHash);
        Assert.StartsWith("PBKDF2$", user.PasswordHash);
    }

    [TestMethod]
    public async Task Register_DuplicateLoginAndEmail_Fails()
    {
        await service.RegisterAsync(Form());

        ServiceResult result = await service.RegisterAsync(Form());

        Assert.IsFalse(result.Success);
        Assert.IsTrue(result.Errors.ContainsKey("Login"));
        Assert.IsTrue(result.Errors.ContainsKey("Email"));
        Assert.AreEqual(1, users.Count);
    }

    [TestMethod]
    public async Task Register_Invalid_DoesNotTouchRepository()
    {
        ServiceResult result = await service.RegisterAsync(Form(login: "x"));

        Assert.IsFalse(result.Success);
        Assert.AreEqual(0, users.Count);
    }

    [TestMethod]
    public async Task Login_CorrectAndWrongPassword()
    {
        await service.RegisterAsync(Form());

        Assert.IsNotNull(await service.LoginAsync("new_user", "abc123"));
        Assert.IsNull(await service.LoginAsync("new_user", "abc124"));
        Assert.IsNull(await service.LoginAsync("nobody", "abc123"));
        Assert.IsNull(await service.LoginAsync(null, null));
        Assert.IsNull(await service.LoginAsync("new_user", ""));
    }
}
