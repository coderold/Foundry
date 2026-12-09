using Foundry.Application.Verification;
using Foundry.Application.Verification.Strategies;
using Foundry.Domain.Entities;
using Foundry.Domain.Enums;

namespace Foundry.Application.Tests;

public class VerificationEngineTests
{
    private static VerificationContext MakeContext(
        int? exitCode = null,
        string? commandOutput = null,
        string commitSha = "abc1234",
        string commitMessage = "feat(domain): add user entity",
        Dictionary<string, string>? files = null)
        => new(
            CommandOutput: commandOutput,
            CommandExitCode: exitCode,
            FileContents: files ?? new Dictionary<string, string>(),
            CommitSha: commitSha,
            CommitMessage: commitMessage);

    private static VerificationCheck MakeCheck(VerificationCheckType type, string configJson, int order = 1)
        => VerificationCheck.Create(Guid.NewGuid(), type, configJson, order);

    private static VerificationEngine BuildEngine()
        => new([
            new CommandSucceedsStrategy(),
            new FileExistsStrategy(),
            new FileContainsStrategy(),
            new PatternMatchesStrategy()
        ]);

    // ── CommandSucceeds ──────────────────────────────────────────────────────

    [Fact]
    public async Task CommandSucceeds_passes_when_exit_code_is_zero()
    {
        var engine = BuildEngine();
        var checks = new[] { MakeCheck(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build"}""") };
        var result = await engine.RunAsync(checks, MakeContext(exitCode: 0));
        Assert.True(result.Passed);
    }

    [Fact]
    public async Task CommandSucceeds_fails_when_exit_code_is_nonzero()
    {
        var engine = BuildEngine();
        var checks = new[] { MakeCheck(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build"}""") };
        var result = await engine.RunAsync(checks, MakeContext(exitCode: 1, commandOutput: "Build failed."));
        Assert.False(result.Passed);
        Assert.Contains("exit code 1", result.FailureMessage);
    }

    [Fact]
    public async Task CommandSucceeds_fails_when_no_exit_code_reported()
    {
        var engine = BuildEngine();
        var checks = new[] { MakeCheck(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build"}""") };
        var result = await engine.RunAsync(checks, MakeContext(exitCode: null));
        Assert.False(result.Passed);
    }

    // ── FileExists ───────────────────────────────────────────────────────────

    [Fact]
    public async Task FileExists_passes_when_file_is_present()
    {
        var engine = BuildEngine();
        var checks = new[] { MakeCheck(VerificationCheckType.FileExists, """{"path":"src/User.cs"}""") };
        var ctx = MakeContext(files: new() { ["src/User.cs"] = "public class User {}" });
        var result = await engine.RunAsync(checks, ctx);
        Assert.True(result.Passed);
    }

    [Fact]
    public async Task FileExists_fails_when_file_is_missing()
    {
        var engine = BuildEngine();
        var checks = new[] { MakeCheck(VerificationCheckType.FileExists, """{"path":"src/User.cs"}""") };
        var result = await engine.RunAsync(checks, MakeContext());
        Assert.False(result.Passed);
        Assert.Contains("src/User.cs", result.FailureMessage);
    }

    // ── FileContains ─────────────────────────────────────────────────────────

    [Fact]
    public async Task FileContains_passes_when_pattern_matches()
    {
        var engine = BuildEngine();
        var checks = new[] { MakeCheck(VerificationCheckType.FileContains, """{"path":"src/User.cs","pattern":"public Guid Id"}""") };
        var ctx = MakeContext(files: new() { ["src/User.cs"] = "public Guid Id { get; private set; }" });
        var result = await engine.RunAsync(checks, ctx);
        Assert.True(result.Passed);
    }

    [Fact]
    public async Task FileContains_fails_when_pattern_does_not_match()
    {
        var engine = BuildEngine();
        var checks = new[] { MakeCheck(VerificationCheckType.FileContains, """{"path":"src/User.cs","pattern":"public Guid Id"}""") };
        var ctx = MakeContext(files: new() { ["src/User.cs"] = "public int Id { get; set; }" });
        var result = await engine.RunAsync(checks, ctx);
        Assert.False(result.Passed);
    }

    [Fact]
    public async Task FileContains_is_case_insensitive_when_configured()
    {
        var engine = BuildEngine();
        var checks = new[] { MakeCheck(VerificationCheckType.FileContains, """{"path":"src/User.cs","pattern":"PUBLIC GUID ID","caseInsensitive":true}""") };
        var ctx = MakeContext(files: new() { ["src/User.cs"] = "public Guid Id { get; private set; }" });
        var result = await engine.RunAsync(checks, ctx);
        Assert.True(result.Passed);
    }

    // ── PatternMatches ───────────────────────────────────────────────────────

    [Fact]
    public async Task PatternMatches_passes_when_commit_message_matches()
    {
        var engine = BuildEngine();
        var checks = new[] { MakeCheck(VerificationCheckType.PatternMatches, """{"pattern":"^feat\\(domain\\):"}""") };
        var ctx = MakeContext(commitMessage: "feat(domain): add user entity");
        var result = await engine.RunAsync(checks, ctx);
        Assert.True(result.Passed);
    }

    [Fact]
    public async Task PatternMatches_fails_when_commit_message_does_not_match()
    {
        var engine = BuildEngine();
        var checks = new[] { MakeCheck(VerificationCheckType.PatternMatches, """{"pattern":"^feat\\(domain\\):"}""") };
        var ctx = MakeContext(commitMessage: "added some stuff");
        var result = await engine.RunAsync(checks, ctx);
        Assert.False(result.Passed);
    }

    // ── Engine ordering and short-circuit ────────────────────────────────────

    [Fact]
    public async Task Engine_stops_at_first_failing_check()
    {
        var engine = BuildEngine();
        var checks = new[]
        {
            MakeCheck(VerificationCheckType.FileExists, """{"path":"src/User.cs"}""", order: 1),
            MakeCheck(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build"}""", order: 2)
        };

        // File missing (check 1 fails), command exit code 0 (check 2 would pass).
        var ctx = MakeContext(exitCode: 0);
        var result = await engine.RunAsync(checks, ctx);

        Assert.False(result.Passed);
        Assert.Contains("src/User.cs", result.FailureMessage);
    }

    [Fact]
    public async Task Engine_passes_when_all_checks_pass()
    {
        var engine = BuildEngine();
        var checks = new[]
        {
            MakeCheck(VerificationCheckType.FileExists, """{"path":"src/User.cs"}""", order: 1),
            MakeCheck(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build"}""", order: 2)
        };

        var ctx = MakeContext(
            exitCode: 0,
            files: new() { ["src/User.cs"] = "public class User {}" });

        var result = await engine.RunAsync(checks, ctx);
        Assert.True(result.Passed);
    }
}
