using Foundry.Application.Streaks;
using MediatR;
using System.Security.Claims;

namespace Foundry.Api.Endpoints;

public static class StreakEndpoints
{
    public static IEndpointRouteBuilder MapStreakEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/streak", async (
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken ct) =>
        {
            var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(userIdStr, out var userId))
                return Results.Unauthorized();

            var streak = await sender.Send(new GetStreakQuery(userId), ct);

            return streak is null
                ? Results.NotFound(new { error = "Streak record not found." })
                : Results.Ok(streak);
        })
        .RequireAuthorization()
        .WithName("GetStreak")
        .WithTags("Streak")
        .WithSummary("Get the authenticated user's current streak");

        return app;
    }
}
