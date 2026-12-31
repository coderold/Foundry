using Foundry.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Foundry.Infrastructure.Persistence.EntityConfigurations;

public sealed class StreakRecordConfiguration : IEntityTypeConfiguration<StreakRecord>
{
    public void Configure(EntityTypeBuilder<StreakRecord> builder)
    {
        builder.HasKey(s => s.Id);

        // One streak record per user.
        builder.HasIndex(s => s.UserId).IsUnique();

        builder.HasOne(s => s.User)
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // DateOnly maps to Postgres 'date' column natively via Npgsql.
        builder.Property(s => s.LastActivityDateLocal)
            .HasColumnType("date");

        builder.Property(s => s.LastPenaltyDateLocal)
            .HasColumnType("date");
    }
}
