using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using Web.DAL.Entities;

namespace Web.DAL.Configurations
{
    public class LessonProgressConfig : IEntityTypeConfiguration<LessonProgress>
    {
        public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<LessonProgress> builder)
        {
            builder.HasKey(lp => lp.LessonProgressId);

            builder.Property(lp => lp.IsCompleted)
                .IsRequired();
            //relation LessonProgresss&&Enrollment
            builder.HasOne(p => p.Enrollment)
              .WithMany(e => e.LessonProgresses)
              .HasForeignKey(p => p.EnrollmentId)
              .OnDelete(DeleteBehavior.Restrict);
            //relation LessonProgress&&Lesson
            builder.HasOne(p => p.Lesson)
              .WithMany(l => l.LessonProgresses)
              .HasForeignKey(p => p.LessonId)
              .OnDelete(DeleteBehavior.Restrict);
            //يمنع تسجيل تقدم الطالب في نفس الدرس أكتر من مرة
            builder.HasIndex(p => new { p.EnrollmentId, p.LessonId })
               .IsUnique();

        }
    }
}
