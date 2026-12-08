using Foundry.Domain.Exceptions;

namespace Foundry.Domain.Entities;

public sealed class TaskCompletion
{
    public Guid Id { get; private set; }
    public Guid EnrollmentId { get; private set; }
    public Guid LearningTaskId { get; private set; }

    /// <summary>The git commit SHA that was submitted as proof of completion.</summary>
    public string CommitSha { get; private set; }

    /// <summary>The commit message the learner wrote.</summary>
    public string CommitMessage { get; private set; }

    public DateTimeOffset CompletedAtUtc { get; private set; }

    /// <summary>
    /// IANA timezone identifier at the time of completion.
    /// Stored so streak logic can derive the learner's local calendar date
    /// from <see cref="CompletedAtUtc"/> without an additional DB lookup.
    /// </summary>
    public string TimeZoneId { get; private set; }

    // Navigation properties for EF Core.
    public Enrollment Enrollment { get; private set; } = null!;
    public LearningTask LearningTask { get; private set; } = null!;

    private TaskCompletion()
    {
        CommitSha = string.Empty;
        CommitMessage = string.Empty;
        TimeZoneId = string.Empty;
    }

    public static TaskCompletion Create(
        Guid enrollmentId,
        Guid learningTaskId,
        string commitSha,
        string commitMessage,
        string timeZoneId,
        bool alreadyCompleted)
    {
        if (alreadyCompleted)
            throw new TaskAlreadyCompletedException(enrollmentId, learningTaskId);

        ArgumentException.ThrowIfNullOrWhiteSpace(commitSha);
        ArgumentException.ThrowIfNullOrWhiteSpace(commitMessage);
        ArgumentException.ThrowIfNullOrWhiteSpace(timeZoneId);

        return new TaskCompletion
        {
            Id = Guid.NewGuid(),
            EnrollmentId = enrollmentId,
            LearningTaskId = learningTaskId,
            CommitSha = commitSha,
            CommitMessage = commitMessage,
            CompletedAtUtc = DateTimeOffset.UtcNow,
            TimeZoneId = timeZoneId
        };
    }
}
