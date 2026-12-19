using MediatR;

namespace Foundry.Application.Timeline;

/// <summary>Returns the learner's full day-by-day timeline for a curriculum enrollment.</summary>
/// <param name="UserId">The authenticated user's ID.</param>
/// <param name="CurriculumId">The curriculum to fetch the timeline for.</param>
public record GetTimelineQuery(Guid UserId, Guid CurriculumId) : IRequest<TimelineResult>;

public record TimelineResult(
    Guid EnrollmentId,
    string CurriculumTitle,
    int CurrentStreak,
    int LongestStreak,
    int LivesRemaining,
    IReadOnlyList<TimelineModuleDto> Modules);

public record TimelineModuleDto(
    Guid Id,
    string Title,
    int Order,
    IReadOnlyList<TimelineDayDto> Days);

public record TimelineDayDto(
    Guid Id,
    string Title,
    string Summary,
    string Concept,
    int Order,
    bool IsStarted,
    bool IsComplete,
    IReadOnlyList<TimelineTaskDto> Tasks);

public record TimelineTaskDto(
    Guid Id,
    string Title,
    int Order,
    bool IsComplete,
    string? CommitSha);
