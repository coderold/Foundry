using Foundry.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Foundry.Infrastructure.Persistence.EntityConfigurations;

public sealed class DayConfiguration : IEntityTypeConfiguration<Day>
{
    public void Configure(EntityTypeBuilder<Day> builder)
    {
        builder.HasKey(d => d.Id);

        builder.Property(d => d.Title).IsRequired().HasMaxLength(200);
        builder.Property(d => d.Summary).IsRequired().HasMaxLength(500);
        builder.Property(d => d.Concept).IsRequired().HasColumnType("text");

        builder.HasIndex(d => new { d.ModuleId, d.Order }).IsUnique();

        builder.HasMany(d => d.Steps)
            .WithOne(s => s.Day)
            .HasForeignKey(s => s.DayId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(d => d.QuizQuestions)
            .WithOne(q => q.Day)
            .HasForeignKey(q => q.DayId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
