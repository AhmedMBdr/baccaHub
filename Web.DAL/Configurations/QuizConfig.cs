using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Web.DAL.Entities;

namespace Web.DAL.Configurations;

public sealed class QuizConfig : IEntityTypeConfiguration<Quiz>
{
    public void Configure(EntityTypeBuilder<Quiz> builder)
    {
        builder.HasKey(quiz => quiz.QuizId);
        builder.HasIndex(quiz => quiz.LessonId).IsUnique();
        builder.HasOne(quiz => quiz.Lesson)
            .WithOne(lesson => lesson.Quiz)
            .HasForeignKey<Quiz>(quiz => quiz.LessonId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
