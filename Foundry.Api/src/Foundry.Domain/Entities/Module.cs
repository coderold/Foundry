namespace Foundry.Domain.Entities;

public sealed class Module
{
    public Guid Id { get; private set; }
    public Guid CurriculumId { get; private set; }
    public string Title { get; private set; }
    public int Order { get; private set; }
    public bool IsFree { get; private set; }

    private readonly List<Day> _days = [];
    public IReadOnlyList<Day> Days => _days.AsReadOnly();

    public Curriculum Curriculum { get; private set; } = null!;

    private Module() { Title = string.Empty; }

    public static Module Create(Guid curriculumId, string title, int order, bool isFree = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        if (order < 1) throw new ArgumentOutOfRangeException(nameof(order), "Order must be >= 1.");

        return new Module
        {
            Id = Guid.NewGuid(),
            CurriculumId = curriculumId,
            Title = title,
            Order = order,
            IsFree = isFree
        };
    }
}
