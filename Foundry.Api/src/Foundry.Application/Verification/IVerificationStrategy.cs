using Foundry.Domain.Enums;

namespace Foundry.Application.Verification;

/// <summary>
/// One implementation per <see cref="VerificationCheckType"/>.
/// Each strategy receives the check's config JSON and the context
/// describing the learner's local workspace state sent by the extension.
/// Returns a result indicating pass/fail and an optional message shown to the learner.
/// </summary>
public interface IVerificationStrategy
{
    VerificationCheckType Type { get; }

    Task<VerificationResult> RunAsync(
        string configJson,
        VerificationContext context,
        CancellationToken cancellationToken = default);
}

public record VerificationResult(bool Passed, string? Message = null);

/// <summary>
/// Workspace state reported by the VS Code extension for a single task submission.
/// All paths are relative to the workspace root unless otherwise noted.
/// </summary>
public record VerificationContext(
    /// <summary>Output of running the verification command (stdout + stderr), if applicable.</summary>
    string? CommandOutput,
    /// <summary>Exit code of the command, if applicable.</summary>
    int? CommandExitCode,
    /// <summary>Map of relative file paths to their full text content, for file-based checks.</summary>
    IReadOnlyDictionary<string, string> FileContents,
    /// <summary>The commit SHA the learner submitted.</summary>
    string CommitSha,
    /// <summary>The commit message the learner wrote.</summary>
    string CommitMessage);
