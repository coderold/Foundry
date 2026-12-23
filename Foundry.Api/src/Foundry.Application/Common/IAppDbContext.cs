using Foundry.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Foundry.Application.Common;

public interface IAppDbContext
{
    DbSet<Curriculum> Curricula { get; }
    DbSet<Module> Modules { get; }
    DbSet<Day> Days { get; }
    DbSet<Step> Steps { get; }
    DbSet<VerificationCheck> VerificationChecks { get; }
    DbSet<QuizQuestion> QuizQuestions { get; }
    DbSet<QuizAttempt> QuizAttempts { get; }
    DbSet<User> Users { get; }
    DbSet<Enrollment> Enrollments { get; }
    DbSet<DayProgress> DayProgressRecords { get; }
    DbSet<StepCompletion> StepCompletions { get; }
    DbSet<StreakRecord> StreakRecords { get; }
    DbSet<Badge> Badges { get; }
    DbSet<LibraryEntry> LibraryEntries { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
