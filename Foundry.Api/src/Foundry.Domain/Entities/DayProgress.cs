namespace Foundry.Domain.Entities;

public sealed class DayProgress
{
    public Guid Id { get; private set; }
    public Guid EnrollmentId { get; private set; }
    public Guid DayId { get; private set; }
    public DateTime StartedAt { get; private set; }

    /// <summary>
    /// Set only when all tasks in the day are complete.
    /// Never set directly by a client — only by the domain via <see cref="MarkComplete"/>.
    /// </summary>
    public DateTime? CompletedAt { get; private set; }

    // Navigation properties for EF Core.
    public Enrollment Enrollment { get; private set; } = null!;
    public Day Day { get; private set; } = null!;

    private DayProgress() { }

    public static DayProgress Create(Guid enrollmentId, Guid dayId)
    {
        return new DayProgress
        {
            Id = Guid.NewGuid(),
            EnrollmentId = enrollmentId,
            DayId = dayId,
            StartedAt = DateTime.UtcNow,
            CompletedAt = null
        };
    }

    /// <summary>
    /// Marks this day as complete. Idempotent — safe to call more than once.
    /// </summary>
    public void MarkComplete()
    {
        CompletedAt ??= DateTime.UtcNow;
    }

    public bool IsComplete => CompletedAt.HasValue;
}
