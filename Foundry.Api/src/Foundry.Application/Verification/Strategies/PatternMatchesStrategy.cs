using Foundry.Domain.Enums;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Foundry.Application.Verification.Strategies;

/// <summary>
/// Passes when the commit message matches the given regex pattern.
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
        var config = JsonSerializer.Deserialize<PatternMatchesConfig>(configJson,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Invalid PatternMatches config.");

        var options = config.CaseInsensitive ? RegexOptions.IgnoreCase : RegexOptions.None;

        string subject;
        string subjectLabel;

        if (string.IsNullOrEmpty(config.Target) || config.Target == "commitMessage")
        {
            subject = context.CommitMessage;
            subjectLabel = "commit message";
        }
        else
        {
            if (!context.FileContents.TryGetValue(config.Target, out var fileContent))
                return Task.FromResult(new VerificationResult(false, $"`{config.Target}` was not found."));

            subject = fileContent;
            subjectLabel = $"`{config.Target}`";
        }

        bool passed = Regex.IsMatch(subject, config.Pattern, options);

        var message = passed
            ? $"The {subjectLabel} matches the expected pattern."
            : $"The {subjectLabel} does not match the expected pattern `{config.Pattern}`. " +
              $"Check the commit message format and try again.";

        return Task.FromResult(new VerificationResult(passed, message));
    }

    private sealed record PatternMatchesConfig(
        string Pattern,
        string? Target = null,
        bool CaseInsensitive = false);
}
