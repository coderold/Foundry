using MediatR;

namespace Foundry.Application.Timeline;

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
    bool IsFree,
    IReadOnlyList<TimelineDayDto> Days);

public record TimelineDayDto(
    Guid Id,
    string Title,
    string Summary,
    string Concept,
    int Order,
    bool IsStarted,
    bool IsComplete,
    bool QuizComplete,
    int CurrentStepOrder,
    IReadOnlyList<TimelineStepDto> Steps,
    bool HasQuiz = true);

public record TimelineStepDto(
    Guid Id,
    string Title,
    string Body,
    string Tip,
    int Order,
    bool RequiresVerification,
    bool IsComplete,
    string? CommitSha,
    string SuggestedCommitMessage,
    string CommitMessageExplanation,
    IReadOnlyList<TimelineVerificationCheckDto> VerificationChecks);

public record TimelineVerificationCheckDto(
    string Type,
    string ConfigJson,
    int Order);
