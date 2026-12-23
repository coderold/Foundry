using Foundry.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Foundry.Infrastructure.Persistence.EntityConfigurations;

public sealed class StepConfiguration : IEntityTypeConfiguration<Step>
{
    public void Configure(EntityTypeBuilder<Step> builder)
    {
        builder.ToTable("Steps");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Title).IsRequired().HasMaxLength(200);
        builder.Property(s => s.Body).IsRequired().HasColumnType("text");
        builder.Property(s => s.Tip).HasMaxLength(500);
        builder.Property(s => s.SuggestedCommitMessage).HasMaxLength(200);
        builder.Property(s => s.CommitMessagePattern).HasMaxLength(500);
        builder.Property(s => s.CommitMessageExplanation).HasMaxLength(500);

        builder.HasIndex(s => new { s.DayId, s.Order }).IsUnique();

        builder.HasMany(s => s.VerificationChecks)
            .WithOne(v => v.Step)
            .HasForeignKey(v => v.StepId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
