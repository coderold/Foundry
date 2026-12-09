using Foundry.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Foundry.Application.Common;

/// <summary>
/// Abstraction over AppDbContext consumed by Application handlers.
/// Keeps the Application layer free of an EF Core reference.
/// </summary>
public interface IAppDbContext
{
    DbSet<Curriculum> Curricula { get; }
    DbSet<Module> Modules { get; }
    DbSet<Day> Days { get; }
    DbSet<LearningTask> LearningTasks { get; }
    DbSet<VerificationCheck> VerificationChecks { get; }
    DbSet<User> Users { get; }
    DbSet<Enrollment> Enrollments { get; }
    DbSet<DayProgress> DayProgressRecords { get; }
    DbSet<TaskCompletion> TaskCompletions { get; }
    DbSet<StreakRecord> StreakRecords { get; }
    DbSet<Badge> Badges { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
