namespace Foundry.Domain.Entities;

public sealed class Day
{
    public Guid Id { get; private set; }
    public Guid ModuleId { get; private set; }
    public string Title { get; private set; }
    public string Summary { get; private set; }

    /// <summary>
    /// Markdown content shown to the learner before the task.
    /// Covers the concept being taught and any commands to run.
    /// </summary>
    public string Concept { get; private set; }

    public int Order { get; private set; }

    private readonly List<LearningTask> _tasks = [];
    public IReadOnlyList<LearningTask> Tasks => _tasks.AsReadOnly();

    public Module Module { get; private set; } = null!;

    private Day() { Title = string.Empty; Summary = string.Empty; Concept = string.Empty; }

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

    public bool IsComplete(IEnumerable<Guid> completedTaskIds)
    {
        var completed = completedTaskIds.ToHashSet();
        return _tasks.Count > 0 && _tasks.All(t => completed.Contains(t.Id));
    }
}
