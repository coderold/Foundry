namespace Foundry.Domain.Exceptions;

/// <summary>
/// Base class for all domain rule violations.
/// These are expected business errors, not bugs — callers should catch and
/// translate them to appropriate HTTP responses.
/// </summary>
public abstract class DomainException : Exception
{
    protected DomainException(string message) : base(message) { }
}
