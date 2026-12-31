using Foundry.Domain.Enums;

namespace Foundry.Application.Verification.Strategies;

/// <summary>
/// Passes when the commit message or target file matches the given regex pattern.
/// Useful for enforcing Conventional Commits format.
/// Config: { "pattern": "^feat\\(domain\\):", "target": "commitMessage" }
/// target can be "commitMessage" (default) or a file path.
/// </summary>
public sealed class PatternMatchesStrategy : IVerificationStrategy
{
    public VerificationCheckType Type => VerificationCheckType.PatternMatches;

    public Task<VerificationResult> RunAsync(
        string configJson,
        VerificationContext context,
        CancellationToken cancellationToken = default)
    {
        var config = VerificationStrategyHelpers.TryDeserialize<PatternMatchesConfig>(configJson);
        if (config is null || string.IsNullOrWhiteSpace(config.Pattern))
            return Task.FromResult(new VerificationResult(false, "Invalid PatternMatches verification configuration."));

        bool isCommitMessage = string.IsNullOrEmpty(config.Target) ||
            string.Equals(config.Target, "commitMessage", StringComparison.OrdinalIgnoreCase);

        string subject;
        string subjectLabel;

        if (isCommitMessage)
        {
            subject = context.CommitMessage;
            subjectLabel = "commit message";
        }
        else
        {
            if (!VerificationStrategyHelpers.TryGetFileContent(context.FileContents, config.Target!, out var fileContent))
                return Task.FromResult(new VerificationResult(false, $"`{config.Target}` was not found."));

            subject = fileContent;
            subjectLabel = $"`{config.Target}`";
        }

        var (timedOut, passed) = VerificationStrategyHelpers.TryRegexMatch(
            subject, config.Pattern, config.CaseInsensitive);

        if (timedOut)
            return Task.FromResult(new VerificationResult(false, $"Pattern check for {subjectLabel} timed out."));

        var hint = isCommitMessage
            ? "Check the commit message format and try again."
            : "Check the file contents and try again.";

        var message = passed
            ? $"The {subjectLabel} matches the expected pattern."
            : $"The {subjectLabel} does not match the expected pattern `{config.Pattern}`. {hint}";

        return Task.FromResult(new VerificationResult(passed, message));
    }

    private sealed record PatternMatchesConfig(
        string? Pattern,
        string? Target = null,
        bool CaseInsensitive = false);
}
