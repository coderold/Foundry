using Foundry.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Foundry.Infrastructure.Persistence.EntityConfigurations;

public sealed class QuizQuestionConfiguration : IEntityTypeConfiguration<QuizQuestion>
{
    public void Configure(EntityTypeBuilder<QuizQuestion> builder)
    {
        builder.ToTable("QuizQuestions");
        builder.HasKey(q => q.Id);

        builder.Property(q => q.Question).IsRequired().HasColumnType("text");
        builder.Property(q => q.OptionsJson).IsRequired().HasColumnType("text");
        builder.Property(q => q.Explanation).IsRequired().HasColumnType("text");

        builder.HasIndex(q => new { q.DayId, q.Order }).IsUnique();
    }
}
