using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;
using Web.DAL.Entities;
using Web.DAL.Enums;

namespace Web.DAL.Configurations
{
  
        public class UserConfig : IEntityTypeConfiguration<User>
        {
            public void Configure(EntityTypeBuilder<User> builder)
            {
                // Required display name with a hard database limit.
                builder.Property(n => n.FullName).IsRequired().HasMaxLength(100);

                // Identity also indexes NormalizedEmail; this extra unique index makes
                // duplicate emails impossible even if the unique-email option changes.
                // SQL Server's default case-insensitive collation also blocks A@x.com vs a@x.com.
                builder.Property(n => n.Email).IsRequired().HasMaxLength(200);

                builder.HasIndex(n => n.Email).IsUnique();



                builder.Property(n => n.CreatedAt).IsRequired();

                // New rows get Active by default. HasSentinel tells EF "Active means the caller
                // did not set it", so the database default is applied instead of an explicit value.
                builder.Property(n => n.AccountStatus)
                    .HasDefaultValue(AccountStatus.Active)
                    .HasSentinel(AccountStatus.Active);
                builder.Property(n => n.IsActive).HasDefaultValue(true);

                // Length caps aligned with the UI and service-level validation.
                builder.Property(n => n.Bio).HasMaxLength(1500);
                builder.Property(n => n.Headline).HasMaxLength(150);
                builder.Property(n => n.PortfolioUrl).HasMaxLength(500);
                // The stored path is relative (App_Data/InstructorDocs/...), so it stays under 500.
                builder.Property(n => n.CredentialFilePath).HasMaxLength(500);
                builder.Property(n => n.CredentialOriginalFileName).HasMaxLength(255);
                builder.Property(n => n.RejectionReason).HasMaxLength(1000);

            }
        }
    }

