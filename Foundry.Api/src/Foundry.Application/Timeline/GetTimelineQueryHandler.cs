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
            .Include(e => e.Curriculum)
                .ThenInclude(c => c.Modules)
                    .ThenInclude(m => m.Days)
                        .ThenInclude(d => d.Tasks)
            .FirstOrDefaultAsync(
                e => e.UserId == request.UserId && e.CurriculumId == request.CurriculumId,
                cancellationToken)
            ?? throw new InvalidOperationException(
                $"User {request.UserId} is not enrolled in curriculum {request.CurriculumId}.");

        // Load all completions for this enrollment in one query.
        var completions = await db.TaskCompletions
            .Where(tc => tc.EnrollmentId == enrollment.Id)
            .ToListAsync(cancellationToken);

        var completedTaskIds = completions.Select(c => c.LearningTaskId).ToHashSet();

        // Load progress records to know which days are started.
        var progressDayIds = await db.DayProgressRecords
            .Where(dp => dp.EnrollmentId == enrollment.Id)
            .Select(dp => dp.DayId)
            .ToHashSetAsync(cancellationToken);

        var streak = await db.StreakRecords
            .FirstOrDefaultAsync(s => s.UserId == request.UserId, cancellationToken);

        var modules = enrollment.Curriculum.Modules
            .OrderBy(m => m.Order)
            .Select(m => new TimelineModuleDto(
                m.Id,
                m.Title,
                m.Order,
                m.Days
                    .OrderBy(d => d.Order)
                    .Select(d => new TimelineDayDto(
                        d.Id,
                        d.Title,
                        d.Summary,
                        d.Concept,
                        d.Order,
                        IsStarted: progressDayIds.Contains(d.Id),
                        IsComplete: d.IsComplete(completedTaskIds),
                        Tasks: d.Tasks
                            .OrderBy(t => t.Order)
                            .Select(t => new TimelineTaskDto(
                                t.Id,
                                t.Title,
                                t.Order,
                                IsComplete: completedTaskIds.Contains(t.Id),
                                CommitSha: completions
                                    .FirstOrDefault(c => c.LearningTaskId == t.Id)?.CommitSha))
                            .ToList()))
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
