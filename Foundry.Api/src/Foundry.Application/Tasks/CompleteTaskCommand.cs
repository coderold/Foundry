using Foundry.Application.Verification;
using MediatR;

namespace Foundry.Application.Tasks;

/// <summary>
/// Submits a completed step. Runs verification checks first; if all pass,
/// records the completion and updates the streak.
/// </summary>
public record CompleteTaskCommand(
    Guid UserId,
    Guid EnrollmentId,
    Guid StepId,
    string CommitSha,
    string CommitMessage,
    string? CommandOutput,
    int? CommandExitCode,
    IReadOnlyDictionary<string, string> FileContents) : IRequest<CompleteTaskResult>;

public record CompleteTaskResult(
    bool Passed,
    string? FailureMessage,
    string? SuggestedCommitMessage,
    string? CommitMessageExplanation);
