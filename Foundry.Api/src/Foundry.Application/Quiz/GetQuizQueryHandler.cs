using Foundry.Application.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Foundry.Application.Quiz;

public sealed class GetQuizQueryHandler(IAppDbContext db)
    : IRequestHandler<GetQuizQuery, GetQuizResult>
{
    public async Task<GetQuizResult> Handle(GetQuizQuery request, CancellationToken cancellationToken)
    {
        var enrollment = await db.Enrollments
            .FirstOrDefaultAsync(
                e => e.Id == request.EnrollmentId && e.UserId == request.UserId,
                cancellationToken)
            ?? throw new InvalidOperationException("Enrollment not found.");

        var lesson = await db.Days
            .Include(d => d.QuizQuestions)
            .FirstOrDefaultAsync(
                d => d.Id == request.LessonId && d.Module.CurriculumId == enrollment.CurriculumId,
                cancellationToken)
            ?? throw new InvalidOperationException("Lesson not found.");

        var progress = await db.DayProgressRecords
            .FirstOrDefaultAsync(
                dp => dp.EnrollmentId == request.EnrollmentId && dp.DayId == request.LessonId,
                cancellationToken);

        var alreadyPassed = progress?.QuizComplete ?? false;

        var questions = lesson.QuizQuestions
            .OrderBy(q => q.Order)
            .Select(q =>
            {
                var options = JsonSerializer.Deserialize<List<string>>(q.OptionsJson) ?? [];
                return new QuizQuestionDto(
                    q.Id,
                    q.Question,
                    options.AsReadOnly(),
                    q.Order);
            })
            .ToList();

        return new GetQuizResult(
            lesson.Id,
            lesson.Title,
            alreadyPassed,
            questions);
    }
}
