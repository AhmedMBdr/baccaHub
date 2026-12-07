using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Web.DAL.Entities;

namespace Web.DAL.Configurations;

public sealed class QuizAttemptConfig : IEntityTypeConfiguration<QuizAttempt>
{
    public void Configure(EntityTypeBuilder<QuizAttempt> builder)
    {
        builder.HasKey(attempt => attempt.QuizAttemptId);
        builder.Property(attempt => attempt.AttemptedAt).IsRequired();
        builder.HasIndex(attempt => new { attempt.QuizId, attempt.EnrollmentId });
        builder.HasOne(attempt => attempt.Quiz)
            .WithMany()
            .HasForeignKey(attempt => attempt.QuizId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(attempt => attempt.Enrollment)
            .WithMany(enrollment => enrollment.QuizAttempts)
            .HasForeignKey(attempt => attempt.EnrollmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
