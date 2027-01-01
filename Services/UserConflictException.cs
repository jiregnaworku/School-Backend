namespace SchoolBackend.Services;

public sealed class UserConflictException : Exception
{
    public UserConflictException(string message) : base(message)
    {
    }
}
