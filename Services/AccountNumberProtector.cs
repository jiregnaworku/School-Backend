using System.Security.Cryptography;
using System.Text;

namespace SchoolBackend.Services;

public sealed class AccountNumberProtector : IAccountNumberProtector
{
    private const int KeyLengthBytes = 32;
    private const int NonceLengthBytes = 12;
    private const int TagLengthBytes = 16;

    private readonly IConfiguration _configuration;

    public AccountNumberProtector(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public ProtectedAccountNumber Protect(string accountNumber)
    {
        var key = GetKey();
        byte[]? plaintext = null;
        try
        {
            plaintext = Encoding.UTF8.GetBytes(accountNumber);
            var nonce = RandomNumberGenerator.GetBytes(NonceLengthBytes);
            var ciphertext = new byte[plaintext.Length];
            var tag = new byte[TagLengthBytes];
            using var aes = new AesGcm(key, TagLengthBytes);
            aes.Encrypt(nonce, plaintext, ciphertext, tag);
            return new ProtectedAccountNumber(ciphertext, nonce, tag);
        }
        finally
        {
            if (plaintext is not null)
                CryptographicOperations.ZeroMemory(plaintext);
            CryptographicOperations.ZeroMemory(key);
        }
    }

    public string Unprotect(byte[] ciphertext, byte[] nonce, byte[] tag)
    {
        if (nonce.Length != NonceLengthBytes || tag.Length != TagLengthBytes)
            throw new CryptographicException("The stored bank account encryption data is invalid.");

        var key = GetKey();
        byte[]? plaintext = null;
        try
        {
            plaintext = new byte[ciphertext.Length];
            using var aes = new AesGcm(key, TagLengthBytes);
            aes.Decrypt(nonce, ciphertext, tag, plaintext);
            return Encoding.UTF8.GetString(plaintext);
        }
        finally
        {
            if (plaintext is not null)
                CryptographicOperations.ZeroMemory(plaintext);
            CryptographicOperations.ZeroMemory(key);
        }
    }

    private byte[] GetKey()
    {
        var encodedKey = _configuration["PAYROLL_ENCRYPTION_KEY"];
        if (string.IsNullOrWhiteSpace(encodedKey))
        {
            throw new InvalidOperationException(
                "The PAYROLL_ENCRYPTION_KEY environment setting is required for bank account protection.");
        }

        byte[] key;
        try
        {
            key = Convert.FromBase64String(encodedKey);
        }
        catch (FormatException exception)
        {
            throw new InvalidOperationException(
                "PAYROLL_ENCRYPTION_KEY must be a base64-encoded 256-bit key.",
                exception);
        }

        if (key.Length != KeyLengthBytes)
        {
            CryptographicOperations.ZeroMemory(key);
            throw new InvalidOperationException(
                "PAYROLL_ENCRYPTION_KEY must be a base64-encoded 256-bit key.");
        }

        return key;
    }
}
