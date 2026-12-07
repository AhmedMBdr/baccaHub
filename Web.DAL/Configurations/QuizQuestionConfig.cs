using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Web.DAL.Entities;

namespace Web.DAL.Configurations;

public sealed class QuizQuestionConfig : IEntityTypeConfiguration<QuizQuestion>
{
    public void Configure(EntityTypeBuilder<QuizQuestion> builder)
    {
        builder.HasKey(question => question.QuizQuestionId);
        builder.Property(question => question.Text).IsRequired().HasMaxLength(1000);
        builder.HasIndex(question => new { question.QuizId, question.OrderNumber }).IsUnique();
        builder.HasOne(question => question.Quiz)
            .WithMany(quiz => quiz.Questions)
            .HasForeignKey(question => question.QuizId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
