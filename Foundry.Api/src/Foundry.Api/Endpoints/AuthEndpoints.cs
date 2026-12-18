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
        app.MapGet("/api/auth/github", (string? redirect_uri) =>
        {
            var props = new AuthenticationProperties
            {
                RedirectUri = "/api/auth/callback"
            };

            if (!string.IsNullOrEmpty(redirect_uri) &&
                Uri.TryCreate(redirect_uri, UriKind.Absolute, out var uri) &&
                uri.IsLoopback)
            {
                props.Items["extension_redirect_uri"] = redirect_uri;
            }

            return Results.Challenge(props, ["GitHub"]);
        })
        .WithName("GitHubLogin")
        .WithTags("Auth")
        .WithSummary("Redirect to GitHub OAuth");

        app.MapGet("/api/auth/callback", async (
            HttpContext httpContext,
            ISender sender,
            JwtService jwtService) =>
        {
            var result = await httpContext.AuthenticateAsync("ExternalCookie");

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

            var displayName = principal.FindFirstValue("urn:github:name") ?? username;
            var email = principal.FindFirstValue(ClaimTypes.Email) ?? string.Empty;

            var command = new AuthenticateGitHubUserCommand(
                gitHubId, username, displayName, email, "UTC");

            var authResult = await sender.Send(command);
            var jwt = jwtService.GenerateToken(authResult.UserId, authResult.GitHubUsername);

            string? extensionUri = null;
            result.Properties?.Items.TryGetValue("extension_redirect_uri", out extensionUri);

            if (!string.IsNullOrEmpty(extensionUri))
            {
                var callbackUrl =
                    $"{extensionUri}" +
                    $"?token={Uri.EscapeDataString(jwt)}" +
                    $"&userId={authResult.UserId}" +
                    $"&username={Uri.EscapeDataString(authResult.GitHubUsername)}" +
                    $"&displayName={Uri.EscapeDataString(authResult.DisplayName)}";

                return Results.Redirect(callbackUrl);
            }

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
