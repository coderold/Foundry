using Foundry.Application.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foundry.Application.Streaks;

public sealed class RecalculateStreakCommandHandler(IAppDbContext db)
    : IRequestHandler<RecalculateStreakCommand>
{
    public async Task Handle(RecalculateStreakCommand request, CancellationToken cancellationToken)
    {
        var user = await db.Users
            .FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken);

        if (user is null)
            return;

        var streak = await db.StreakRecords
            .FirstOrDefaultAsync(s => s.UserId == request.UserId, cancellationToken);

        if (streak is null)
            return;

        // Convert current UTC instant to the user's local calendar date.
        var tz = TimeZoneInfo.TryFindSystemTimeZoneById(user.TimeZoneId, out var foundTz)
            ? foundTz
            : TimeZoneInfo.Utc;
        var utcNow = DateTime.SpecifyKind(request.UtcNow, DateTimeKind.Utc);
        var todayLocal = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utcNow, tz));

        streak.ApplyMissedDay(todayLocal);

        await db.SaveChangesAsync(cancellationToken);
    }
}
