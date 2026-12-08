namespace Foundry.Domain.Exceptions;

public sealed class InvalidVerificationException : DomainException
{
    public InvalidVerificationException(string reason)
        : base($"Verification failed: {reason}") { }
}
