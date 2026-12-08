namespace Foundry.Domain.Entities;

public sealed class Day
{
    public Guid Id { get; private set; }
    public Guid ModuleId { get; private set; }
    public string Title { get; private set; }
    public string Summary { get; private set; }
    public int Order { get; private set; }

    private readonly List<LearningTask> _tasks = [];
    public IReadOnlyList<LearningTask> Tasks => _tasks.AsReadOnly();

    // Navigation property for EF Core.
    public Module Module { get; private set; } = null!;

    private Day() { Title = string.Empty; Summary = string.Empty; }

    public static Day Create(Guid moduleId, string title, string summary, int order)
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
            Order = order
        };
    }

    /// <summary>
    /// Returns true when every task in this day has a matching completion.
    /// Pure domain logic — no EF dependency.
    /// </summary>
    public bool IsComplete(IEnumerable<Guid> completedTaskIds)
    {
        var completed = completedTaskIds.ToHashSet();
        return _tasks.Count > 0 && _tasks.All(t => completed.Contains(t.Id));
    }
}
