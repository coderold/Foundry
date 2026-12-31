using Foundry.Domain.Enums;

namespace Foundry.Application.Verification.Strategies;

/// <summary>
/// Passes when a file exists and its content matches the given regex pattern.
/// Config: { "path": "src/...", "pattern": "public Guid Id", "caseInsensitive": false }
/// </summary>
public sealed class FileContainsStrategy : IVerificationStrategy
{
    public VerificationCheckType Type => VerificationCheckType.FileContains;

    public Task<VerificationResult> RunAsync(
        string configJson,
        VerificationContext context,
        CancellationToken cancellationToken = default)
    {
        var config = VerificationStrategyHelpers.TryDeserialize<FileContainsConfig>(configJson);
        if (config is null || string.IsNullOrWhiteSpace(config.Path) || string.IsNullOrWhiteSpace(config.Pattern))
            return Task.FromResult(new VerificationResult(false, "Invalid FileContains verification configuration."));

        if (!VerificationStrategyHelpers.TryGetFileContent(context.FileContents, config.Path, out var content))
            return Task.FromResult(new VerificationResult(false, $"`{config.Path}` was not found."));

        var (timedOut, passed) = VerificationStrategyHelpers.TryRegexMatch(
            content, config.Pattern, config.CaseInsensitive);

        if (timedOut)
            return Task.FromResult(new VerificationResult(false, $"`{config.Path}` pattern check timed out."));

        var message = passed
            ? $"`{config.Path}` contains the expected content."
            : $"`{config.Path}` does not contain the expected pattern. Check your implementation and try again.";

        return Task.FromResult(new VerificationResult(passed, message));
    }

    private sealed record FileContainsConfig(
        string? Path,
        string? Pattern,
        bool CaseInsensitive = false);
}
