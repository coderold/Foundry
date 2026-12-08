namespace Foundry.Domain.Entities;

public sealed class StreakRecord
{
    public const int MaxLives = 3;

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public int CurrentStreak { get; private set; }
    public int LongestStreak { get; private set; }

    /// <summary>
    /// Lives remaining before the streak resets on a missed day.
    /// Starts at <see cref="MaxLives"/>. Decrements on each missed day.
    /// Restores to <see cref="MaxLives"/> when the streak resets.
    /// </summary>
    public int LivesRemaining { get; private set; }

    /// <summary>
    /// The learner's local calendar date of their last activity.
    /// Stored as <see cref="DateOnly"/> to avoid any time-of-day ambiguity.
    /// Null until the first task is completed.
    /// </summary>
    public DateOnly? LastActivityDateLocal { get; private set; }

    // Navigation property for EF Core.
    public User User { get; private set; } = null!;

    private StreakRecord() { }

    public static StreakRecord Create(Guid userId)
    {
        return new StreakRecord
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CurrentStreak = 0,
            LongestStreak = 0,
            LivesRemaining = MaxLives,
            LastActivityDateLocal = null
        };
    }

    /// <summary>
    /// Updates the streak based on activity on <paramref name="activityDateLocal"/>.
    /// Call this once per day per user — idempotent if called again on the same day.
    /// </summary>
    public void RecordActivity(DateOnly activityDateLocal)
    {
        // Same day — already counted today, nothing to do.
        if (LastActivityDateLocal == activityDateLocal)
            return;

        if (LastActivityDateLocal is null)
        {
            // First ever activity.
            CurrentStreak = 1;
        }
        else
        {
            int daysSinceLast = activityDateLocal.DayNumber - LastActivityDateLocal.Value.DayNumber;

            if (daysSinceLast == 1)
            {
                // Consecutive day — extend the streak.
                CurrentStreak++;
            }
            else if (daysSinceLast > 1 && LivesRemaining > 0)
            {
                // Missed one or more days but still have lives — spend one life.
                LivesRemaining--;
                // Streak count is preserved; only the date advances.
            }
            else
            {
                // No lives left or gap too large — reset.
                CurrentStreak = 1;
                LivesRemaining = MaxLives;
            }
        }

        if (CurrentStreak > LongestStreak)
            LongestStreak = CurrentStreak;

        LastActivityDateLocal = activityDateLocal;
    }

    /// <summary>
    /// Called by the nightly Hangfire job for users who had no activity yesterday.
    /// <paramref name="todayLocal"/> is today's date in the user's timezone.
    /// </summary>
    public void ApplyMissedDay(DateOnly todayLocal)
    {
        // No activity ever, or already processed today — nothing to do.
        if (LastActivityDateLocal is null || CurrentStreak == 0)
            return;

        int daysSinceLast = todayLocal.DayNumber - LastActivityDateLocal.Value.DayNumber;

        // Only act when yesterday was missed (gap of exactly 1 means they were active yesterday).
        if (daysSinceLast <= 1)
            return;

        if (LivesRemaining > 0)
        {
            LivesRemaining--;
        }
        else
        {
            CurrentStreak = 0;
            LivesRemaining = MaxLives;
        }
    }
}
