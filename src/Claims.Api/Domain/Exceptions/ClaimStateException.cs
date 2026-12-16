namespace Claims.Api.Domain.Exceptions;

public class ClaimStateException : Exception
{
    public ClaimStateException(string message)
        : base(message)
    {
    }
}