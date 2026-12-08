using Foundry.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Foundry.Infrastructure.Persistence.EntityConfigurations;

public sealed class LearningTaskConfiguration : IEntityTypeConfiguration<LearningTask>
{
    public void Configure(EntityTypeBuilder<LearningTask> builder)
    {
        // "Tasks" is a reserved word in some SQL dialects — use explicit table name.
        builder.ToTable("LearningTasks");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(t => t.Instructions)
            .IsRequired();

        builder.Property(t => t.SuggestedCommitMessage)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(t => t.CommitMessagePattern)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(t => t.CommitMessageExplanation)
            .IsRequired()
            .HasMaxLength(500);

        // Enforce display order within a day.
        builder.HasIndex(t => new { t.DayId, t.Order }).IsUnique();

        builder.HasMany(t => t.VerificationChecks)
            .WithOne(v => v.LearningTask)
            .HasForeignKey(v => v.LearningTaskId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
