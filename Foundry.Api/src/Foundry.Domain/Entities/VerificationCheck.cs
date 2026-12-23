using Foundry.Domain.Enums;

namespace Foundry.Domain.Entities;

public sealed class VerificationCheck
{
    public Guid Id { get; private set; }
    public Guid StepId { get; private set; }
    public VerificationCheckType Type { get; private set; }
    public string ConfigJson { get; private set; }
    public int Order { get; private set; }

    public Step Step { get; private set; } = null!;

    private VerificationCheck() { ConfigJson = string.Empty; }

    public static VerificationCheck Create(
        Guid stepId,
        VerificationCheckType type,
        string configJson,
        int order)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(configJson);
        if (order < 1) throw new ArgumentOutOfRangeException(nameof(order), "Order must be >= 1.");

        return new VerificationCheck
        {
            Id = Guid.NewGuid(),
            StepId = stepId,
            Type = type,
            ConfigJson = configJson,
            Order = order
        };
    }
}
