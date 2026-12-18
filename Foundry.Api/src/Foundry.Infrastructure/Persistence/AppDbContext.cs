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
    public DbSet<LearningTask> LearningTasks => Set<LearningTask>();
    public DbSet<VerificationCheck> VerificationChecks => Set<VerificationCheck>();

    // Users and progress
    public DbSet<User> Users => Set<User>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<DayProgress> DayProgressRecords => Set<DayProgress>();
    public DbSet<TaskCompletion> TaskCompletions => Set<TaskCompletion>();
    public DbSet<StreakRecord> StreakRecords => Set<StreakRecord>();
    public DbSet<Badge> Badges => Set<Badge>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();
}
