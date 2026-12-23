namespace Foundry.Domain.Entities;

/// <summary>
/// A single atomic action inside a lesson.
/// Each step has narrative content (Body), an optional tip,
/// and a set of verification checks the learner must pass.
/// Not every step requires verification — some are purely instructional.
/// </summary>
public sealed class Step
{
    public Guid Id { get; private set; }
    public Guid DayId { get; private set; }

    /// <summary>Short title shown in the step progress indicator.</summary>
    public string Title { get; private set; }

    /// <summary>
    /// Full narrative markdown shown to the learner.
    /// Covers the concept, any commands to run, and exactly what to do.
    /// </summary>
    public string Body { get; private set; }

    /// <summary>Optional one-liner shown at the bottom of the step card.</summary>
    public string Tip { get; private set; }

    /// <summary>Display order within the lesson.</summary>
    public int Order { get; private set; }

    /// <summary>
    /// Whether this step requires verification before moving on.
    /// Purely instructional steps (e.g. "read this, then click Next") set this to false.
    /// </summary>
    public bool RequiresVerification { get; private set; }

    /// <summary>Suggested git commit message shown after all checks pass.</summary>
    public string SuggestedCommitMessage { get; private set; }

    /// <summary>Regex pattern the commit message must match.</summary>
    public string CommitMessagePattern { get; private set; }

    /// <summary>Explanation of the commit message format shown to the learner.</summary>
    public string CommitMessageExplanation { get; private set; }

    private readonly List<VerificationCheck> _verificationChecks = [];
    public IReadOnlyList<VerificationCheck> VerificationChecks => _verificationChecks.AsReadOnly();

    public Day Day { get; private set; } = null!;

    private Step()
    {
        Title = string.Empty;
        Body = string.Empty;
        Tip = string.Empty;
        SuggestedCommitMessage = string.Empty;
        CommitMessagePattern = string.Empty;
        CommitMessageExplanation = string.Empty;
    }

    public static Step Create(
        Guid dayId,
        string title,
        string body,
        int order,
        bool requiresVerification = true,
        string tip = "",
        string suggestedCommitMessage = "",
        string commitMessagePattern = "",
        string commitMessageExplanation = "")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(body);
        if (order < 1) throw new ArgumentOutOfRangeException(nameof(order), "Order must be >= 1.");

        return new Step
        {
            Id = Guid.NewGuid(),
            DayId = dayId,
            Title = title,
            Body = body,
            Tip = tip,
            Order = order,
            RequiresVerification = requiresVerification,
            SuggestedCommitMessage = suggestedCommitMessage,
            CommitMessagePattern = commitMessagePattern,
            CommitMessageExplanation = commitMessageExplanation
        };
    }
}
