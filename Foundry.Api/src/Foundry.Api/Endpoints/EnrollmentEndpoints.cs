using FluentValidation;
using Foundry.Application.Enrollments;
using Foundry.Domain.Exceptions;
using MediatR;
using System.Security.Claims;

namespace Foundry.Api.Endpoints;

public static class EnrollmentEndpoints
{
    public static IEndpointRouteBuilder MapEnrollmentEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/curricula/{curriculumId:guid}/enroll", async (
            Guid curriculumId,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken ct) =>
        {
            var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(userIdStr, out var userId))
                return Results.Unauthorized();

            var command = new EnrollInCurriculumCommand(userId, curriculumId);

            try
            {
                var enrollmentId = await sender.Send(command, ct);
                return Results.Created($"/api/curricula/{curriculumId}/timeline", new { enrollmentId });
            }
            catch (ValidationException ex)
            {
                return Results.ValidationProblem(
                    ex.Errors.GroupBy(e => e.PropertyName)
                        .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()));
            }
            catch (DuplicateEnrollmentException ex)
            {
                return Results.Conflict(new { error = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return Results.NotFound(new { error = ex.Message });
            }
        })
        .RequireAuthorization()
        .WithName("EnrollInCurriculum")
        .WithTags("Enrollments")
        .WithSummary("Enroll the authenticated user in a published curriculum");

        return app;
    }
}
