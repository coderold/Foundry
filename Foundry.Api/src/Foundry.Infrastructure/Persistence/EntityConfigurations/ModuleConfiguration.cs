using Foundry.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Foundry.Infrastructure.Persistence.EntityConfigurations;

public sealed class ModuleConfiguration : IEntityTypeConfiguration<Module>
{
    public void Configure(EntityTypeBuilder<Module> builder)
    {
        builder.HasKey(m => m.Id);

        builder.Property(m => m.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(m => m.IsFree)
            .IsRequired()
            .HasDefaultValue(false);

        // Enforce display order within a curriculum.
        builder.HasIndex(m => new { m.CurriculumId, m.Order }).IsUnique();

        builder.HasMany(m => m.Days)
            .WithOne(d => d.Module)
            .HasForeignKey(d => d.ModuleId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
