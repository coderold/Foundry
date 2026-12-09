using MediatR;

namespace Foundry.Application.Streaks;

/// <summary>
/// Called by the nightly Hangfire job for a single user.
/// Applies a missed-day penalty if the user had no activity yesterday.
/// </summary>
/// <param name="UserId">The user whose streak to recalculate.</param>
/// <param name="TodayUtc">Today's UTC date — injected so the job is testable.</param>
public record RecalculateStreakCommand(Guid UserId, DateOnly TodayUtc) : IRequest;
