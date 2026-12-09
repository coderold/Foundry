using Foundry.Application.Verification;
using MediatR;

namespace Foundry.Application.Tasks;

/// <summary>
/// Submits a completed task. Runs verification checks first; if all pass,
/// records the completion and updates the streak.
/// </summary>
public record CompleteTaskCommand(
    Guid UserId,
    Guid EnrollmentId,
    Guid TaskId,
    string CommitSha,
    string CommitMessage,
    /// <summary>Command output reported by the extension (stdout + stderr).</summary>
    string? CommandOutput,
    /// <summary>Exit code of any command the extension ran.</summary>
    int? CommandExitCode,
    /// <summary>Map of relative file paths to their content, for file-based checks.</summary>
    IReadOnlyDictionary<string, string> FileContents) : IRequest<CompleteTaskResult>;

public record CompleteTaskResult(
    bool Passed,
    string? FailureMessage,
    string? SuggestedCommitMessage,
    string? CommitMessageExplanation);
