namespace Foundry.Domain.Exceptions;

public sealed class TaskAlreadyCompletedException : DomainException
{
    public TaskAlreadyCompletedException(Guid enrollmentId, Guid taskId)
        : base($"Task '{taskId}' has already been completed for enrollment '{enrollmentId}'.") { }
}
