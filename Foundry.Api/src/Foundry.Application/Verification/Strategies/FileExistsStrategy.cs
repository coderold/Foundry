using Foundry.Domain.Enums;
using System.Text.Json;

namespace Foundry.Application.Verification.Strategies;

/// <summary>
/// Passes when the specified file is present in the submitted file contents.
/// Config: { "path": "src/Foundry.Domain/Entities/User.cs" }
/// </summary>
public sealed class FileExistsStrategy : IVerificationStrategy
{
    public VerificationCheckType Type => VerificationCheckType.FileExists;

    public Task<VerificationResult> RunAsync(
        string configJson,
        VerificationContext context,
        CancellationToken cancellationToken = default)
    {
        var config = JsonSerializer.Deserialize<FileExistsConfig>(configJson,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Invalid FileExists config.");

        bool passed = context.FileContents.ContainsKey(config.Path);

        var message = passed
            ? $"`{config.Path}` exists."
            : $"`{config.Path}` was not found. Make sure you created the file at the correct path.";

        return Task.FromResult(new VerificationResult(passed, message));
    }

    private sealed record FileExistsConfig(string Path);
}
