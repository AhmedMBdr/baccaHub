using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;
using Web.DAL.Entities;

namespace Web.DAL.Configurations
{
   
        public class ReviewConfig : IEntityTypeConfiguration<Review>
        {
            public void Configure(EntityTypeBuilder<Review> builder)
            {
                builder.HasKey(r => r.ReviewId);

                builder.Property(r => r.Rating)
                    .IsRequired();

                builder.Property(r => r.Comment)
                    .HasMaxLength(1000);

                builder.Property(r => r.CreatedAt)
                    .IsRequired();

                builder.ToTable(table =>
                   table.HasCheckConstraint(
                       "CK_Review_Rating",
                       "[Rating] >= 1 AND [Rating] <= 5"
                   ));
                //relation Review&&User
                builder.HasOne(r => r.User)
                    .WithMany(u => u.Reviews)
                    .HasForeignKey(r => r.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
                //relation course&&review
                builder.HasOne(r => r.Course)
                    .WithMany(c => c.Reviews)
                    .HasForeignKey(r => r.CourseId)
                    .OnDelete(DeleteBehavior.Restrict);
                //يمنع المستخدم من تقييم نفس الكورس أكتر من مرة.
                builder.HasIndex(r => new { r.UserId, r.CourseId })
                   .IsUnique();

            }
        }
    }

