namespace Policy.Api.Domain.Exceptions;

public class PolicyValidationException : Exception
{
    public PolicyValidationException(string message)
        : base(message)
    {
    }
}