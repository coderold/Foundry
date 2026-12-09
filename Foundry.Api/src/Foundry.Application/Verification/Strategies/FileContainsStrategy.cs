using Foundry.Domain.Enums;
using System.Text.Json;
using System.Text.RegularExpressions;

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
        var config = JsonSerializer.Deserialize<FileContainsConfig>(configJson,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Invalid FileContains config.");

        if (!context.FileContents.TryGetValue(config.Path, out var content))
            return Task.FromResult(new VerificationResult(false, $"`{config.Path}` was not found."));

        var options = config.CaseInsensitive
            ? RegexOptions.IgnoreCase
            : RegexOptions.None;

        bool passed = Regex.IsMatch(content, config.Pattern, options);

        var message = passed
            ? $"`{config.Path}` contains the expected content."
            : $"`{config.Path}` does not contain the expected pattern. Check your implementation and try again.";

        return Task.FromResult(new VerificationResult(passed, message));
    }

    private sealed record FileContainsConfig(
        string Path,
        string Pattern,
        bool CaseInsensitive = false);
}
