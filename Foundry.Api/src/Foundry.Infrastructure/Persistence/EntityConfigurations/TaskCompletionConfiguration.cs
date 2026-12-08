using Foundry.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Foundry.Infrastructure.Persistence.EntityConfigurations;

public sealed class TaskCompletionConfiguration : IEntityTypeConfiguration<TaskCompletion>
{
    public void Configure(EntityTypeBuilder<TaskCompletion> builder)
    {
        builder.HasKey(tc => tc.Id);

        // One completion per enrollment per task — idempotent submit enforced at DB level.
        builder.HasIndex(tc => new { tc.EnrollmentId, tc.LearningTaskId }).IsUnique();

        builder.Property(tc => tc.CommitSha)
            .IsRequired()
            .HasMaxLength(40);

        builder.Property(tc => tc.CommitMessage)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(tc => tc.TimeZoneId)
            .IsRequired()
            .HasMaxLength(100);

        builder.HasOne(tc => tc.Enrollment)
            .WithMany()
            .HasForeignKey(tc => tc.EnrollmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(tc => tc.LearningTask)
            .WithMany()
            .HasForeignKey(tc => tc.LearningTaskId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
