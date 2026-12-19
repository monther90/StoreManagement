namespace StoreManagement.Common.Exceptions;

/// <summary>
/// Represents a domain conflict such as duplicate unique keys or deleting an in-use master record (HTTP 409).
/// </summary>
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message)
    {
    }
}
