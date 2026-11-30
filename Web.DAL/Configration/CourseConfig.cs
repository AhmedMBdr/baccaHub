using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using Web.DAL.Entites;

namespace Web.DAL.Configration
{
    public class CourseConfig :
        IEntityTypeConfiguration<Course>
    {
        public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<Course> builder)
        {
            builder.HasKey(c => c.CourseId);

            builder.Property(c => c.Title).IsRequired().HasMaxLength(100);

            builder.Property(c => c.Descripation).HasMaxLength(2000);

            builder.Property(c => c.ImageURL).HasMaxLength(100);

            builder.Property(c => c.price).IsRequired().HasPrecision(10, 3);

            builder.Property(c => c.CreatedAt).IsRequired();

            //Relation

            builder.HasOne(c => c.Category).
                WithMany(a => a.Courses).
                HasForeignKey(b => b.CategoryId).
                OnDelete(DeleteBehavior.Restrict);
            //Relation

            builder.HasOne(c => c.Instructor).
                WithMany(c => c.Courses).
                HasForeignKey(c => c.InstructorId).
                OnDelete(DeleteBehavior.Restrict);




        }
    }
}
