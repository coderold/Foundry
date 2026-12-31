using FluentValidation;
using Foundry.Application.Tasks;
using MediatR;
using System.Security.Claims;

namespace Foundry.Api.Endpoints;

public static class TaskEndpoints
{
    public static IEndpointRouteBuilder MapTaskEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/enrollments/{enrollmentId:guid}/steps/{stepId:guid}/complete",
            async (
                Guid enrollmentId,
                Guid stepId,
                CompleteTaskRequest body,
                ClaimsPrincipal user,
                ISender sender,
                CancellationToken ct) =>
            {
                var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);

                if (!Guid.TryParse(userIdStr, out var userId))
                    return Results.Unauthorized();

                var command = new CompleteTaskCommand(
                    UserId: userId,
                    EnrollmentId: enrollmentId,
                    StepId: stepId,
                    CommitSha: body.CommitSha,
                    CommitMessage: body.CommitMessage,
                    CommandOutput: body.CommandOutput,
                    CommandExitCode: body.CommandExitCode,
                    FileContents: body.FileContents ?? new Dictionary<string, string>());

                try
                {
                    var result = await sender.Send(command, ct);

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
                catch (InvalidOperationException ex)
                {
                    return Results.NotFound(new { error = ex.Message });
                }
            })
        .RequireAuthorization()
        .RequireRateLimiting("api")
        .WithName("CompleteTask")
        .WithTags("Tasks")
        .WithSummary("Submit a task completion with verification context");

        return app;
    }
}

public record CompleteTaskRequest(
    string CommitSha,
    string CommitMessage,
    string? CommandOutput,
    int? CommandExitCode,
    IReadOnlyDictionary<string, string>? FileContents);
