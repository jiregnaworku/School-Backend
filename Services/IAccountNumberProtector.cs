namespace SchoolBackend.Services;

public sealed record ProtectedAccountNumber(byte[] Ciphertext, byte[] Nonce, byte[] Tag);

public interface IAccountNumberProtector
{
    ProtectedAccountNumber Protect(string accountNumber);

    string Unprotect(byte[] ciphertext, byte[] nonce, byte[] tag);
}
