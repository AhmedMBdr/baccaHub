using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Web.DAL.Entities;

namespace Web.DAL.Configurations;

public class PlatformSettingConfig : IEntityTypeConfiguration<PlatformSetting>
{
    public void Configure(EntityTypeBuilder<PlatformSetting> builder)
    {
        builder.HasKey(setting => setting.Id);
        builder.Property(setting => setting.DefaultCommissionPercentage).HasPrecision(5, 2).HasDefaultValue(15.00m);
        builder.Property(setting => setting.MinimumPayoutAmount).HasPrecision(10, 2).HasDefaultValue(200.00m);
        builder.Property(setting => setting.InstaPayAddress).IsRequired().HasMaxLength(150);
        builder.Property(setting => setting.InstaPayAccountName).IsRequired().HasMaxLength(150);
        builder.Property(setting => setting.UpdatedAt).IsRequired();
        builder.Property(setting => setting.UpdatedByAdminId).HasMaxLength(450);

        builder.HasData(new PlatformSetting
        {
            Id = 1,
            DefaultCommissionPercentage = 15.00m,
            MinimumPayoutAmount = 200.00m,
            InstaPayAddress = "baccahub@instapay",
            InstaPayAccountName = "BaccaHub Education",
            UpdatedAt = new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc)
        });
    }
}
