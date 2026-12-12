using ServerOris.Services.Authentication;

namespace ServerOris.Tests;

[TestClass]
public sealed class PasswordHasherTests
{
    private const string DemoHash = "PBKDF2$100000$7E9dXtZu7gFgYfEKl9EowQ==$JU97hwRCdIiesY6tKyd6KoUjyt0/OkE7xkccXXpQ22M=";

    [TestMethod]
    public void Verify_RecognizesOnlyMatchingPassword()
    {
        var hasher = new Pbkdf2PasswordHasher();

        Assert.IsTrue(hasher.Verify("test123", DemoHash));
        Assert.IsFalse(hasher.Verify("wrong", DemoHash));
    }

    [TestMethod]
    public void Verify_RejectsInvalidStoredHash()
    {
        var hasher = new Pbkdf2PasswordHasher();

        Assert.IsFalse(hasher.Verify("test123", "PBKDF2$100000$%%%$%%%"));
        Assert.IsFalse(hasher.Verify("test123", "PBKDF2$0$AA==$AA=="));
    }
}
