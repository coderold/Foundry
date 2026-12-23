using Foundry.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Foundry.Infrastructure.Persistence.EntityConfigurations;

public sealed class StepCompletionConfiguration : IEntityTypeConfiguration<StepCompletion>
{
    public void Configure(EntityTypeBuilder<StepCompletion> builder)
    {
        builder.ToTable("StepCompletions");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.CommitSha).IsRequired().HasMaxLength(40);
        builder.Property(s => s.CommitMessage).HasMaxLength(500);
        builder.Property(s => s.TimeZoneId).IsRequired().HasMaxLength(100);

        builder.HasIndex(s => new { s.EnrollmentId, s.StepId }).IsUnique();
    }
}
