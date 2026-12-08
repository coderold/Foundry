namespace Foundry.Domain.Exceptions;

public sealed class DuplicateEnrollmentException : DomainException
{
    public DuplicateEnrollmentException(Guid userId, Guid curriculumId)
        : base($"User '{userId}' is already enrolled in curriculum '{curriculumId}'.") { }
}
