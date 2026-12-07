using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Web.DAL.Entities;

namespace Web.DAL.Configurations;

public class NotificationConfig : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.HasKey(notification => notification.NotificationId);
        builder.Property(notification => notification.Title).IsRequired().HasMaxLength(150);
        builder.Property(notification => notification.Message).IsRequired().HasMaxLength(500);
        builder.Property(notification => notification.LinkUrl).IsRequired().HasMaxLength(300);
        builder.Property(notification => notification.CreatedAt).IsRequired();

        builder.HasOne<User>()
            .WithMany(user => user.Notifications)
            .HasForeignKey(notification => notification.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
