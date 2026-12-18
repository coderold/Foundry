using Foundry.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Foundry.Application.Common;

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
