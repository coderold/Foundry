using Foundry.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Foundry.Infrastructure.Persistence.EntityConfigurations;

public sealed class DayConfiguration : IEntityTypeConfiguration<Day>
{
    public void Configure(EntityTypeBuilder<Day> builder)
    {
        builder.HasKey(d => d.Id);

        builder.Property(d => d.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(d => d.Summary)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(d => d.Concept)
            .IsRequired()
            .HasColumnType("text");

        // Enforce display order within a module.
        builder.HasIndex(d => new { d.ModuleId, d.Order }).IsUnique();

        builder.HasMany(d => d.Tasks)
            .WithOne(t => t.Day)
            .HasForeignKey(t => t.DayId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
