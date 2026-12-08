using Foundry.Domain.Entities;
using Foundry.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Foundry.Infrastructure.Persistence.EntityConfigurations;

public sealed class VerificationCheckConfiguration : IEntityTypeConfiguration<VerificationCheck>
{
    public void Configure(EntityTypeBuilder<VerificationCheck> builder)
    {
        builder.HasKey(v => v.Id);

        builder.Property(v => v.Type)
            .IsRequired()
            .HasConversion<string>()   // store enum as string — readable in DB, survives reordering
            .HasMaxLength(50);

        // Store as jsonb for efficient Postgres queries and indexing.
        builder.Property(v => v.ConfigJson)
            .IsRequired()
            .HasColumnType("jsonb");

        // Enforce display order within a task.
        builder.HasIndex(v => new { v.LearningTaskId, v.Order }).IsUnique();
    }
}
