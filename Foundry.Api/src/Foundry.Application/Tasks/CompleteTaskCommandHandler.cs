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
        // Load the task with its verification checks.
        var task = await db.LearningTasks
            .Include(t => t.VerificationChecks)
            .FirstOrDefaultAsync(t => t.Id == request.TaskId, cancellationToken)
            ?? throw new InvalidOperationException($"Task {request.TaskId} not found.");

        // Confirm the enrollment belongs to this user.
        var enrollment = await db.Enrollments
            .FirstOrDefaultAsync(
                e => e.Id == request.EnrollmentId && e.UserId == request.UserId,
                cancellationToken)
            ?? throw new InvalidOperationException($"Enrollment {request.EnrollmentId} not found for this user.");

        // Idempotency — return success if already completed.
        bool alreadyCompleted = await db.TaskCompletions
            .AnyAsync(
                tc => tc.EnrollmentId == request.EnrollmentId && tc.LearningTaskId == request.TaskId,
                cancellationToken);

        if (alreadyCompleted)
        {
            return new CompleteTaskResult(
                Passed: true,
                FailureMessage: null,
                SuggestedCommitMessage: task.SuggestedCommitMessage,
                CommitMessageExplanation: task.CommitMessageExplanation);
        }

        // Run verification checks.
        var context = new VerificationContext(
            CommandOutput: request.CommandOutput,
            CommandExitCode: request.CommandExitCode,
            FileContents: request.FileContents,
            CommitSha: request.CommitSha,
            CommitMessage: request.CommitMessage);

        var engineResult = await verificationEngine.RunAsync(
            task.VerificationChecks, context, cancellationToken);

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

        var completion = TaskCompletion.Create(
            enrollmentId: request.EnrollmentId,
            learningTaskId: request.TaskId,
            commitSha: request.CommitSha,
            commitMessage: request.CommitMessage,
            timeZoneId: user.TimeZoneId,
            alreadyCompleted: false);

        db.TaskCompletions.Add(completion);

        // Update streak.
        var streak = await db.StreakRecords
            .FirstOrDefaultAsync(s => s.UserId == request.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"StreakRecord not found for user {request.UserId}.");

        var tz = TimeZoneInfo.FindSystemTimeZoneById(user.TimeZoneId);
        var localDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz));
        streak.RecordActivity(localDate);

        // Mark the day complete if all tasks are now done.
        var day = await db.Days
            .Include(d => d.Tasks)
            .FirstOrDefaultAsync(d => d.Id == task.DayId, cancellationToken);

        if (day is not null)
        {
            var allCompletedTaskIds = await db.TaskCompletions
                .Where(tc => tc.EnrollmentId == request.EnrollmentId)
                .Select(tc => tc.LearningTaskId)
                .ToListAsync(cancellationToken);

            // Include the one we just added (not saved yet).
            allCompletedTaskIds.Add(request.TaskId);

            if (day.IsComplete(allCompletedTaskIds))
            {
                var progress = await db.DayProgressRecords
                    .FirstOrDefaultAsync(
                        dp => dp.EnrollmentId == request.EnrollmentId && dp.DayId == day.Id,
                        cancellationToken);

                if (progress is null)
                {
                    progress = DayProgress.Create(request.EnrollmentId, day.Id);
                    db.DayProgressRecords.Add(progress);
                }

                progress.MarkComplete();
            }
            else if (!await db.DayProgressRecords.AnyAsync(
                dp => dp.EnrollmentId == request.EnrollmentId && dp.DayId == day.Id,
                cancellationToken))
            {
                // Day started but not complete — create progress record.
                db.DayProgressRecords.Add(DayProgress.Create(request.EnrollmentId, day.Id));
            }
        }

        await db.SaveChangesAsync(cancellationToken);

        return new CompleteTaskResult(
            Passed: true,
            FailureMessage: null,
            SuggestedCommitMessage: task.SuggestedCommitMessage,
            CommitMessageExplanation: task.CommitMessageExplanation);
    }
}
