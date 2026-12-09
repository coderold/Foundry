using MediatR;

namespace Foundry.Application.Auth;

/// <summary>
/// Upserts a user from GitHub OAuth data and returns a JWT for the session.
/// Called by the API after the GitHub OAuth callback succeeds.
/// </summary>
public record AuthenticateGitHubUserCommand(
    long GitHubId,
    string GitHubUsername,
    string DisplayName,
    string Email,
    string TimeZoneId) : IRequest<AuthResult>;

public record AuthResult(Guid UserId, string GitHubUsername, string DisplayName);
