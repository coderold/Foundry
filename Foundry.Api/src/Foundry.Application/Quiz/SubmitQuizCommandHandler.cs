using Foundry.Application.Common;
using Foundry.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Foundry.Application.Quiz;

public sealed class SubmitQuizCommandHandler(IAppDbContext db)
    : IRequestHandler<SubmitQuizCommand, SubmitQuizResult>
{
    public async Task<SubmitQuizResult> Handle(
        SubmitQuizCommand request, CancellationToken cancellationToken)
    {
        var enrollment = await db.Enrollments
            .FirstOrDefaultAsync(
                e => e.Id == request.EnrollmentId && e.UserId == request.UserId,
                cancellationToken)
            ?? throw new KeyNotFoundException("Enrollment not found.");

        var lesson = await db.Days
            .Include(d => d.Steps)
            .Include(d => d.QuizQuestions)
            .FirstOrDefaultAsync(
                d => d.Id == request.LessonId && d.Module.CurriculumId == enrollment.CurriculumId,
                cancellationToken)
            ?? throw new KeyNotFoundException("Lesson not found.");

        var completedStepIds = await db.StepCompletions
            .Where(sc => sc.EnrollmentId == request.EnrollmentId && sc.Step.DayId == request.LessonId)
            .Select(sc => sc.StepId)
            .ToListAsync(cancellationToken);

        if (!lesson.IsComplete(completedStepIds))
            throw new InvalidOperationException("Complete all verifiable steps in this lesson before taking the quiz.");

        var questions = lesson.QuizQuestions.OrderBy(q => q.Order).ToList();

        if (request.Answers.Count != questions.Count)
            throw new InvalidOperationException(
                $"Expected {questions.Count} answers, got {request.Answers.Count}.");

        // Grade the answers.
        var feedback = new List<QuizAnswerFeedback>();
        int score = 0;

        for (int i = 0; i < questions.Count; i++)
        {
            var q = questions[i];
            var options = JsonSerializer.Deserialize<List<string>>(q.OptionsJson) ?? [];
            var chosen = request.Answers[i];
            if (chosen < 0 || chosen >= options.Count)
                throw new InvalidOperationException(
                    $"Answer index {chosen} is out of range for question {i + 1}.");

            var correct = chosen == q.CorrectIndex;
            if (correct) score++;

            feedback.Add(new QuizAnswerFeedback(
                q.Id,
                q.Question,
                chosen,
                q.CorrectIndex,
                correct,
                q.Explanation));
        }

        // Pass = all correct (can relax this threshold later).
        bool passed = score == questions.Count;

        // Record the attempt.
        db.QuizAttempts.Add(QuizAttempt.Create(
            request.EnrollmentId,
            request.LessonId,
            request.Answers.ToArray(),
            passed));

        if (passed)
        {
            // Mark quiz complete on progress.
            var progress = await db.DayProgressRecords
                .FirstOrDefaultAsync(
                    dp => dp.EnrollmentId == request.EnrollmentId && dp.DayId == request.LessonId,
                    cancellationToken);

            if (progress is null)
            {
                progress = DayProgress.Create(request.EnrollmentId, request.LessonId);
                db.DayProgressRecords.Add(progress);
            }

            progress.CompleteQuiz();
            if (!progress.IsComplete) progress.MarkComplete();

            // Add to library if not already there.
            var alreadyInLibrary = await db.LibraryEntries
                .AnyAsync(
                    le => le.UserId == request.UserId && le.DayId == request.LessonId,
                    cancellationToken);

            if (!alreadyInLibrary)
            {
                db.LibraryEntries.Add(LibraryEntry.Create(request.UserId, request.LessonId));
            }
        }

        await db.SaveChangesAsync(cancellationToken);

        return new SubmitQuizResult(passed, score, questions.Count, feedback);
    }
}
