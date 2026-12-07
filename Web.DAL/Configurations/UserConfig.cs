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
               

                builder.Property(n => n.FullName).IsRequired().HasMaxLength(100);

                builder.Property(n => n.Email).IsRequired().HasMaxLength(200);

                builder.HasIndex(n => n.Email).IsUnique();



                builder.Property(n => n.CreatedAt).IsRequired();

                builder.Property(n => n.AccountStatus)
                    .HasDefaultValue(AccountStatus.Active)
                    .HasSentinel(AccountStatus.Active);
                builder.Property(n => n.IsActive).HasDefaultValue(true);
                builder.Property(n => n.Bio).HasMaxLength(1500);
                builder.Property(n => n.Headline).HasMaxLength(150);
                builder.Property(n => n.PortfolioUrl).HasMaxLength(500);
                builder.Property(n => n.CredentialFilePath).HasMaxLength(500);
                builder.Property(n => n.CredentialOriginalFileName).HasMaxLength(255);
                builder.Property(n => n.RejectionReason).HasMaxLength(1000);

            }
        }
    }

