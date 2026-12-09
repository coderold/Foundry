using Foundry.Domain.Entities;

namespace Foundry.Application.Verification;

/// <summary>
/// Runs all verification checks for a task in order.
/// Stops on the first failure so the learner gets one clear error at a time.
/// </summary>
public sealed class VerificationEngine(IEnumerable<IVerificationStrategy> strategies)
{
    private readonly IReadOnlyDictionary<Domain.Enums.VerificationCheckType, IVerificationStrategy> _strategies =
        strategies.ToDictionary(s => s.Type);

    public async Task<VerificationEngineResult> RunAsync(
        IReadOnlyList<VerificationCheck> checks,
        VerificationContext context,
        CancellationToken cancellationToken = default)
    {
        foreach (var check in checks.OrderBy(c => c.Order))
        {
            if (!_strategies.TryGetValue(check.Type, out var strategy))
                return VerificationEngineResult.Fail($"No strategy registered for check type '{check.Type}'.");

            var result = await strategy.RunAsync(check.ConfigJson, context, cancellationToken);

            if (!result.Passed)
                return VerificationEngineResult.Fail(result.Message ?? "Check failed.");
        }

        return VerificationEngineResult.Ok();
    }
}

public record VerificationEngineResult(bool Passed, string? FailureMessage)
{
    public static VerificationEngineResult Ok() => new(true, null);
    public static VerificationEngineResult Fail(string message) => new(false, message);
}
