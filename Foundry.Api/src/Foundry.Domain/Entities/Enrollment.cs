using Foundry.Domain.Exceptions;

namespace Foundry.Domain.Entities;

public sealed class Enrollment
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid CurriculumId { get; private set; }
    public DateTime EnrolledAt { get; private set; }

    // Navigation properties for EF Core.
    public User User { get; private set; } = null!;
    public Curriculum Curriculum { get; private set; } = null!;

    private Enrollment() { }

    /// <summary>
    /// Creates a new enrollment.
    /// The caller is responsible for checking that no active enrollment already
    /// exists for this (userId, curriculumId) pair before calling this method.
    /// </summary>
    public static Enrollment Create(Guid userId, Guid curriculumId, bool alreadyEnrolled)
    {
        if (alreadyEnrolled)
            throw new DuplicateEnrollmentException(userId, curriculumId);

        return new Enrollment
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CurriculumId = curriculumId,
            EnrolledAt = DateTime.UtcNow
        };
    }
}
