using Foundry.Api.Auth;
using Foundry.Application.Auth;
using MediatR;
using System.Net.Http.Headers;
using System.Text.Json;

namespace Foundry.Api.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        // Redirect browser to GitHub OAuth.
        app.MapGet("/api/auth/github", (
            string? redirect_uri,
            IConfiguration config) =>
        {
            var clientId = config["GitHub:ClientId"]
                ?? throw new InvalidOperationException("GitHub:ClientId is required.");

            // Encode the extension's local callback URI in the state parameter.
            // This survives the GitHub round-trip without touching the redirect_uri.
            var statePayload = string.IsNullOrEmpty(redirect_uri)
                ? Guid.NewGuid().ToString("N")
                : $"{Guid.NewGuid():N}|{redirect_uri}";

            var state = Convert.ToBase64String(
                System.Text.Encoding.UTF8.GetBytes(statePayload))
                .Replace("+", "-").Replace("/", "_").Replace("=", "");

            var callbackUrl = "https://foundry-api-coderold.azurewebsites.net/api/auth/callback";

            var githubUrl =
                $"https://github.com/login/oauth/authorize" +
                $"?client_id={clientId}" +
                $"&redirect_uri={Uri.EscapeDataString(callbackUrl)}" +
                $"&scope=user%3Aemail" +
                $"&state={state}";

            return Results.Redirect(githubUrl);
        })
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
            string? code,
            string? state) =>
        {
            if (string.IsNullOrEmpty(code))
                return Results.BadRequest(new { error = "Missing code parameter." });

            // Decode extension URI from state.
            string? extensionUri = null;
            if (!string.IsNullOrEmpty(state))
            {
                try
                {
                    var padding = (4 - state.Length % 4) % 4;
                    var base64 = state.Replace("-", "+").Replace("_", "/") + new string('=', padding);
                    var decoded = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(base64));
                    var parts = decoded.Split('|', 2);
                    if (parts.Length == 2) extensionUri = parts[1];
                }
                catch { /* invalid state — continue without extension URI */ }
            }

            var clientId = config["GitHub:ClientId"]!;
            var clientSecret = config["GitHub:ClientSecret"]!;

            var http = httpClientFactory.CreateClient();
            http.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json"));
            http.DefaultRequestHeaders.UserAgent.Add(
                new ProductInfoHeaderValue("FoundryApp", "1.0"));

            // Exchange code for access token.
            var tokenResponse = await http.PostAsync(
                "https://github.com/login/oauth/access_token",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["client_id"] = clientId,
                    ["client_secret"] = clientSecret,
                    ["code"] = code
                }));

            var tokenJson = await tokenResponse.Content.ReadAsStringAsync();
            var tokenDoc = JsonDocument.Parse(tokenJson);

            if (!tokenDoc.RootElement.TryGetProperty("access_token", out var accessTokenEl))
                return Results.Problem("Failed to exchange code for access token.");

            var accessToken = accessTokenEl.GetString()!;

            // Fetch user profile.
            http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            var userResponse = await http.GetAsync("https://api.github.com/user");
            var userJson = await userResponse.Content.ReadAsStringAsync();
            var userDoc = JsonDocument.Parse(userJson);

            var gitHubId = userDoc.RootElement.GetProperty("id").GetInt64();
            var username = userDoc.RootElement.GetProperty("login").GetString() ?? "unknown";
            var displayName = userDoc.RootElement
                .TryGetProperty("name", out var nameEl) && nameEl.ValueKind != JsonValueKind.Null
                ? nameEl.GetString() ?? username
                : username;

            // Fetch primary email.
            var emailResponse = await http.GetAsync("https://api.github.com/user/emails");
            var emailJson = await emailResponse.Content.ReadAsStringAsync();
            var emailDoc = JsonDocument.Parse(emailJson);
            var email = emailDoc.RootElement
                .EnumerateArray()
                .FirstOrDefault(e =>
                    e.TryGetProperty("primary", out var p) && p.GetBoolean())
                .TryGetProperty("email", out var emailEl)
                ? emailEl.GetString() ?? string.Empty
                : string.Empty;

            var command = new AuthenticateGitHubUserCommand(
                gitHubId, username, displayName, email, "UTC");

            var authResult = await sender.Send(command);
            var jwt = jwtService.GenerateToken(authResult.UserId, authResult.GitHubUsername);

            // Redirect back to extension if a local callback URI was provided.
            if (!string.IsNullOrEmpty(extensionUri) &&
                Uri.TryCreate(extensionUri, UriKind.Absolute, out var extUri) &&
                extUri.IsLoopback)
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
