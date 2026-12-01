using System.Security.Cryptography;
namespace TheLearningParadise.Services;
public interface IPasswordService { string Hash(string password); bool Verify(string password, string encoded); }
public class PasswordService : IPasswordService
{
    public string Hash(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] key = Rfc2898DeriveBytes.Pbkdf2(password, salt, 120_000, HashAlgorithmName.SHA256, 32);
        return $"{Convert.ToBase64String(salt)}.{Convert.ToBase64String(key)}";
    }
    public bool Verify(string password, string encoded)
    {
        try { var p = encoded.Split('.'); var salt = Convert.FromBase64String(p[0]); var expected = Convert.FromBase64String(p[1]); var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, 120_000, HashAlgorithmName.SHA256, 32); return CryptographicOperations.FixedTimeEquals(actual, expected); }
        catch { return false; }
    }
}
