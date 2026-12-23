namespace Foundry.Domain.Entities;

/// <summary>
/// Represents a lesson concept that the learner has unlocked into their personal library.
/// Created when a learner completes all steps and passes the quiz for a lesson.
/// </summary>
public sealed class LibraryEntry
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid DayId { get; private set; }
    public DateTimeOffset UnlockedAtUtc { get; private set; }

    public User User { get; private set; } = null!;
    public Day Day { get; private set; } = null!;

    private LibraryEntry() { }

    public static LibraryEntry Create(Guid userId, Guid dayId)
    {
        return new LibraryEntry
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            DayId = dayId,
            UnlockedAtUtc = DateTimeOffset.UtcNow
        };
    }
}
