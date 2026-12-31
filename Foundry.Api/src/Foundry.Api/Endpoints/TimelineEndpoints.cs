using FluentValidation;
using Foundry.Application.Timeline;
using MediatR;
using System.Security.Claims;

namespace Foundry.Api.Endpoints;

public static class TimelineEndpoints
{
    public static IEndpointRouteBuilder MapTimelineEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/curricula/{curriculumId:guid}/timeline", async (
            Guid curriculumId,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken ct) =>
        {
            var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(userIdStr, out var userId))
                return Results.Unauthorized();

            var query = new GetTimelineQuery(userId, curriculumId);

            try
            {
                var result = await sender.Send(query, ct);
                return Results.Ok(result);
            }
            catch (ValidationException ex)
            {
                return Results.ValidationProblem(
                    ex.Errors.GroupBy(e => e.PropertyName)
                        .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()));
            }
            catch (InvalidOperationException ex)
            {
                return Results.NotFound(new { error = ex.Message });
            }
        })
        .RequireAuthorization()
        .WithName("GetTimeline")
        .WithTags("Timeline")
        .WithSummary("Get the authenticated user's timeline for a curriculum");

        return app;
    }
}
