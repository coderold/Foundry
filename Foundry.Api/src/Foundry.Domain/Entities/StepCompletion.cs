namespace Foundry.Domain.Entities;

public sealed class StepCompletion
{
    public Guid Id { get; private set; }
    public Guid EnrollmentId { get; private set; }
    public Guid StepId { get; private set; }
    public string CommitSha { get; private set; }
    public string CommitMessage { get; private set; }
    public DateTimeOffset CompletedAtUtc { get; private set; }
    public string TimeZoneId { get; private set; }

    public Enrollment Enrollment { get; private set; } = null!;
    public Step Step { get; private set; } = null!;

    private StepCompletion()
    {
        CommitSha = string.Empty;
        CommitMessage = string.Empty;
        TimeZoneId = string.Empty;
    }

    public static StepCompletion Create(
        Guid enrollmentId,
        Guid stepId,
        string commitSha,
        string commitMessage,
        string timeZoneId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(commitSha);
        ArgumentException.ThrowIfNullOrWhiteSpace(timeZoneId);

        return new StepCompletion
        {
            Id = Guid.NewGuid(),
            EnrollmentId = enrollmentId,
            StepId = stepId,
            CommitSha = commitSha,
            CommitMessage = commitMessage,
            CompletedAtUtc = DateTimeOffset.UtcNow,
            TimeZoneId = timeZoneId
        };
    }
}
