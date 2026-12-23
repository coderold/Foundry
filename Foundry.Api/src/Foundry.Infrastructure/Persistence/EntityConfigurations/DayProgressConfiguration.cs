using Foundry.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Foundry.Infrastructure.Persistence.EntityConfigurations;

public sealed class DayProgressConfiguration : IEntityTypeConfiguration<DayProgress>
{
    public void Configure(EntityTypeBuilder<DayProgress> builder)
    {
        builder.HasKey(dp => dp.Id);

        builder.Property(dp => dp.CurrentStepOrder).IsRequired().HasDefaultValue(1);
        builder.Property(dp => dp.QuizComplete).IsRequired().HasDefaultValue(false);

        builder.HasIndex(dp => new { dp.EnrollmentId, dp.DayId }).IsUnique();

        builder.HasOne(dp => dp.Enrollment)
            .WithMany()
            .HasForeignKey(dp => dp.EnrollmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(dp => dp.Day)
            .WithMany()
            .HasForeignKey(dp => dp.DayId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
