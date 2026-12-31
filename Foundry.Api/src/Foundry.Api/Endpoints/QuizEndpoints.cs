using FluentValidation;
using Foundry.Application.Quiz;
using MediatR;
using System.Security.Claims;

namespace Foundry.Api.Endpoints;

public static class QuizEndpoints
{
    public static IEndpointRouteBuilder MapQuizEndpoints(this IEndpointRouteBuilder app)
    {
        // GET /api/enrollments/{enrollmentId}/lessons/{lessonId}/quiz
        // Returns quiz questions without correct answers.
        app.MapGet("/api/enrollments/{enrollmentId:guid}/lessons/{lessonId:guid}/quiz",
            async (
                Guid enrollmentId,
                Guid lessonId,
                ClaimsPrincipal user,
                ISender sender,
                CancellationToken ct) =>
            {
                if (!Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
                    return Results.Unauthorized();

                try
                {
                    var result = await sender.Send(
                        new GetQuizQuery(userId, enrollmentId, lessonId), ct);
                    return Results.Ok(result);
                }
                catch (InvalidOperationException ex)
                {
                    return Results.NotFound(new { error = ex.Message });
                }
            })
        .RequireAuthorization()
        .WithName("GetQuiz")
        .WithTags("Quiz")
        .WithSummary("Get quiz questions for a lesson (no correct answers)");

        // POST /api/enrollments/{enrollmentId}/lessons/{lessonId}/quiz
        // Submit answers — returns feedback and pass/fail.
        app.MapPost("/api/enrollments/{enrollmentId:guid}/lessons/{lessonId:guid}/quiz",
            async (
                Guid enrollmentId,
                Guid lessonId,
                SubmitQuizRequest body,
                ClaimsPrincipal user,
                ISender sender,
                CancellationToken ct) =>
            {
                if (!Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
                    return Results.Unauthorized();

                try
                {
                    var result = await sender.Send(
                        new SubmitQuizCommand(userId, enrollmentId, lessonId, body.Answers), ct);

                    return result.Passed
                        ? Results.Ok(result)
                        : Results.UnprocessableEntity(result);
                }
                catch (ValidationException ex)
                {
                    return Results.ValidationProblem(
                        ex.Errors.GroupBy(e => e.PropertyName)
                            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()));
                }
                catch (KeyNotFoundException ex)
                {
                    return Results.NotFound(new { error = ex.Message });
                }
                catch (InvalidOperationException ex)
                {
                    return Results.BadRequest(new { error = ex.Message });
                }
            })
        .RequireAuthorization()
        .RequireRateLimiting("api")
        .WithName("SubmitQuiz")
        .WithTags("Quiz")
        .WithSummary("Submit quiz answers — returns feedback and unlocks library entry on pass");

        return app;
    }
}

public record SubmitQuizRequest(IReadOnlyList<int> Answers);
