using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Web.DAL.Entities;

namespace Web.DAL.Configurations;

public class PaymentConfig : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.HasKey(payment => payment.PaymentId);
        builder.Property(payment => payment.Amount).HasPrecision(10, 2);
        builder.Property(payment => payment.PaymentMethod).IsRequired().HasMaxLength(50);
        builder.Property(payment => payment.Status).IsRequired().HasMaxLength(20);
        builder.Property(payment => payment.TransactionId).HasMaxLength(200);
        builder.Property(payment => payment.PaymentDate).IsRequired();
        builder.Property(payment => payment.OriginalCoursePrice).HasPrecision(10, 2);
        builder.Property(payment => payment.DiscountAmount).HasPrecision(10, 2).HasDefaultValue(0m);
        builder.Property(payment => payment.PlatformFeePercentage).HasPrecision(5, 2);
        builder.Property(payment => payment.PlatformFeeAmount).HasPrecision(10, 2);
        builder.Property(payment => payment.InstructorNetAmount).HasPrecision(10, 2);
        builder.Property(payment => payment.ReferenceNumber).HasMaxLength(100);
        builder.Property(payment => payment.ProofImagePath).HasMaxLength(500);
        builder.Property(payment => payment.AdminNotes).HasMaxLength(500);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(payment => payment.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Course>()
            .WithMany()
            .HasForeignKey(payment => payment.CourseId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(payment => payment.Coupon)
            .WithMany()
            .HasForeignKey(payment => payment.CouponId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
