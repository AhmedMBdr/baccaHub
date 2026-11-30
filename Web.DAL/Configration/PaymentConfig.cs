using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;
using Web.DAL.Entites;

namespace Web.DAL.Configration
{
   
        public class PaymentConfig : IEntityTypeConfiguration<Payment>
        {
            public void Configure(EntityTypeBuilder<Payment> builder)
            {
                builder.HasKey(p => p.PaymentId);

                builder.Property(p => p.Amount)
                    .HasPrecision(10, 2)
                    .IsRequired();

                builder.Property(p => p.PaymentMethod)
                    .IsRequired()
                    .HasMaxLength(50);

                builder.Property(p => p.Status)
                    .IsRequired()
                    .HasMaxLength(20);

                builder.Property(p => p.TransactionId)
                    .HasMaxLength(200);

                builder.Property(p => p.PaymentDate)
                    .IsRequired();
                //relation payment&&User
                builder.HasOne(p => p.User)
                    .WithMany(u => u.Payments)
                    .HasForeignKey(p => p.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
                //relation Course&&payment
                builder.HasOne(p => p.Course)
                   .WithMany(c => c.Payments)
                   .HasForeignKey(p => p.CourseId)
                   .OnDelete(DeleteBehavior.Restrict);
            }
        }
    }

