using Foundry.Application.Library;
using MediatR;
using System.Security.Claims;

namespace Foundry.Api.Endpoints;

public static class LibraryEndpoints
{
    public static IEndpointRouteBuilder MapLibraryEndpoints(this IEndpointRouteBuilder app)
    {
        // GET /api/library
        // Returns all unlocked lesson concepts for the authenticated user.
        app.MapGet("/api/library",
            async (
                ClaimsPrincipal user,
                ISender sender,
                CancellationToken ct) =>
            {
                if (!Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
                    return Results.Unauthorized();

                var result = await sender.Send(new GetLibraryQuery(userId), ct);
                return Results.Ok(result);
            })
        .RequireAuthorization()
        .WithName("GetLibrary")
        .WithTags("Library")
        .WithSummary("Get the authenticated user's personal knowledge library");

        return app;
    }
}
