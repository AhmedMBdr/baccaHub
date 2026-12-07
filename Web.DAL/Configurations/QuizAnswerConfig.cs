using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Web.DAL.Entities;

namespace Web.DAL.Configurations;

public sealed class QuizAnswerConfig : IEntityTypeConfiguration<QuizAnswer>
{
    public void Configure(EntityTypeBuilder<QuizAnswer> builder)
    {
        builder.HasKey(answer => answer.QuizAnswerId);
        builder.Property(answer => answer.Text).IsRequired().HasMaxLength(500);
        builder.HasIndex(answer => new { answer.QuizQuestionId, answer.OrderNumber }).IsUnique();
        builder.HasIndex(answer => answer.QuizQuestionId).IsUnique().HasFilter("[IsCorrect] = 1");
        builder.HasOne(answer => answer.Question)
            .WithMany(question => question.Answers)
            .HasForeignKey(answer => answer.QuizQuestionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
