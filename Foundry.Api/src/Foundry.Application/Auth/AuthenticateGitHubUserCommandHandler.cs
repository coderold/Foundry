using Foundry.Application.Common;
using Foundry.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foundry.Application.Auth;

public sealed class AuthenticateGitHubUserCommandHandler(IAppDbContext db)
    : IRequestHandler<AuthenticateGitHubUserCommand, AuthResult>
{
    public async Task<AuthResult> Handle(AuthenticateGitHubUserCommand request, CancellationToken cancellationToken)
    {
        var user = await db.Users
            .FirstOrDefaultAsync(u => u.GitHubId == request.GitHubId, cancellationToken);

        if (user is null)
        {
            // First sign-in — create user and streak record.
            user = User.Create(
                request.GitHubId,
                request.GitHubUsername,
                request.DisplayName,
                request.Email,
                request.TimeZoneId);

            db.Users.Add(user);

            var streak = StreakRecord.Create(user.Id);
            db.StreakRecords.Add(streak);
        }
        else
        {
            // Returning user — sync profile and preserve their configured timezone.
            user.UpdateProfile(request.DisplayName, user.TimeZoneId, request.GitHubUsername);
        }

        await db.SaveChangesAsync(cancellationToken);

        return new AuthResult(user.Id, user.GitHubUsername, user.DisplayName);
    }
}
