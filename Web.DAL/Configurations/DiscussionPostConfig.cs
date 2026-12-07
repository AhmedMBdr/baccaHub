using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Web.DAL.Entities;

namespace Web.DAL.Configurations;

public class DiscussionPostConfig : IEntityTypeConfiguration<DiscussionPost>
{
    public void Configure(EntityTypeBuilder<DiscussionPost> builder)
    {
        builder.HasKey(post => post.DiscussionPostId);
        builder.Property(post => post.Title).IsRequired().HasMaxLength(200);
        builder.Property(post => post.Body).IsRequired().HasMaxLength(4000);
        builder.Property(post => post.CreatedAt).IsRequired();

        builder.HasOne<Course>()
            .WithMany(course => course.DiscussionPosts)
            .HasForeignKey(post => post.CourseId)
            .OnDelete(DeleteBehavior.ClientCascade);
        builder.HasOne<Lesson>()
            .WithMany()
            .HasForeignKey(post => post.LessonId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(post => post.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
