using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Web.DAL.Entities;
using Web.DAL.Enums;

namespace Web.DAL.Configurations;

public class SupportTicketConfig : IEntityTypeConfiguration<SupportTicket>
{
    public void Configure(EntityTypeBuilder<SupportTicket> builder)
    {
        builder.HasKey(ticket => ticket.SupportTicketId);
        builder.Property(ticket => ticket.Subject).IsRequired().HasMaxLength(200);
        builder.Property(ticket => ticket.Category).IsRequired().HasMaxLength(50);
        builder.Property(ticket => ticket.Message).IsRequired().HasMaxLength(3000);
        builder.Property(ticket => ticket.Status)
            .HasDefaultValue(TicketStatus.Open)
            .HasSentinel(TicketStatus.Open);
        builder.Property(ticket => ticket.AdminReply).IsRequired().HasMaxLength(3000);
        builder.Property(ticket => ticket.CreatedAt).IsRequired();
        builder.Property(ticket => ticket.GuestName).HasMaxLength(150);
        builder.Property(ticket => ticket.GuestEmail).HasMaxLength(254);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(ticket => ticket.UserId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
