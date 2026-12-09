using Foundry.Domain.Enums;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Foundry.Application.Verification.Strategies;

/// <summary>
/// Passes when the command the extension ran exited with code 0.
/// Config: { "command": "dotnet build", "workingDirectory": "${workspaceRoot}" }
/// The extension is responsible for running the command and reporting the exit code.
/// </summary>
public sealed class CommandSucceedsStrategy : IVerificationStrategy
{
    public VerificationCheckType Type => VerificationCheckType.CommandSucceeds;

    public Task<VerificationResult> RunAsync(
        string configJson,
        VerificationContext context,
        CancellationToken cancellationToken = default)
    {
        var config = JsonSerializer.Deserialize<CommandSucceedsConfig>(configJson,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Invalid CommandSucceeds config.");

        if (context.CommandExitCode is null)
            return Task.FromResult(new VerificationResult(false, "No command output was reported."));

        bool passed = context.CommandExitCode == 0;

        var message = passed
            ? $"`{config.Command}` exited successfully."
            : $"`{config.Command}` failed with exit code {context.CommandExitCode}.\n{context.CommandOutput}";

        return Task.FromResult(new VerificationResult(passed, message));
    }

    private sealed record CommandSucceedsConfig(string Command, string? WorkingDirectory = null);
}
