using Foundry.Application.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foundry.Application.Streaks;

public sealed class GetStreakQueryHandler(IAppDbContext db)
    : IRequestHandler<GetStreakQuery, StreakDto?>
{
    public async Task<StreakDto?> Handle(GetStreakQuery request, CancellationToken cancellationToken)
    {
        var streak = await db.StreakRecords
            .FirstOrDefaultAsync(s => s.UserId == request.UserId, cancellationToken);

        if (streak is null)
            return null;

        return new StreakDto(
            streak.CurrentStreak,
            streak.LongestStreak,
            streak.LivesRemaining,
            streak.LastActivityDateLocal);
    }
}
