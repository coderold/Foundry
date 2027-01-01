using Foundry.Api.Auth;
using Foundry.Application.Auth;
using MediatR;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;
using System.Net.Http.Headers;
using System.Text.Json;

namespace Foundry.Api.Endpoints;

public static class AuthEndpoints
{
    private const string StateProtectorPurpose = "Foundry.GitHubOAuth.State.v1";

    private static bool IsAllowedExtensionUri(string? rawUri, out Uri? parsed)
    {
        parsed = null;
        if (string.IsNullOrWhiteSpace(rawUri)) return false;

        // VS Code's Uri.parse/openExternal can double-encode query separators (e.g. %3F -> %253F).
        var normalized = rawUri;
        if (!normalized.Contains("://", StringComparison.Ordinal) ||
            (!normalized.Contains('?') && normalized.Contains("%3F", StringComparison.OrdinalIgnoreCase)))
        {
            normalized = Uri.UnescapeDataString(normalized);
        }

        if (!Uri.TryCreate(normalized, UriKind.Absolute, out var uri)) return false;
        if (uri.Scheme != Uri.UriSchemeHttp || !uri.IsLoopback) return false;
        if (!string.Equals(uri.AbsolutePath, "/callback", StringComparison.Ordinal)) return false;
        parsed = uri;
        return true;
    }

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        // Redirect browser to GitHub OAuth.
        app.MapGet("/api/auth/github", (
            HttpContext httpContext,
            string? redirect_uri,
            IConfiguration config,
            IDataProtectionProvider dataProtection) =>
        {
            var clientId = config["GitHub:ClientId"]
                ?? throw new InvalidOperationException("GitHub:ClientId is required.");

            Uri? normalizedRedirect = null;
            if (!string.IsNullOrEmpty(redirect_uri) && !IsAllowedExtensionUri(redirect_uri, out normalizedRedirect))
                return Results.BadRequest(new { error = "Invalid redirect_uri." });

            // Sign and time-limit the OAuth state (nonce + optional extension callback URI)
            // to prevent login CSRF and state tampering.
            var protector = dataProtection
                .CreateProtector(StateProtectorPurpose)
                .ToTimeLimitedDataProtector();

            var statePayload = normalizedRedirect is null
                ? Guid.NewGuid().ToString("N")
                : $"{Guid.NewGuid():N}|{normalizedRedirect}";

            var state = protector.Protect(statePayload, TimeSpan.FromMinutes(10));

            var callbackUrl = config["GitHub:CallbackUrl"];
            if (string.IsNullOrWhiteSpace(callbackUrl))
            {
                callbackUrl = $"{httpContext.Request.Scheme}://{httpContext.Request.Host}/api/auth/callback";
            }

            var githubUrl =
                $"https://github.com/login/oauth/authorize" +
                $"?client_id={Uri.EscapeDataString(clientId)}" +
                $"&redirect_uri={Uri.EscapeDataString(callbackUrl)}" +
                $"&scope=user%3Aemail" +
                $"&state={Uri.EscapeDataString(state)}";

            return Results.Redirect(githubUrl);
        })
        .RequireRateLimiting("auth")
        .WithName("GitHubLogin")
        .WithTags("Auth")
        .WithSummary("Redirect to GitHub OAuth");

        // GitHub posts the code back here — exchange it for a token manually.
        app.MapGet("/api/auth/callback", async (
            HttpContext httpContext,
            ISender sender,
            JwtService jwtService,
            IConfiguration config,
            IHttpClientFactory httpClientFactory,
            IDataProtectionProvider dataProtection,
            string? code,
            string? state,
            CancellationToken ct) =>
        {
            httpContext.Response.Headers.CacheControl = "no-store";

            if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(state))
                return Results.BadRequest(new { error = "Missing code or state parameter." });

            // Verify and unprotect state.
            string? extensionUri = null;
            try
            {
                var protector = dataProtection
                    .CreateProtector(StateProtectorPurpose)
                    .ToTimeLimitedDataProtector();

                var decoded = protector.Unprotect(state);
                var parts = decoded.Split('|', 2);
                if (parts.Length == 2 && !string.IsNullOrEmpty(parts[1]))
                    extensionUri = parts[1];
            }
            catch
            {
                return Results.BadRequest(new { error = "Invalid or expired OAuth state." });
            }

            var clientId = config["GitHub:ClientId"]
                ?? throw new InvalidOperationException("GitHub:ClientId is required.");
            var clientSecret = config["GitHub:ClientSecret"]
                ?? throw new InvalidOperationException("GitHub:ClientSecret is required.");

            var http = httpClientFactory.CreateClient();
            http.Timeout = TimeSpan.FromSeconds(15);
            http.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json"));
            http.DefaultRequestHeaders.UserAgent.Add(
                new ProductInfoHeaderValue("FoundryApp", "1.0"));

            // Exchange code for access token.
            using var tokenResponse = await http.PostAsync(
                "https://github.com/login/oauth/access_token",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["client_id"] = clientId,
                    ["client_secret"] = clientSecret,
                    ["code"] = code
                }),
                ct);

            if (!tokenResponse.IsSuccessStatusCode)
                return Results.Problem("GitHub token exchange failed.", statusCode: StatusCodes.Status502BadGateway);

            var tokenJson = await tokenResponse.Content.ReadAsStringAsync(ct);
            using var tokenDoc = JsonDocument.Parse(tokenJson);

            if (!tokenDoc.RootElement.TryGetProperty("access_token", out var accessTokenEl) ||
                string.IsNullOrWhiteSpace(accessTokenEl.GetString()))
                return Results.Problem("Failed to exchange code for access token.", statusCode: StatusCodes.Status502BadGateway);

            var accessToken = accessTokenEl.GetString()!;

            // Fetch user profile.
            http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            using var userResponse = await http.GetAsync("https://api.github.com/user", ct);
            if (!userResponse.IsSuccessStatusCode)
                return Results.Problem("Failed to fetch GitHub user profile.", statusCode: StatusCodes.Status502BadGateway);

            var userJson = await userResponse.Content.ReadAsStringAsync(ct);
            using var userDoc = JsonDocument.Parse(userJson);

            if (!userDoc.RootElement.TryGetProperty("id", out var idEl) || !idEl.TryGetInt64(out var gitHubId))
                return Results.Problem("Invalid GitHub user profile response.", statusCode: StatusCodes.Status502BadGateway);

            var username = userDoc.RootElement.TryGetProperty("login", out var loginEl)
                ? loginEl.GetString() ?? "unknown"
                : "unknown";
            var displayName = userDoc.RootElement
                .TryGetProperty("name", out var nameEl) && nameEl.ValueKind != JsonValueKind.Null
                ? nameEl.GetString() ?? username
                : username;

            // Fetch primary/verified email with noreply fallback.
            var email = $"{gitHubId}+{username}@users.noreply.github.com";
            using var emailResponse = await http.GetAsync("https://api.github.com/user/emails", ct);
            if (emailResponse.IsSuccessStatusCode)
            {
                var emailJson = await emailResponse.Content.ReadAsStringAsync(ct);
                using var emailDoc = JsonDocument.Parse(emailJson);
                if (emailDoc.RootElement.ValueKind == JsonValueKind.Array)
                {
                    string? primaryEmail = null;
                    string? verifiedEmail = null;
                    foreach (var entry in emailDoc.RootElement.EnumerateArray())
                    {
                        var addr = entry.TryGetProperty("email", out var eEl) ? eEl.GetString() : null;
                        if (string.IsNullOrWhiteSpace(addr)) continue;
                        var isPrimary = entry.TryGetProperty("primary", out var pEl) && pEl.ValueKind == JsonValueKind.True;
                        var isVerified = entry.TryGetProperty("verified", out var vEl) && vEl.ValueKind == JsonValueKind.True;
                        if (isPrimary && isVerified) { primaryEmail = addr; break; }
                        if (isVerified && verifiedEmail is null) verifiedEmail = addr;
                    }
                    email = primaryEmail ?? verifiedEmail ?? email;
                }
            }

            var command = new AuthenticateGitHubUserCommand(
                gitHubId, username, displayName, email, "UTC");

            var authResult = await sender.Send(command, ct);
            var jwt = jwtService.GenerateToken(authResult.UserId, authResult.GitHubUsername);

            // Redirect back to extension if a valid local callback URI was provided.
            if (IsAllowedExtensionUri(extensionUri, out var extUri))
            {
                var callbackUrl = QueryHelpers.AddQueryString(extUri!.ToString(), new Dictionary<string, string?>
                {
                    ["token"] = jwt,
                    ["userId"] = authResult.UserId.ToString(),
                    ["username"] = authResult.GitHubUsername,
                    ["displayName"] = authResult.DisplayName,
                });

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
        .RequireRateLimiting("auth")
        .WithName("GitHubCallback")
        .WithTags("Auth")
        .WithSummary("GitHub OAuth callback — returns JWT");

        return app;
    }
}
