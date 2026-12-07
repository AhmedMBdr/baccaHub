using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Web.DAL.Entities;

namespace Web.DAL.Configurations;

public class CourseAnnouncementConfig : IEntityTypeConfiguration<CourseAnnouncement>
{
    public void Configure(EntityTypeBuilder<CourseAnnouncement> builder)
    {
        builder.HasKey(announcement => announcement.CourseAnnouncementId);
        builder.Property(announcement => announcement.Title).IsRequired().HasMaxLength(200);
        builder.Property(announcement => announcement.Body).IsRequired().HasMaxLength(8000);
        builder.Property(announcement => announcement.CreatedAt).IsRequired();

        builder.HasOne<Course>()
            .WithMany(course => course.Announcements)
            .HasForeignKey(announcement => announcement.CourseId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(announcement => announcement.InstructorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
