namespace Foundry.Domain.Entities;

public sealed class LearningTask
{
    public Guid Id { get; private set; }
    public Guid DayId { get; private set; }
    public string Title { get; private set; }
    public string Instructions { get; private set; }
    public int Order { get; private set; }

    // Conventional Commits guidance shown to the learner after checks pass.
    public string SuggestedCommitMessage { get; private set; }
    public string CommitMessagePattern { get; private set; }
    public string CommitMessageExplanation { get; private set; }

    private readonly List<VerificationCheck> _verificationChecks = [];
    public IReadOnlyList<VerificationCheck> VerificationChecks => _verificationChecks.AsReadOnly();

    // Navigation property for EF Core.
    public Day Day { get; private set; } = null!;

    private LearningTask()
    {
        Title = string.Empty;
        Instructions = string.Empty;
        SuggestedCommitMessage = string.Empty;
        CommitMessagePattern = string.Empty;
        CommitMessageExplanation = string.Empty;
    }

    public static LearningTask Create(
        Guid dayId,
        string title,
        string instructions,
        int order,
        string suggestedCommitMessage,
        string commitMessagePattern,
        string commitMessageExplanation)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(instructions);
        ArgumentException.ThrowIfNullOrWhiteSpace(suggestedCommitMessage);
        ArgumentException.ThrowIfNullOrWhiteSpace(commitMessagePattern);
        ArgumentException.ThrowIfNullOrWhiteSpace(commitMessageExplanation);
        if (order < 1) throw new ArgumentOutOfRangeException(nameof(order), "Order must be >= 1.");

        return new LearningTask
        {
            Id = Guid.NewGuid(),
            DayId = dayId,
            Title = title,
            Instructions = instructions,
            Order = order,
            SuggestedCommitMessage = suggestedCommitMessage,
            CommitMessagePattern = commitMessagePattern,
            CommitMessageExplanation = commitMessageExplanation
        };
    }
}
