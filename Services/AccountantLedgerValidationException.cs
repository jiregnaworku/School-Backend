namespace SchoolBackend.Services;

public sealed class AccountantLedgerValidationException(string message) : Exception(message)
{
}
