using Foundry.Application.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foundry.Application.Timeline;

public sealed class GetTimelineQueryHandler(IAppDbContext db)
    : IRequestHandler<GetTimelineQuery, TimelineResult>
{
    public async Task<TimelineResult> Handle(GetTimelineQuery request, CancellationToken cancellationToken)
    {
        var enrollment = await db.Enrollments
            .AsNoTracking()
            .Include(e => e.Curriculum)
                .ThenInclude(c => c.Modules)
                    .ThenInclude(m => m.Days)
                        .ThenInclude(d => d.Steps)
                            .ThenInclude(s => s.VerificationChecks)
            .FirstOrDefaultAsync(
                e => e.UserId == request.UserId && e.CurriculumId == request.CurriculumId,
                cancellationToken)
            ?? throw new InvalidOperationException(
                $"User {request.UserId} is not enrolled in curriculum {request.CurriculumId}.");

        var completions = await db.StepCompletions
            .AsNoTracking()
            .Where(sc => sc.EnrollmentId == enrollment.Id)
            .ToListAsync(cancellationToken);

        var completionByStepId = completions.ToDictionary(c => c.StepId);
        var completedStepIds = completionByStepId.Keys.ToHashSet();

        var progressByDayId = await db.DayProgressRecords
            .AsNoTracking()
            .Where(dp => dp.EnrollmentId == enrollment.Id)
            .ToDictionaryAsync(dp => dp.DayId, cancellationToken);

        var streak = await db.StreakRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.UserId == request.UserId, cancellationToken);

        var lessonIdsWithQuiz = (await db.QuizQuestions
            .AsNoTracking()
            .Where(q => q.Day.Module.CurriculumId == request.CurriculumId)
            .Select(q => q.DayId)
            .Distinct()
            .ToListAsync(cancellationToken))
            .ToHashSet();

        var modules = enrollment.Curriculum.Modules
            .OrderBy(m => m.Order)
            .Select(m => new TimelineModuleDto(
                m.Id,
                m.Title,
                m.Order,
                m.IsFree,
                m.Days
                    .OrderBy(d => d.Order)
                    .Select(d =>
                    {
                        progressByDayId.TryGetValue(d.Id, out var progress);
                        var isComplete = d.IsComplete(completedStepIds);
                        var hasQuiz = lessonIdsWithQuiz.Contains(d.Id);
                        return new TimelineDayDto(
                            d.Id,
                            d.Title,
                            d.Summary,
                            d.Concept,
                            d.Order,
                            IsStarted: progress is not null,
                            IsComplete: isComplete,
                            QuizComplete: (progress?.QuizComplete ?? false) || (!hasQuiz && isComplete),
                            CurrentStepOrder: progress?.CurrentStepOrder ?? 1,
                            Steps: d.Steps
                                .OrderBy(s => s.Order)
                                .Select(s => new TimelineStepDto(
                                    s.Id,
                                    s.Title,
                                    s.Body,
                                    s.Tip,
                                    s.Order,
                                    s.RequiresVerification,
                                    IsComplete: completedStepIds.Contains(s.Id),
                                    CommitSha: completionByStepId.TryGetValue(s.Id, out var sc) ? sc.CommitSha : null,
                                    s.SuggestedCommitMessage,
                                    s.CommitMessageExplanation,
                                    s.VerificationChecks
                                        .OrderBy(vc => vc.Order)
                                        .Select(vc => new TimelineVerificationCheckDto(
                                            vc.Type.ToString(),
                                            vc.ConfigJson,
                                            vc.Order))
                                        .ToList()))
                                .ToList(),
                            HasQuiz: hasQuiz);
                    })
                    .ToList()))
            .ToList();

        return new TimelineResult(
            enrollment.Id,
            enrollment.Curriculum.Title,
            streak?.CurrentStreak ?? 0,
            streak?.LongestStreak ?? 0,
            streak?.LivesRemaining ?? 3,
            modules);
    }
}
