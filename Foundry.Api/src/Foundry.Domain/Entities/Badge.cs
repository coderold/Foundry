using Foundry.Domain.Enums;

namespace Foundry.Domain.Entities;

public sealed class Badge
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public BadgeType Type { get; private set; }
    public DateTime AwardedAt { get; private set; }

    /// <summary>
    /// Optional JSON for extra context, e.g. which module was completed.
    /// Null for badges that need no extra data.
    /// </summary>
    public string? MetadataJson { get; private set; }

    // Navigation property for EF Core.
    public User User { get; private set; } = null!;

    private Badge() { }

    public static Badge Award(Guid userId, BadgeType type, string? metadataJson = null)
    {
        return new Badge
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Type = type,
            AwardedAt = DateTime.UtcNow,
            MetadataJson = metadataJson
        };
    }
}
