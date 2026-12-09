using Foundry.Application.Streaks;
using Foundry.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Foundry.Infrastructure.Jobs;

/// <summary>
/// Nightly Hangfire job that calls ApplyMissedDay on every user's streak.
/// Runs once per day, shortly after midnight UTC.
/// Each user is processed individually so one failure doesn't block others.
/// </summary>
public sealed class NightlyStreakJob(
    AppDbContext db,
    ISender sender,
    ILogger<NightlyStreakJob> logger)
{
    public async Task RunAsync()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var userIds = await db.Users
            .Select(u => u.Id)
            .ToListAsync();

        logger.LogInformation(
            "NightlyStreakJob: processing {Count} users for {Date}", userIds.Count, today);

        var failed = 0;

        foreach (var userId in userIds)
        {
            try
            {
                await sender.Send(new RecalculateStreakCommand(userId, today));
            }
            catch (Exception ex)
            {
                failed++;
                logger.LogError(ex,
                    "NightlyStreakJob: failed to recalculate streak for user {UserId}", userId);
            }
        }

        logger.LogInformation(
            "NightlyStreakJob: done. {Success}/{Total} succeeded.",
            userIds.Count - failed, userIds.Count);
    }
}
