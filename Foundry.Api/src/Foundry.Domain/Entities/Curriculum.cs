namespace Foundry.Domain.Entities;

public sealed class Curriculum
{
    public Guid Id { get; private set; }
    public string Title { get; private set; }
    public string Description { get; private set; }
    public string Version { get; private set; }
    public bool IsPublished { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private readonly List<Module> _modules = [];
    public IReadOnlyList<Module> Modules => _modules.AsReadOnly();

    // Required by EF Core.
    private Curriculum() { Title = string.Empty; Description = string.Empty; Version = string.Empty; }

    public static Curriculum Create(string title, string description, string version)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentException.ThrowIfNullOrWhiteSpace(version);

        return new Curriculum
        {
            Id = Guid.NewGuid(),
            Title = title,
            Description = description,
            Version = version,
            IsPublished = false,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void Publish() => IsPublished = true;
    public void Unpublish() => IsPublished = false;
}
