using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using Web.DAL.Entites;

namespace Web.DAL.Configration
{
    public class LessonConfig : IEntityTypeConfiguration<Lesson>
    {
        public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<Lesson> builder)
        {
            builder.HasKey(c => c.LessonId);

            builder.Property(c => c.Title).IsRequired().HasMaxLength(200);

            builder.Property(c => c.Content).IsRequired();

            builder.Property(c => c.VideoUrl).HasMaxLength(200);

            builder.Property(c => c.OrderNumber).IsRequired();
            //relation ---->Lesson&&Course

            builder.HasOne(c => c.Course).

                WithMany(c => c.Lessons).

                HasForeignKey(c => c.CourseId).

                OnDelete(DeleteBehavior.Restrict);
            //يمنع وجود درسين بنفس الاسم

            builder.HasIndex(l => new { l.CourseId, l.OrderNumber })
               .IsUnique();




        }
    }

}
