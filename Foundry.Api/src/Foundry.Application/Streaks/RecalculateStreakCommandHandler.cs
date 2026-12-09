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

        // Convert today's UTC date to the user's local calendar date.
        var tz = TimeZoneInfo.FindSystemTimeZoneById(user.TimeZoneId);
        var todayLocal = ConvertUtcDateToLocal(request.TodayUtc, tz);

        streak.ApplyMissedDay(todayLocal);

        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Converts a UTC DateOnly to the equivalent local DateOnly in the given timezone.
    /// Uses noon UTC to avoid DST edge cases shifting the date.
    /// </summary>
    private static DateOnly ConvertUtcDateToLocal(DateOnly utcDate, TimeZoneInfo tz)
    {
        var utcDateTime = utcDate.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc);
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utcDateTime, tz));
    }
}
