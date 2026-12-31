using Foundry.Application.Streaks;
using Foundry.Infrastructure.Persistence;
using Hangfire;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Foundry.Infrastructure.Jobs;

public sealed class NightlyStreakJob(
    AppDbContext db,
    ISender sender,
    ILogger<NightlyStreakJob> logger)
{
    [DisableConcurrentExecution(timeoutInSeconds: 600)]
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        var utcNow = DateTime.UtcNow;
        var userIds = await db.Users.Select(u => u.Id).ToListAsync(cancellationToken);
        var failed = 0;

        foreach (var userId in userIds)
        {
            try
            {
                await sender.Send(new RecalculateStreakCommand(userId, utcNow), cancellationToken);
            }
            catch (Exception ex)
            {
                failed++;
                logger.LogError(ex, "Failed to recalculate streak for user {UserId}", userId);
            }
        }

        logger.LogInformation(
            "Nightly streak job complete: {Success}/{Total} succeeded.",
            userIds.Count - failed, userIds.Count);
    }
}
