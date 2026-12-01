using System.Security.Cryptography;

namespace TestProject;

public class SecurityDemo
{
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int HashIterations = 600_000;
    private const string PasswordEnvironmentVariable = "DB_PASSWORD";

    public static string StrongHash(string data)
    {
        ArgumentNullException.ThrowIfNull(data);

        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            data,
            salt,
            HashIterations,
            HashAlgorithmName.SHA256,
            HashSize);

        return $"{HashIterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    public static byte[] Encrypt(byte[] data, byte[] key)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(key);

        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var ciphertext = new byte[data.Length];
        var tag = new byte[TagSize];

        using var aes = new AesGcm(key, TagSize);
        aes.Encrypt(nonce, data, ciphertext, tag);

        var result = new byte[NonceSize + TagSize + ciphertext.Length];
        nonce.CopyTo(result, 0);
        tag.CopyTo(result, NonceSize);
        ciphertext.CopyTo(result, NonceSize + TagSize);
        return result;
    }

    public static string GenerateToken() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    public static string GetPassword() =>
        Environment.GetEnvironmentVariable(PasswordEnvironmentVariable)
        ?? throw new InvalidOperationException(
            $"Environment variable '{PasswordEnvironmentVariable}' is not configured.");
}
