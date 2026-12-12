using System.Security.Cryptography;
using System.Text;

namespace ServerOris.Services.Authentication;

public class Pbkdf2PasswordHasher
{
    public bool Verify(string password, string storedHash)
    {
        // Формат из семестровой: название, число повторов, соль и хэш.
        string[] parts = storedHash.Split('$');
        if (parts.Length != 4 || parts[0] != "PBKDF2" ||
            !int.TryParse(parts[1], out int iterations) || iterations <= 0)
        {
            return false;
        }

        try
        {
            byte[] salt = Convert.FromBase64String(parts[2]);
            byte[] expected = Convert.FromBase64String(parts[3]);
            if (salt.Length != 16 || expected.Length != 32)
            {
                return false;
            }

            byte[] actual = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(password), salt, iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
