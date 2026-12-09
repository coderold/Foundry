using Foundry.Api.Auth;
using Foundry.Application.Auth;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;

namespace Foundry.Api.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        // Kick off GitHub OAuth — redirects the browser to GitHub.
        app.MapGet("/api/auth/github", () =>
            Results.Challenge(
                new AuthenticationProperties { RedirectUri = "/api/auth/callback" },
                ["GitHub"]))
            .WithName("GitHubLogin")
            .WithTags("Auth")
            .WithSummary("Redirect to GitHub OAuth");

        // GitHub redirects back here after the user authorises the app.
        app.MapGet("/api/auth/callback", async (
            HttpContext httpContext,
            ISender sender,
            JwtService jwtService) =>
        {
            var result = await httpContext.AuthenticateAsync("GitHub");

            if (!result.Succeeded || result.Principal is null)
                return Results.Unauthorized();

            var principal = result.Principal;

            var gitHubIdStr = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? principal.FindFirstValue("urn:github:id");

            if (!long.TryParse(gitHubIdStr, out var gitHubId))
                return Results.Unauthorized();

            var username = principal.FindFirstValue(ClaimTypes.Name)
                ?? principal.FindFirstValue("urn:github:login")
                ?? "unknown";

            var displayName = principal.FindFirstValue("urn:github:name")
                ?? username;

            var email = principal.FindFirstValue(ClaimTypes.Email) ?? string.Empty;

            // Default to UTC — the extension can send the user's real timezone later.
            var timeZoneId = "UTC";

            var command = new AuthenticateGitHubUserCommand(
                gitHubId, username, displayName, email, timeZoneId);

            var authResult = await sender.Send(command);

            var jwt = jwtService.GenerateToken(authResult.UserId, authResult.GitHubUsername);

            // Return the token as JSON — the extension stores it in SecretStorage.
            return Results.Ok(new
            {
                token = jwt,
                userId = authResult.UserId,
                username = authResult.GitHubUsername,
                displayName = authResult.DisplayName
            });
        })
        .WithName("GitHubCallback")
        .WithTags("Auth")
        .WithSummary("GitHub OAuth callback — returns JWT");

        return app;
    }
}
