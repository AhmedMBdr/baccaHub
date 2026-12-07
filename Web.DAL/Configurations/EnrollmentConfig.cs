using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;
using Web.DAL.Entities;

namespace Web.DAL.Configurations
{
    public class EnrollmentConfig : IEntityTypeConfiguration<Enrollment>
    {
        public void Configure(EntityTypeBuilder<Enrollment> builder)
        {
            builder.HasKey(c => c.EnrollmentId);

            builder.Property(c => c.EnrollmentDate).IsRequired();

            builder.Property(c => c.statues).IsRequired().HasMaxLength(50);

            //relation  user&&Enrollment
            builder.HasOne(e => e.User)
               .WithMany(u => u.Enrollments)
               .HasForeignKey(e => e.UserId)
               .OnDelete(DeleteBehavior.Restrict);
            //relation Course&&Enrollment
            builder.HasOne(e => e.Course)
             .WithMany(c => c.Enrollments)
             .HasForeignKey(e => e.CourseId)
             .OnDelete(DeleteBehavior.Restrict);
            //منع الطالب التسجيل في الكورس مرتين
            builder.HasIndex(e => new { e.UserId, e.CourseId })
               .IsUnique();



        }
    }
}
