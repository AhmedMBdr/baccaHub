using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Web.DAL.Entities;
using Web.DAL.Enums;

namespace Web.DAL.Configurations;

public class PayoutRequestConfig : IEntityTypeConfiguration<PayoutRequest>
{
    public void Configure(EntityTypeBuilder<PayoutRequest> builder)
    {
        builder.HasKey(request => request.PayoutRequestId);
        builder.Property(request => request.Amount).HasPrecision(10, 2);
        builder.Property(request => request.PayoutMethod).IsRequired().HasMaxLength(50);
        builder.Property(request => request.AccountDetails).IsRequired().HasMaxLength(250);
        builder.Property(request => request.Status)
            .HasDefaultValue(PayoutStatus.Pending)
            .HasSentinel(PayoutStatus.Pending);
        builder.Property(request => request.AdminTransactionRef).HasMaxLength(150);
        builder.Property(request => request.AdminNotes).HasMaxLength(500);
        builder.Property(request => request.RequestedAt).IsRequired();

        builder.HasOne<User>()
            .WithMany(user => user.PayoutRequests)
            .HasForeignKey(request => request.InstructorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
