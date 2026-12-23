using Foundry.Application.Common;
using Foundry.Domain.Entities;
using Foundry.Infrastructure.Persistence.EntityConfigurations;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Foundry.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options), IAppDbContext, IDataProtectionKeyContext
{
    // Curriculum hierarchy
    public DbSet<Curriculum> Curricula => Set<Curriculum>();
    public DbSet<Module> Modules => Set<Module>();
    public DbSet<Day> Days => Set<Day>();
    public DbSet<Step> Steps => Set<Step>();
    public DbSet<VerificationCheck> VerificationChecks => Set<VerificationCheck>();

    // Quiz
    public DbSet<QuizQuestion> QuizQuestions => Set<QuizQuestion>();
    public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();

    // Users and progress
    public DbSet<User> Users => Set<User>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<DayProgress> DayProgressRecords => Set<DayProgress>();
    public DbSet<StepCompletion> StepCompletions => Set<StepCompletion>();
    public DbSet<StreakRecord> StreakRecords => Set<StreakRecord>();
    public DbSet<Badge> Badges => Set<Badge>();
    public DbSet<LibraryEntry> LibraryEntries => Set<LibraryEntry>();

    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
