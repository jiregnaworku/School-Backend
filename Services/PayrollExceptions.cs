namespace SchoolBackend.Services;

public sealed class PayrollValidationException(string message) : Exception(message)
{
}

public sealed class PayrollConflictException(string message) : Exception(message)
{
}
