using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Web.DAL.Entities;

namespace Web.DAL.Configurations;

public class CouponConfig : IEntityTypeConfiguration<Coupon>
{
    public void Configure(EntityTypeBuilder<Coupon> builder)
    {
        builder.HasKey(coupon => coupon.CouponId);
        builder.Property(coupon => coupon.Code)
            .IsRequired()
            .HasMaxLength(30)
            .HasConversion(code => code.ToUpperInvariant(), code => code);
        builder.Property(coupon => coupon.DiscountPercentage).HasPrecision(5, 2);
        builder.Property(coupon => coupon.CreatedByUserId).IsRequired();
        builder.Property(coupon => coupon.ExpiresAt).IsRequired();
        builder.HasIndex(coupon => coupon.Code).IsUnique();
        builder.ToTable(table => table.HasCheckConstraint(
            "CK_Coupons_DiscountPercentage",
            "[DiscountPercentage] >= 1 AND [DiscountPercentage] <= 100"));

        builder.HasOne(coupon => coupon.Course)
            .WithMany(course => course.Coupons)
            .HasForeignKey(coupon => coupon.CourseId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(coupon => coupon.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
