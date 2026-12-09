using MediatR;

namespace Foundry.Application.Streaks;

public record GetStreakQuery(Guid UserId) : IRequest<StreakDto?>;

public record StreakDto(
    int CurrentStreak,
    int LongestStreak,
    int LivesRemaining,
    DateOnly? LastActivityDateLocal);
