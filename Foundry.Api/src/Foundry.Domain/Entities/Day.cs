namespace Foundry.Domain.Entities;

public sealed class Day
{
    public Guid Id { get; private set; }
    public Guid ModuleId { get; private set; }
    public string Title { get; private set; }

    /// <summary>One-liner shown in the module overview list.</summary>
    public string Summary { get; private set; }

    /// <summary>
    /// Markdown introduction shown at the top of the lesson before the first step.
    /// Sets context for what the learner is about to do and why it matters.
    /// </summary>
    public string Concept { get; private set; }

    public int Order { get; private set; }

    private readonly List<Step> _steps = [];
    public IReadOnlyList<Step> Steps => _steps.AsReadOnly();

    private readonly List<QuizQuestion> _quizQuestions = [];
    public IReadOnlyList<QuizQuestion> QuizQuestions => _quizQuestions.AsReadOnly();

    public Module Module { get; private set; } = null!;

    private Day()
    {
        Title = string.Empty;
        Summary = string.Empty;
        Concept = string.Empty;
    }

    public static Day Create(Guid moduleId, string title, string summary, string concept, int order)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(summary);
        if (order < 1) throw new ArgumentOutOfRangeException(nameof(order), "Order must be >= 1.");

        return new Day
        {
            Id = Guid.NewGuid(),
            ModuleId = moduleId,
            Title = title,
            Summary = summary,
            Concept = concept,
            Order = order
        };
    }

    public bool IsComplete(IEnumerable<Guid> completedStepIds)
    {
        var completed = completedStepIds.ToHashSet();
        var verifiableSteps = _steps.Where(s => s.RequiresVerification).ToList();
        return verifiableSteps.Count > 0 && verifiableSteps.All(s => completed.Contains(s.Id));
    }
}
