using Foundry.Application.Common;
using Foundry.Application.Verification;
using Foundry.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foundry.Application.Tasks;

public sealed class CompleteTaskCommandHandler(
    IAppDbContext db,
    VerificationEngine verificationEngine)
    : IRequestHandler<CompleteTaskCommand, CompleteTaskResult>
{
    public async Task<CompleteTaskResult> Handle(
        CompleteTaskCommand request,
        CancellationToken cancellationToken)
    {
        var enrollment = await db.Enrollments
            .FirstOrDefaultAsync(
                e => e.Id == request.EnrollmentId && e.UserId == request.UserId,
                cancellationToken)
            ?? throw new InvalidOperationException($"Enrollment {request.EnrollmentId} not found for this user.");

        var step = await db.Steps
            .Include(s => s.VerificationChecks)
            .FirstOrDefaultAsync(
                s => s.Id == request.StepId && s.Day.Module.CurriculumId == enrollment.CurriculumId,
                cancellationToken)
            ?? throw new InvalidOperationException($"Step {request.StepId} not found.");

        // Idempotency — return success if already completed.
        bool alreadyCompleted = await db.StepCompletions
            .AnyAsync(
                sc => sc.EnrollmentId == request.EnrollmentId && sc.StepId == request.StepId,
                cancellationToken);

        if (alreadyCompleted)
        {
            return new CompleteTaskResult(
                Passed: true,
                FailureMessage: null,
                SuggestedCommitMessage: step.SuggestedCommitMessage,
                CommitMessageExplanation: step.CommitMessageExplanation);
        }

        // Run verification checks.
        var context = new VerificationContext(
            CommandOutput: request.CommandOutput,
            CommandExitCode: request.CommandExitCode,
            FileContents: request.FileContents,
            CommitSha: request.CommitSha,
            CommitMessage: request.CommitMessage);

        var engineResult = await verificationEngine.RunAsync(
            step.VerificationChecks, context, cancellationToken);

        if (!engineResult.Passed)
        {
            return new CompleteTaskResult(
                Passed: false,
                FailureMessage: engineResult.FailureMessage,
                SuggestedCommitMessage: null,
                CommitMessageExplanation: null);
        }

        // All checks passed — record completion.
        var user = await db.Users
            .FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"User {request.UserId} not found.");

        var completion = StepCompletion.Create(
            enrollmentId: request.EnrollmentId,
            stepId: request.StepId,
            commitSha: request.CommitSha,
            commitMessage: request.CommitMessage,
            timeZoneId: user.TimeZoneId);

        db.StepCompletions.Add(completion);

        // Update streak.
        var streak = await db.StreakRecords
            .FirstOrDefaultAsync(s => s.UserId == request.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"StreakRecord not found for user {request.UserId}.");

        var tz = TimeZoneInfo.FindSystemTimeZoneById(user.TimeZoneId);
        var localDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz));
        streak.RecordActivity(localDate);

        // Update or create DayProgress.
        var progress = await db.DayProgressRecords
            .FirstOrDefaultAsync(
                dp => dp.EnrollmentId == request.EnrollmentId && dp.DayId == step.DayId,
                cancellationToken);

        if (progress is null)
        {
            progress = DayProgress.Create(request.EnrollmentId, step.DayId);
            db.DayProgressRecords.Add(progress);
        }

        // Check if lesson is fully complete (all verifiable steps done).
        var day = await db.Days
            .Include(d => d.Steps)
            .FirstOrDefaultAsync(d => d.Id == step.DayId, cancellationToken);

        if (day is not null)
        {
            var maxStepOrder = day.Steps.Count > 0 ? day.Steps.Max(s => s.Order) : step.Order;
            progress.AdvanceToStep(Math.Min(step.Order + 1, maxStepOrder));

            var allCompleted = await db.StepCompletions
                .Where(sc => sc.EnrollmentId == request.EnrollmentId && sc.Step.DayId == step.DayId)
                .Select(sc => sc.StepId)
                .ToListAsync(cancellationToken);

            allCompleted.Add(request.StepId);

            if (day.IsComplete(allCompleted))
            {
                progress.MarkComplete();

                var hasQuiz = await db.QuizQuestions
                    .AnyAsync(q => q.DayId == step.DayId, cancellationToken);

                if (!hasQuiz)
                {
                    progress.CompleteQuiz();

                    var alreadyInLibrary = await db.LibraryEntries
                        .AnyAsync(
                            le => le.UserId == request.UserId && le.DayId == step.DayId,
                            cancellationToken);

                    if (!alreadyInLibrary)
                        db.LibraryEntries.Add(LibraryEntry.Create(request.UserId, step.DayId));
                }
            }
        }
        else
        {
            progress.AdvanceToStep(step.Order + 1);
        }

        await db.SaveChangesAsync(cancellationToken);

        return new CompleteTaskResult(
            Passed: true,
            FailureMessage: null,
            SuggestedCommitMessage: step.SuggestedCommitMessage,
            CommitMessageExplanation: step.CommitMessageExplanation);
    }
}
