using Foundry.Domain.Entities;

namespace Foundry.Domain.Tests;

public class StreakRecordTests
{
    // ── First activity ────────────────────────────────────────────────────────

    [Fact]
    public void RecordActivity_FirstEver_SetsStreakToOne()
    {
        var streak = StreakRecord.Create(Guid.NewGuid());
        streak.RecordActivity(new DateOnly(2025, 1, 1));

        Assert.Equal(1, streak.CurrentStreak);
        Assert.Equal(1, streak.LongestStreak);
        Assert.Equal(new DateOnly(2025, 1, 1), streak.LastActivityDateLocal);
    }

    // ── Same day idempotency ──────────────────────────────────────────────────

    [Fact]
    public void RecordActivity_SameDay_IsIdempotent()
    {
        var streak = StreakRecord.Create(Guid.NewGuid());
        streak.RecordActivity(new DateOnly(2025, 1, 1));
        streak.RecordActivity(new DateOnly(2025, 1, 1));

        Assert.Equal(1, streak.CurrentStreak);
    }

    // ── Consecutive days ─────────────────────────────────────────────────────

    [Fact]
    public void RecordActivity_ConsecutiveDays_IncrementsStreak()
    {
        var streak = StreakRecord.Create(Guid.NewGuid());
        streak.RecordActivity(new DateOnly(2025, 1, 1));
        streak.RecordActivity(new DateOnly(2025, 1, 2));
        streak.RecordActivity(new DateOnly(2025, 1, 3));

        Assert.Equal(3, streak.CurrentStreak);
        Assert.Equal(3, streak.LongestStreak);
    }

    // ── Missed day with lives remaining ──────────────────────────────────────

    [Fact]
    public void RecordActivity_MissedOneDayWithLives_SpendsLifePreservesStreak()
    {
        var streak = StreakRecord.Create(Guid.NewGuid());
        streak.RecordActivity(new DateOnly(2025, 1, 1)); // streak = 1, lives = 3
        streak.RecordActivity(new DateOnly(2025, 1, 3)); // skipped Jan 2 — spend a life

        Assert.Equal(1, streak.CurrentStreak);           // streak preserved
        Assert.Equal(2, streak.LivesRemaining);          // one life spent
    }

    [Fact]
    public void RecordActivity_MissedDays_ExhaustsLivesAndResets()
    {
        var streak = StreakRecord.Create(Guid.NewGuid());
        streak.RecordActivity(new DateOnly(2025, 1, 1));  // streak = 1, lives = 3
        streak.RecordActivity(new DateOnly(2025, 1, 3));  // lives = 2
        streak.RecordActivity(new DateOnly(2025, 1, 5));  // lives = 1
        streak.RecordActivity(new DateOnly(2025, 1, 7));  // lives = 0
        streak.RecordActivity(new DateOnly(2025, 1, 9));  // no lives left — reset

        Assert.Equal(1, streak.CurrentStreak);
        Assert.Equal(StreakRecord.MaxLives, streak.LivesRemaining);
    }

    // ── Longest streak tracking ───────────────────────────────────────────────

    [Fact]
    public void RecordActivity_LongestStreakTracked_AfterReset()
    {
        var streak = StreakRecord.Create(Guid.NewGuid());
        // Build a streak of 5.
        for (int i = 0; i < 5; i++)
            streak.RecordActivity(new DateOnly(2025, 1, 1).AddDays(i));

        // Reset by exhausting all lives.
        streak.RecordActivity(new DateOnly(2025, 1, 10));  // lives = 2
        streak.RecordActivity(new DateOnly(2025, 1, 15));  // lives = 1
        streak.RecordActivity(new DateOnly(2025, 1, 20));  // lives = 0
        streak.RecordActivity(new DateOnly(2025, 1, 25));  // reset

        Assert.Equal(1, streak.CurrentStreak);
        Assert.Equal(5, streak.LongestStreak);  // longest preserved
    }

    // ── Nightly job: ApplyMissedDay ───────────────────────────────────────────

    [Fact]
    public void ApplyMissedDay_WhenGapGreaterThanOne_SpendsLife()
    {
        var streak = StreakRecord.Create(Guid.NewGuid());
        streak.RecordActivity(new DateOnly(2025, 1, 1));  // last active Jan 1

        // Job runs on Jan 3 — Jan 2 was missed.
        streak.ApplyMissedDay(new DateOnly(2025, 1, 3));

        Assert.Equal(2, streak.LivesRemaining);
        Assert.Equal(1, streak.CurrentStreak);  // still alive
    }

    [Fact]
    public void ApplyMissedDay_NoLivesLeft_ResetsStreak()
    {
        var streak = StreakRecord.Create(Guid.NewGuid());
        streak.RecordActivity(new DateOnly(2025, 1, 1));

        // Drain all lives via the nightly job.
        streak.ApplyMissedDay(new DateOnly(2025, 1, 3));  // lives = 2
        streak.ApplyMissedDay(new DateOnly(2025, 1, 5));  // lives = 1
        streak.ApplyMissedDay(new DateOnly(2025, 1, 7));  // lives = 0
        streak.ApplyMissedDay(new DateOnly(2025, 1, 9));  // reset

        Assert.Equal(0, streak.CurrentStreak);
        Assert.Equal(StreakRecord.MaxLives, streak.LivesRemaining);
    }

    [Fact]
    public void ApplyMissedDay_WhenActiveYesterday_DoesNothing()
    {
        var streak = StreakRecord.Create(Guid.NewGuid());
        streak.RecordActivity(new DateOnly(2025, 1, 1));

        // Job runs Jan 2 — user was active Jan 1 (gap = 1, not missed).
        streak.ApplyMissedDay(new DateOnly(2025, 1, 2));

        Assert.Equal(3, streak.LivesRemaining);
        Assert.Equal(1, streak.CurrentStreak);
    }

    [Fact]
    public void ApplyMissedDay_NeverActive_DoesNothing()
    {
        var streak = StreakRecord.Create(Guid.NewGuid());
        streak.ApplyMissedDay(new DateOnly(2025, 1, 5));

        Assert.Equal(0, streak.CurrentStreak);
        Assert.Equal(StreakRecord.MaxLives, streak.LivesRemaining);
    }

    [Fact]
    public void ApplyMissedDay_CalledTwiceSameDay_IsIdempotent()
    {
        var streak = StreakRecord.Create(Guid.NewGuid());
        streak.RecordActivity(new DateOnly(2025, 1, 1));

        streak.ApplyMissedDay(new DateOnly(2025, 1, 3));
        streak.ApplyMissedDay(new DateOnly(2025, 1, 3));

        Assert.Equal(2, streak.LivesRemaining);
        Assert.Equal(1, streak.CurrentStreak);
    }

    [Fact]
    public void RecordActivity_AfterApplyMissedDaySameDay_DoesNotDoublePenalize()
    {
        var streak = StreakRecord.Create(Guid.NewGuid());
        streak.RecordActivity(new DateOnly(2025, 1, 1)); // lives = 3

        streak.ApplyMissedDay(new DateOnly(2025, 1, 3)); // lives = 2
        streak.RecordActivity(new DateOnly(2025, 1, 3)); // should NOT drop to 1

        Assert.Equal(2, streak.LivesRemaining);
        Assert.Equal(1, streak.CurrentStreak);
    }

    [Fact]
    public void RecordActivity_AfterReset_StartsNewStreakWithoutLosingLife()
    {
        var streak = StreakRecord.Create(Guid.NewGuid());
        streak.RecordActivity(new DateOnly(2025, 1, 1));
        streak.ApplyMissedDay(new DateOnly(2025, 1, 3)); // lives = 2
        streak.ApplyMissedDay(new DateOnly(2025, 1, 5)); // lives = 1
        streak.ApplyMissedDay(new DateOnly(2025, 1, 7)); // lives = 0
        streak.ApplyMissedDay(new DateOnly(2025, 1, 9)); // reset: streak = 0, lives = 3

        streak.RecordActivity(new DateOnly(2025, 1, 10));

        Assert.Equal(1, streak.CurrentStreak);
        Assert.Equal(StreakRecord.MaxLives, streak.LivesRemaining);
    }

    [Fact]
    public void RecordActivity_BackwardsDate_IsIgnored()
    {
        var streak = StreakRecord.Create(Guid.NewGuid());
        streak.RecordActivity(new DateOnly(2025, 1, 5));
        streak.RecordActivity(new DateOnly(2025, 1, 6)); // streak = 2
        streak.RecordActivity(new DateOnly(2025, 1, 4)); // backwards

        Assert.Equal(2, streak.CurrentStreak);
        Assert.Equal(new DateOnly(2025, 1, 6), streak.LastActivityDateLocal);
    }
}
