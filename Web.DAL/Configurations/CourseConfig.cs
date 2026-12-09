using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;
using Web.DAL.Entities;
using Web.DAL.Enums;

namespace Web.DAL.Configurations
{
    public class CourseConfig :
        IEntityTypeConfiguration<Course>
    {
        public void Configure(EntityTypeBuilder<Course> builder)
        {
            builder.HasKey(c => c.CourseId);

            builder.Property(c => c.Title).IsRequired().HasMaxLength(100);

            builder.Property(c => c.Description).HasMaxLength(2000);

            builder.Property(c => c.ImageURL).HasMaxLength(500);

            builder.Property(c => c.CreatedAt).IsRequired();
            builder.Property(c => c.Price)
                .HasColumnName("price")
                .HasPrecision(10, 2)
                .HasDefaultValue(0m);
            builder.Property(c => c.DiscountPrice).HasPrecision(10, 2);
            builder.Property(c => c.ApprovalStatus).HasDefaultValue(ContentApprovalStatus.Draft);
            builder.Property(c => c.RejectionReason).HasMaxLength(1000);

            //Relation

            builder.HasOne(c => c.Category)
                .WithMany(a => a.Courses)
                .HasForeignKey(b => b.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(c => c.Instructor)
                .WithMany(user => user.CreatedCourses)
                .HasForeignKey(c => c.InstructorId)
                .OnDelete(DeleteBehavior.Restrict);



        }
    }
}
