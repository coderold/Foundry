using Foundry.Domain.Enums;

namespace Foundry.Domain.Entities;

public sealed class VerificationCheck
{
    public Guid Id { get; private set; }
    public Guid LearningTaskId { get; private set; }
    public VerificationCheckType Type { get; private set; }

    /// <summary>
    /// JSON object whose shape depends on <see cref="Type"/>.
    /// Validated against the check type's schema at seed time.
    /// Examples:
    ///   CommandSucceeds:  { "command": "dotnet build", "workingDirectory": "${workspaceRoot}" }
    ///   FileContains:     { "path": "src/...", "pattern": "public Guid Id" }
    ///   FileExists:       { "path": "src/..." }
    ///   PatternMatches:   { "path": "src/...", "pattern": "...", "caseInsensitive": true }
    /// </summary>
    public string ConfigJson { get; private set; }

    public int Order { get; private set; }

    // Navigation property for EF Core.
    public LearningTask LearningTask { get; private set; } = null!;

    private VerificationCheck() { ConfigJson = string.Empty; }

    public static VerificationCheck Create(
        Guid learningTaskId,
        VerificationCheckType type,
        string configJson,
        int order)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(configJson);
        if (order < 1) throw new ArgumentOutOfRangeException(nameof(order), "Order must be >= 1.");

        return new VerificationCheck
        {
            Id = Guid.NewGuid(),
            LearningTaskId = learningTaskId,
            Type = type,
            ConfigJson = configJson,
            Order = order
        };
    }
}
