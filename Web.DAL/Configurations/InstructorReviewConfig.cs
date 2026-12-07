using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Web.DAL.Entities;

namespace Web.DAL.Configurations;

public class InstructorReviewConfig : IEntityTypeConfiguration<InstructorReview>
{
    public void Configure(EntityTypeBuilder<InstructorReview> builder)
    {
        builder.HasKey(review => review.InstructorReviewId);
        builder.Property(review => review.Comment).IsRequired().HasMaxLength(1000);
        builder.Property(review => review.CreatedAt).IsRequired();
        builder.ToTable(table => table.HasCheckConstraint(
            "CK_InstructorReviews_Rating",
            "[Rating] >= 1 AND [Rating] <= 5"));
        builder.HasIndex(review => new { review.InstructorId, review.StudentId }).IsUnique();

        builder.HasOne<User>()
            .WithMany(user => user.ReceivedInstructorReviews)
            .HasForeignKey(review => review.InstructorId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>()
            .WithMany(user => user.WrittenInstructorReviews)
            .HasForeignKey(review => review.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
