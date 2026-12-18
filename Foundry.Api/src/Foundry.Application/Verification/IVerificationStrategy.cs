using Foundry.Domain.Enums;

namespace Foundry.Application.Verification;

public interface IVerificationStrategy
{
    VerificationCheckType Type { get; }

    Task<VerificationResult> RunAsync(
        string configJson,
        VerificationContext context,
        CancellationToken cancellationToken = default);
}

public record VerificationResult(bool Passed, string? Message = null);

public record VerificationContext(
    string? CommandOutput,
    int? CommandExitCode,
    IReadOnlyDictionary<string, string> FileContents,
    string CommitSha,
    string CommitMessage);
