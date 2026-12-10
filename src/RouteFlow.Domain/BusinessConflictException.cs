namespace RouteFlow.Domain;

public sealed class BusinessConflictException : InvalidOperationException
{
    public BusinessConflictException(string message, Exception? inner = null) : base(message, inner) { }
}
