using DotNet.Testcontainers.Builders;
using Foundry.Domain.Entities;
using Foundry.Domain.Enums;
using Foundry.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace Foundry.Api.IntegrationTests;

/// <summary>
/// Spins up a real Postgres container, applies all migrations, and asserts
/// that the schema is correct and constraints hold.
/// Requires Docker to be running.
/// </summary>
public sealed class MigrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase("foundry_test")
        .WithUsername("foundry")
        .WithPassword("foundry")
        .Build();

    private AppDbContext _db = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;

        _db = new AppDbContext(options);
        await _db.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    // ── Migrations apply cleanly ──────────────────────────────────────────────

    [Fact]
    public async Task MigrateAsync_CreatesAllTables()
    {
        // If MigrateAsync threw, InitializeAsync would have failed.
        // A simple canary: we can query each DbSet without error.
        Assert.Equal(0, await _db.Curricula.CountAsync());
        Assert.Equal(0, await _db.Users.CountAsync());
        Assert.Equal(0, await _db.Enrollments.CountAsync());
        Assert.Equal(0, await _db.TaskCompletions.CountAsync());
        Assert.Equal(0, await _db.StreakRecords.CountAsync());
    }

    // ── Unique constraint: one enrollment per user per curriculum ─────────────

    [Fact]
    public async Task Enrollment_DuplicateUserCurriculum_ThrowsDbUpdateException()
    {
        var user = User.Create(11111, "testuser", "Test User", "test@example.com", "UTC");
        var curriculum = Curriculum.Create("Test Curriculum", "A test", "1.0");

        _db.Users.Add(user);
        _db.Curricula.Add(curriculum);
        await _db.SaveChangesAsync();

        var enrollment1 = Enrollment.Create(user.Id, curriculum.Id, alreadyEnrolled: false);
        var enrollment2 = Enrollment.Create(user.Id, curriculum.Id, alreadyEnrolled: false);

        _db.Enrollments.Add(enrollment1);
        await _db.SaveChangesAsync();

        _db.Enrollments.Add(enrollment2);
        await Assert.ThrowsAsync<DbUpdateException>(() => _db.SaveChangesAsync());
    }

    // ── Unique constraint: one task completion per enrollment per task ─────────

    [Fact]
    public async Task TaskCompletion_DuplicateEnrollmentTask_ThrowsDbUpdateException()
    {
        var user = User.Create(22222, "testuser2", "Test User 2", "test2@example.com", "UTC");
        var curriculum = Curriculum.Create("Curriculum 2", "Another test", "1.0");
        var module = Module.Create(curriculum.Id, "Module 1", order: 1);
        var day = Day.Create(module.Id, "Day 1", "Summary", "", order: 1);
        var task = LearningTask.Create(
            day.Id, "Task 1", "Instructions", order: 1,
            "feat(domain): add entity", @"^feat\(", "feat = new feature");
        var enrollment = Enrollment.Create(user.Id, curriculum.Id, alreadyEnrolled: false);

        _db.Users.Add(user);
        _db.Curricula.Add(curriculum);
        _db.Modules.Add(module);
        _db.Days.Add(day);
        _db.LearningTasks.Add(task);
        _db.Enrollments.Add(enrollment);
        await _db.SaveChangesAsync();

        var completion1 = TaskCompletion.Create(
            enrollment.Id, task.Id, "abc1234", "feat(domain): add entity", "UTC",
            alreadyCompleted: false);
        var completion2 = TaskCompletion.Create(
            enrollment.Id, task.Id, "def5678", "feat(domain): add entity again", "UTC",
            alreadyCompleted: false);

        _db.TaskCompletions.Add(completion1);
        await _db.SaveChangesAsync();

        _db.TaskCompletions.Add(completion2);
        await Assert.ThrowsAsync<DbUpdateException>(() => _db.SaveChangesAsync());
    }

    // ── Unique constraint: one streak record per user ─────────────────────────

    [Fact]
    public async Task StreakRecord_DuplicateUser_ThrowsDbUpdateException()
    {
        var user = User.Create(33333, "testuser3", "Test User 3", "test3@example.com", "UTC");
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var streak1 = StreakRecord.Create(user.Id);
        var streak2 = StreakRecord.Create(user.Id);

        _db.StreakRecords.Add(streak1);
        await _db.SaveChangesAsync();

        _db.StreakRecords.Add(streak2);
        await Assert.ThrowsAsync<DbUpdateException>(() => _db.SaveChangesAsync());
    }

    // ── jsonb columns round-trip ──────────────────────────────────────────────

    [Fact]
    public async Task VerificationCheck_ConfigJson_RoundTrips()
    {
        var curriculum = Curriculum.Create("Curriculum 3", "Test", "1.0");
        var module = Module.Create(curriculum.Id, "Module 1", order: 1);
        var day = Day.Create(module.Id, "Day 1", "Summary", "", order: 1);
        var task = LearningTask.Create(
            day.Id, "Task 1", "Instructions", order: 1,
            "feat(domain): add entity", @"^feat\(", "feat = new feature");
        var check = VerificationCheck.Create(
            task.Id,
            VerificationCheckType.CommandSucceeds,
            """{"command":"dotnet build","workingDirectory":"${workspaceRoot}"}""",
            order: 1);

        _db.Curricula.Add(curriculum);
        _db.Modules.Add(module);
        _db.Days.Add(day);
        _db.LearningTasks.Add(task);
        _db.VerificationChecks.Add(check);
        await _db.SaveChangesAsync();

        _db.ChangeTracker.Clear();
        var loaded = await _db.VerificationChecks.FindAsync(check.Id);

        Assert.NotNull(loaded);
        Assert.Contains("dotnet build", loaded.ConfigJson);
    }
}
